using Application.Interfaces;
using Application.Services.Commons;
using Application.DTOs.Identites;
using Application.DTOs.Commons;
using Application.Interfaces.Commons;
using AutoMapper;
using Domain.Entities;
using Shared.Results;
using Shared;
using System.Linq.Expressions;

namespace Application.Services
{
    public class InvoiceService : GenericService<Invoice, InvoiceDto, CreateInvoicesDto, int>, IInvoiceService
    {
        private readonly IGenericRepository<Voucher, int> _voucherRepository;
        private readonly IGenericRepository<Booths, Guid> _boothRepository;

        public InvoiceService(
            IGenericRepository<Invoice, int> repository,
            IGenericRepository<Voucher, int> voucherRepository,
            IGenericRepository<Booths, Guid> boothRepository,
            IMapper mapper,
            IUnitOfWork unitOfWork
        ) : base(repository, mapper, unitOfWork)
        {
            _voucherRepository = voucherRepository;
            _boothRepository = boothRepository;
        }

        public async Task<ServiceResult<InvoiceDto>> CreateInvoice(Guid boothId, CreateInvoicesDto dto)
        {
            var check = CheckExist(boothId);
            if (!check.IsSuccess)
            {
                return ServiceResult<InvoiceDto>.InternalServerError(check.Message);
            }
            Voucher? voucher = null;
            if (dto.VoucherCode != null)
            {
                var status = VoucherStatus(dto.VoucherCode);
                if(status == UsedStatus.UpComing)
                    return ServiceResult<InvoiceDto>.ValidationError("Voucher chưa diễn ra");
                if(status == UsedStatus.Expired)
                {
                    return ServiceResult<InvoiceDto>.ValidationError("Voucher đã hết hạn");
                }
                voucher = _voucherRepository.GetSingleByCondition(v => v.VoucherCode == dto.VoucherCode);
                if (status == UsedStatus.Active)
                {
                    voucher.UsageCount++;
                    _voucherRepository.Update(voucher);
                }
            }
            try
            {
                Invoice invoice = new Invoice
                {
                    InvoiceCode = $"INV-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..8].ToUpper()}",
                    BoothId = boothId,
                    VoucherId = voucher?.VoucherId,
                    Price = dto.Price,
                    FinalPrice = voucher != null 
                                    ? dto.Price * (decimal)(1.0f - voucher.DiscountPercent)
                                    : dto.Price,
                    FlowStatus = true,
                    Quantity = dto.Quantity,
                    PaymentMethod = dto.PaymentMethod,
                    CreatedAt = DateTime.UtcNow
                };
                _repository.Add(invoice);
                await _unitOfWork.SaveChangesAsync();
                var result = new InvoiceDto
                {
                    Infor = {
                        Price = invoice.Price,
                        DiscountPercent = voucher != null ? voucher.DiscountPercent * 100.0f : 0,
                        FinalPrice = invoice.FinalPrice
                    },
                    InvoiceCode = invoice.InvoiceCode,
                    VoucherCode = voucher?.VoucherCode,
                    CreatedAt = invoice.CreatedAt
                };
                return ServiceResult<InvoiceDto>.Success(result);
            }
            catch(Exception ex)
            {
                return ServiceResult<InvoiceDto>.InternalServerError($"Lỗi tạo Invoice: {ex.Message}");
            }
        }
        public ServiceResult<PagedResult<InvoiceDto>> GetAll(InvoiceQueryParameters parameters)
        {
            var genericParams = parameters.ToGenericQueryParameters();
            Expression<Func<Invoice, bool>>? predicate = null;
            if (parameters.BoothId.HasValue || parameters.VoucherId.HasValue || parameters.FromDate.HasValue || parameters.ToDate.HasValue)
            {
                predicate = i =>
                    (!parameters.BoothId.HasValue || i.BoothId == parameters.BoothId.Value) &&
                    (!parameters.VoucherId.HasValue || i.VoucherId == parameters.VoucherId.Value) &&
                    (!parameters.FromDate.HasValue || i.CreatedAt >= parameters.FromDate.Value) &&
                    (!parameters.ToDate.HasValue || i.CreatedAt <= parameters.ToDate.Value);
            }

            string[] searchProperties = {"InvoiceCode"};
            string[] includes = {"Booth", "Voucher"};
            var pagedEntities = _repository.GetPaged(predicate, genericParams, searchProperties, includes);
            var result = pagedEntities.Items.Select(i => new InvoiceDto
            {
                Infor =
                {
                    Price = i.Price,
                    DiscountPercent = i.Voucher != null ? i.Voucher.DiscountPercent * 100.0f : 0,
                    FinalPrice = i.FinalPrice,
                    InvoiceId = i.InvoiceId,
                    Quantity = i.Quantity,
                },
                VoucherCode = i.Voucher?.VoucherCode,
                InvoiceCode = i.InvoiceCode,
                CreatedAt = i.CreatedAt,
            });
            var pagedResult = new PagedResult<InvoiceDto>(
                result,
                pagedEntities.TotalCount,
                pagedEntities.Index,
                pagedEntities.PageSize
            );
            return ServiceResult<PagedResult<InvoiceDto>>.Success(pagedResult);
        }
        public ServiceResult<PagedResult<DetailInvoiceDto>> GetDetailAll(InvoiceQueryParameters parameters)
        {
            var genericParams = parameters.ToGenericQueryParameters();
            string[] searchProperties = {"InvoiceCode"};
            string[] includes = {"Booth.Branch","Booth", "Voucher"};
            var pagedEntities = _repository.GetPaged(genericParams, searchProperties, includes);
            try
            {
                var result = pagedEntities.Items.Select(i => new DetailInvoiceDto
                {
                    BoothId = i.BoothId,
                    Infor =
                    {
                        InvoiceId = i.InvoiceId,
                        InvoiceCode = i.InvoiceCode,
                        BranchCode = i.Booth!.Branch.BranchCode,
                        BoothName = i.Booth.BoothName
                    },
                    Payment =
                    {
                        Price = i.Price,
                        VoucherCOde = i.Voucher?.VoucherCode,
                        DiscountPercent = i.Voucher?.DiscountPercent * 100.0f,
                        FinalPrice = i.FinalPrice,
                        Quantity = i.Quantity,
                        PaymentMethod = i.PaymentMethod
                    },
                    CreatedAt = i.CreatedAt
                });
                var pagedResult = new PagedResult<DetailInvoiceDto>(
                    result,
                    pagedEntities.TotalCount,
                    pagedEntities.Index,
                    pagedEntities.PageSize
                );
                return ServiceResult<PagedResult<DetailInvoiceDto>>.Success(pagedResult);   
            }
            catch(Exception ex)
            {
                return ServiceResult<PagedResult<DetailInvoiceDto>>.InternalServerError($"Lỗi truy vấn: {ex.Message}");
            }
        }
        public ServiceResult<DetailInvoiceDto> GetDetailById(int InvoiceId)
        {
            Invoice invoice;
            try
            {
                invoice = _repository.GetSingleByCondition(
                    i => i.InvoiceId == InvoiceId,
                    includes: ["Booth.Branch", "Booth", "Voucher"]);
            }
            catch (KeyNotFoundException)
            {
                return ServiceResult<DetailInvoiceDto>.NotFound($"Không tồn tại InvoideId = {InvoiceId}");
            }

            var result = new DetailInvoiceDto
            {
                BoothId = invoice.BoothId,
                Infor =
                {
                    InvoiceId = invoice.InvoiceId,
                    InvoiceCode = invoice.InvoiceCode,
                    BranchCode = invoice.Booth!.Branch.BranchCode,
                    BoothName = invoice.Booth.BoothName
                },
                Payment =
                {
                    Price = invoice.Price,
                    VoucherCOde = invoice.Voucher?.VoucherCode,
                    DiscountPercent = invoice.Voucher?.DiscountPercent * 100.0f,
                    FinalPrice = invoice.FinalPrice,
                    Quantity = invoice.Quantity,
                    PaymentMethod = invoice.PaymentMethod
                },
                CreatedAt = invoice.CreatedAt
            };
            return ServiceResult<DetailInvoiceDto>.Success(result);
        }
        // VALIDATOR
        public ServiceResult CheckExist(Guid boothId)
        {
            Booths booths;
            try
            {
                booths = _boothRepository.GetSingleById(boothId);
            }
            catch (KeyNotFoundException)
            {
                return ServiceResult.InternalServerError($"Không tồn tại BoothId = {boothId}");
            }
            return ServiceResult.Success();
        }
        public UsedStatus VoucherStatus(string? voucherCode)
        {
            if (voucherCode == null) return UsedStatus.NoVoucher;

            DateTime now = DateTime.UtcNow;
            Voucher voucher = _voucherRepository.GetSingleByCondition(v => v.VoucherCode == voucherCode);

            if (voucher.StartDate > now) return UsedStatus.UpComing;
            if (voucher.EndDate < now || (voucher.UsageLimit != null && voucher.UsageCount >= voucher.UsageLimit)) return UsedStatus.Expired;
            return UsedStatus.Active;
        }
    }
}