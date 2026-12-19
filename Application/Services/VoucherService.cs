using Application.DTOs.Commons;
using Application.DTOs.Identites;
using Application.Interfaces;
using Application.Interfaces.Commons;
using Application.Services.Commons;
using AutoMapper;
using Domain.Entities;
using Shared;
using Shared.Constants;
using Shared.Results;
using System.Linq.Expressions;

namespace Application.Services
{
    public class VoucherService : GenericService<Voucher, VoucherDto, CreateVoucherDto, int>, IVoucherService
    {
        private static readonly string[] BranchIncludes = { "VoucherBranches.Branch" };

        private readonly IGenericRepository<Invoice, int> _invoiceRepository;
        private readonly IGenericRepository<Branch, int> _branchRepository;

        public VoucherService(
            IGenericRepository<Voucher, int> repository,
            IGenericRepository<Invoice, int> invoiceRepository,
            IGenericRepository<Branch, int> branchRepository,
            IMapper mapper,
            IUnitOfWork unitOfWork
        ) : base(repository, mapper, unitOfWork)
        {
            _invoiceRepository = invoiceRepository;
            _branchRepository = branchRepository;
        }

        public override async Task<ServiceResult<VoucherDto>> CreateAsync(CreateVoucherDto dto)
        {
            var validation = ValidateCreatedDto(dto);
            if (!validation.IsSuccess) return ServiceResult<VoucherDto>.ValidationError(validation.Message);
            if((dto.UsageLimit == null || dto.UsageLimit == 0) && dto.EndDate == null)
            {
                return ServiceResult<VoucherDto>.ValidationError("Không được bỏ trống UsageLimit và EndDate");
            }

            try
            {
                if (_repository.CheckContains(v => v.VoucherCode == dto.VoucherCode))
                {
                    return ServiceResult<VoucherDto>.ValidationError("Đã tồn tại voucher");
                }
            }
            catch (Exception ex)
            {
                return ServiceResult<VoucherDto>.InternalServerError($"Lỗi tạo voucher 000: {ex.Message}");
            }
            if(!VoucherDiscountCheck(dto)) return ServiceResult<VoucherDto>.ValidationError("DiscountPercent phải trong khoảng 0–100");

            var branches = ResolveBranches(dto);
            if (!branches.IsSuccess) return ServiceResult<VoucherDto>.ValidationError(branches.Message);
            try
            {
                var voucher = new Voucher
                {
                    VoucherCode = dto.VoucherCode,
                    Purpose = dto.Purpose,
                    DiscountPercent = dto.DiscountPercent / 100.0f,
                    CreatedAt = DateTime.UtcNow,
                    StartDate = dto.StartDate,
                    EndDate = dto.EndDate,
                    UsageLimit = dto.UsageLimit,
                    UsageCount = 0, // khong tin UsageCount client gui len
                    Creator = dto.Creator
                };
                foreach (var branch in branches.Data!)
                    voucher.VoucherBranches.Add(new VoucherBranch { Voucher = voucher, BranchId = branch.BranchId, Branch = branch });

                _repository.Add(voucher);
                await _unitOfWork.SaveChangesAsync();
                return ServiceResult<VoucherDto>.Created(ToDto(voucher));
            }
            catch (Exception ex)
            {
                return ServiceResult<VoucherDto>.InternalServerError($"Lỗi tạo voucher 002: {ex.Message}");
            }
        }

        /// <summary>
        /// PUT api/Vouchers/{id}. Không dùng GenericService.UpdateAsync vì phải đồng bộ bảng VoucherBranches
        /// và giữ UsageCount do server quản lý.
        /// </summary>
        public override async Task<ServiceResult<VoucherDto>> UpdateAsync(int id, CreateVoucherDto dto)
        {
            var validation = ValidateCreatedDto(dto);
            if (!validation.IsSuccess) return ServiceResult<VoucherDto>.ValidationError(validation.Message);
            
            if ((dto.UsageLimit == null || dto.UsageLimit == 0) && dto.EndDate == null)
                return ServiceResult<VoucherDto>.ValidationError("Không được bỏ trống UsageLimit và EndDate");

            var voucher = FindWithBranches(v => v.VoucherId == id);
            if (voucher == null) return ServiceResult<VoucherDto>.NotFound($"Không tồn tại voucher có Id = {id}");

            if (_repository.CheckContains(v => v.VoucherCode == dto.VoucherCode && v.VoucherId != id))
                return ServiceResult<VoucherDto>.ValidationError("Đã tồn tại voucher");

            var branches = ResolveBranches(dto);
            if (!branches.IsSuccess) return ServiceResult<VoucherDto>.ValidationError(branches.Message);

            try
            {
                voucher.VoucherCode = dto.VoucherCode;
                voucher.Purpose = dto.Purpose;
                voucher.DiscountPercent = dto.DiscountPercent / 100.0f;
                voucher.StartDate = dto.StartDate;
                voucher.EndDate = dto.EndDate;
                voucher.UsageLimit = dto.UsageLimit;
                if (!string.IsNullOrWhiteSpace(dto.Creator)) voucher.Creator = dto.Creator;

                // Đồng bộ chi nhánh: bỏ cái không còn chọn, thêm cái mới
                var wanted = branches.Data!.Select(b => b.BranchId).ToHashSet();
                foreach (var link in voucher.VoucherBranches.Where(vb => !wanted.Contains(vb.BranchId)).ToList())
                    voucher.VoucherBranches.Remove(link);
                var existing = voucher.VoucherBranches.Select(vb => vb.BranchId).ToHashSet();
                foreach (var branch in branches.Data!.Where(b => !existing.Contains(b.BranchId)))
                    voucher.VoucherBranches.Add(new VoucherBranch { VoucherId = voucher.VoucherId, BranchId = branch.BranchId, Branch = branch });

                await _unitOfWork.SaveChangesAsync();
                return ServiceResult<VoucherDto>.Success(ToDto(voucher));
            }
            catch (Exception ex)
            {
                return ServiceResult<VoucherDto>.InternalServerError($"Lỗi cập nhật voucher: {ex.Message}");
            }
        }

        public ServiceResult<PagedResult<VoucherDto>> GetAll(VoucherQueryParameters parameters)
        {
            try
            {
                var genericParams = parameters.ToGenericQueryParameters();
                // Voucher không có cột BranchId: lọc theo chi nhánh qua bảng VoucherBranches
                genericParams.RemoveFilter("BranchId");
                string[] searchProperties = { "Purpose", "VoucherCode" };

                var now = DateTime.UtcNow;
                Expression<Func<Voucher, bool>>? predicate = parameters.BeUsed switch
                {
                    UsedStatus.Expired => v => now > v.EndDate || v.UsageCount >= v.UsageLimit,
                    UsedStatus.UpComing => v => now < v.StartDate,
                    UsedStatus.Active => v => now >= v.StartDate &&
                                            (v.EndDate == null || now <= v.EndDate) &&
                                            (v.UsageLimit == null || v.UsageCount < v.UsageLimit),
                    _ => null
                };
                if (parameters.BranchId.HasValue)
                {
                    var branchId = parameters.BranchId.Value;
                    // Voucher dùng được ở chi nhánh = voucher gán chi nhánh đó + voucher áp dụng mọi chi nhánh
                    Expression<Func<Voucher, bool>> byBranch = v =>
                        !v.VoucherBranches.Any() || v.VoucherBranches.Any(vb => vb.BranchId == branchId);
                    predicate = predicate == null ? byBranch : AndAlso(predicate, byBranch);
                }

                var pagedEntities = _repository.GetPaged(predicate, genericParams, searchProperties, BranchIncludes);

                var pagedResult = new PagedResult<VoucherDto>(
                    pagedEntities.Items.Select(ToDto),
                    pagedEntities.TotalCount,
                    pagedEntities.Index,
                    pagedEntities.PageSize
                );
                return ServiceResult<PagedResult<VoucherDto>>.Success(pagedResult);
            }
            catch (Exception ex)
            {
                return ServiceResult<PagedResult<VoucherDto>>.InternalServerError($"Lỗi truy vấn: {ex.Message}");
            }
        }
        public ServiceResult<IEnumerable<VoucherDto>> GetActiveVoucher()
        {
            // Giới hạn theo thời gian và theo lượt là "một trong hai hoặc cả hai": thiếu vế nào thì vế đó không giới hạn.
            var now = DateTime.UtcNow;
            var vouchers = _repository.GetMulti(v => v.StartDate <= now &&
                                                     (v.EndDate == null || v.EndDate >= now) &&
                                                     (v.UsageLimit == null || v.UsageCount < v.UsageLimit), BranchIncludes);
            return ServiceResult<IEnumerable<VoucherDto>>.Success(vouchers.Select(ToDto).ToList());
        }
        public override ServiceResult<VoucherDto> GetById(int VoucherId)
        {
            var voucher = FindWithBranches(v => v.VoucherId == VoucherId);
            return voucher == null
                ? ServiceResult<VoucherDto>.NotFound($"Không tồn tại voucher có Id = {VoucherId}")
                : ServiceResult<VoucherDto>.Success(ToDto(voucher));
        }
        public ServiceResult<VoucherDto> GetVoucherCode(string voucherCode)
        {
            var voucher = FindWithBranches(v => v.VoucherCode == voucherCode);
            if (voucher == null) return ServiceResult<VoucherDto>.NotFound($"Không tồn tại VoucherCode = {voucherCode}");
            var dto = new VoucherDto
            {
                Infor = new VoucherBasicInfor
                {
                    VoucherCode = voucher.VoucherCode,
                    DiscountPercent = voucher.DiscountPercent * 100.0f
                },
                Branches = ToBranchDtos(voucher),
                BeUsed = VoucherStatus(voucher)
            };
            return ServiceResult<VoucherDto>.Success(dto);
        }

        #region Helpers
        private Voucher? FindWithBranches(Expression<Func<Voucher, bool>> predicate)
        {
            try
            {
                return _repository.GetSingleByCondition(predicate, BranchIncludes);
            }
            catch (KeyNotFoundException)
            {
                return null;
            }
        }

        /// <summary>
        /// Mã chi nhánh trong DTO → entity Branch. Rỗng = mọi chi nhánh.
        /// Nhận BranchCodes; client cũ gửi BranchCode (1 chi nhánh) thì dùng nó.
        /// </summary>
        private ServiceResult<List<Branch>> ResolveBranches(CreateVoucherDto dto)
        {
            var source = dto.BranchCodes
                ?? (string.IsNullOrWhiteSpace(dto.BranchCode) ? new List<string>() : new List<string> { dto.BranchCode });
            var codes = source
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Select(c => c.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (codes.Count == 0) return ServiceResult<List<Branch>>.Success(new List<Branch>());

            var branches = _branchRepository.GetMulti(b => codes.Contains(b.BranchCode)).ToList();
            var missing = codes
                .Where(c => !branches.Any(b => string.Equals(b.BranchCode, c, StringComparison.OrdinalIgnoreCase)))
                .ToList();
            if (missing.Count > 0)
                return ServiceResult<List<Branch>>.ValidationError($"Không tồn tại chi nhánh: {string.Join(", ", missing)}");

            // BranchCode không có ràng buộc unique: trùng mã thì lấy 1 chi nhánh cho mỗi mã
            return ServiceResult<List<Branch>>.Success(
                branches.GroupBy(b => b.BranchCode, StringComparer.OrdinalIgnoreCase).Select(g => g.First()).ToList());
        }

        private static List<VoucherBranchDto> ToBranchDtos(Voucher voucher) =>
            voucher.VoucherBranches
                .Where(vb => vb.Branch != null)
                .Select(vb => new VoucherBranchDto { BranchCode = vb.Branch.BranchCode, BranchName = vb.Branch.BranchName })
                .OrderBy(b => b.BranchCode)
                .ToList();

        private VoucherDto ToDto(Voucher voucher) => new VoucherDto
        {
            Infor = new VoucherBasicInfor
            {
                VoucherId = voucher.VoucherId,
                VoucherCode = voucher.VoucherCode,
                DiscountPercent = voucher.DiscountPercent * 100.0f
            },
            Branches = ToBranchDtos(voucher),
            Purpose = voucher.Purpose,
            StartDate = voucher.StartDate,
            EndDate = voucher.EndDate,
            UsageLimit = voucher.UsageLimit,
            UsageCount = voucher.UsageCount,
            Creator = voucher.Creator,
            BeUsed = VoucherStatus(voucher)
        };

        /// <summary>Ghép 2 điều kiện bằng cách thay tham số (EF dịch được, khác với Expression.Invoke).</summary>
        private static Expression<Func<Voucher, bool>> AndAlso(Expression<Func<Voucher, bool>> left, Expression<Func<Voucher, bool>> right)
        {
            var param = left.Parameters[0];
            var rightBody = new ReplaceParameterVisitor(right.Parameters[0], param).Visit(right.Body)!;
            return Expression.Lambda<Func<Voucher, bool>>(Expression.AndAlso(left.Body, rightBody), param);
        }

        private sealed class ReplaceParameterVisitor(ParameterExpression from, ParameterExpression to) : ExpressionVisitor
        {
            protected override Expression VisitParameter(ParameterExpression node) => node == from ? to : base.VisitParameter(node);
        }
        #endregion

        private UsedStatus VoucherStatus(Voucher voucher)
        {
            if(DateTime.UtcNow > voucher.EndDate || voucher.UsageCount >= voucher.UsageLimit)
            {
                return UsedStatus.Expired;
            }
            else if(DateTime.UtcNow < voucher.StartDate)
            {
                return UsedStatus.UpComing;
            }
            else
            {
                return UsedStatus.Active;
            }
        }
        private bool VoucherDiscountCheck(CreateVoucherDto dto)
        {
            return dto.DiscountPercent >= 0f && dto.DiscountPercent <= 100f && !float.IsNaN(dto.DiscountPercent);
        }

        protected override ServiceResult ValidateCreatedDto(CreateVoucherDto createDto)
        {
            if (!VoucherCodeFormat.IsValid(createDto.VoucherCode))
                return ServiceResult.ValidationError($"VoucherCode chỉ gồm chữ số, tối đa {VoucherCodeFormat.MaxLength} ký tự");
            if (createDto.UsageLimit < 0)
                return ServiceResult.ValidationError("UsageLimit không được âm");
            if (createDto.EndDate != null && createDto.StartDate > createDto.EndDate)
                return ServiceResult.ValidationError("StartDate phải trước hoặc bằng EndDate");
            return VoucherDiscountCheck(createDto)
                ? ServiceResult.Success()
                : ServiceResult.ValidationError("DiscountPercent phải trong khoảng 0–100");
        }
    }
}
