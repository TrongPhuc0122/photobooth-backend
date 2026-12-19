using Application.Interfaces;
using Application.Services.Commons;
using Application.DTOs.Identites;
using Application.DTOs.Commons;
using Application.Interfaces.Commons;
using Application.Interfaces.Repositories;
using AutoMapper;
using Domain.Entities;
using Shared.Results;
using Shared;
using Shared.Constants;
using System.Linq.Expressions;

namespace Application.Services
{
    public class InvoiceService : GenericService<Invoice, InvoiceDto, CreateInvoicesDto, int>, IInvoiceService
    {
        private readonly IGenericRepository<Voucher, int> _voucherRepository;
        private readonly IGenericRepository<Booths, Guid> _boothRepository;
        private readonly IGenericRepository<VoucherBranch, int> _voucherBranchRepository;
        private readonly IVoucherUsageRepository _voucherUsage;
        private readonly IGenericRepository<Payment, int> _paymentRepository;

        public InvoiceService(
            IGenericRepository<Invoice, int> repository,
            IGenericRepository<Voucher, int> voucherRepository,
            IGenericRepository<Booths, Guid> boothRepository,
            IVoucherUsageRepository voucherUsage,
            IGenericRepository<Payment, int> paymentRepository,
            IGenericRepository<VoucherBranch, int> voucherBranchRepository,
            IMapper mapper,
            IUnitOfWork unitOfWork
        ) : base(repository, mapper, unitOfWork)
        {
            _voucherRepository = voucherRepository;
            _boothRepository = boothRepository;
            _voucherUsage = voucherUsage;
            _paymentRepository = paymentRepository;
            _voucherBranchRepository = voucherBranchRepository;
        }

        public async Task<ServiceResult<InvoiceDto>> CreateInvoice(Guid boothId, CreateInvoicesDto dto)
        {
            var check = CheckExist(boothId);
            if (!check.IsSuccess)
            {
                return ServiceResult<InvoiceDto>.NotFound(check.Message);
            }
            Voucher? voucher = null;
            if (!string.IsNullOrWhiteSpace(dto.VoucherCode))
            {
                // Ma voucher chi gom chu so: sai dinh dang thi khoi tra DB
                if (!VoucherCodeFormat.IsValid(dto.VoucherCode))
                    return ServiceResult<InvoiceDto>.ValidationError("Voucher không tồn tại");
                voucher = _voucherRepository.Query().FirstOrDefault(v => v.VoucherCode == dto.VoucherCode);
                if (voucher == null)
                    return ServiceResult<InvoiceDto>.ValidationError("Voucher không tồn tại");
                // Voucher gán chi nhánh cụ thể: chỉ booth thuộc các chi nhánh đó được dùng
                var boothBranchId = _boothRepository.Query().Where(b => b.BoothId == boothId).Select(b => b.BranchId).FirstOrDefault();
                var voucherId = voucher.VoucherId;
                var branchIds = _voucherBranchRepository.Query().Where(vb => vb.VoucherId == voucherId).Select(vb => vb.BranchId).ToList();
                if (branchIds.Count > 0 && !branchIds.Contains(boothBranchId))
                    return ServiceResult<InvoiceDto>.ValidationError("Voucher không áp dụng cho chi nhánh này");
                var status = VoucherStatus(voucher);
                if(status == UsedStatus.UpComing)
                    return ServiceResult<InvoiceDto>.ValidationError("Voucher chưa diễn ra");
                if(status == UsedStatus.Expired)
                {
                    return ServiceResult<InvoiceDto>.ValidationError("Voucher đã hết hạn");
                }
            }
            if(dto.Quantity <= 0) return ServiceResult<InvoiceDto>.InternalServerError("Lỗi tạo hóa đơn: Số lượng in ra không thể bé hơn 1");
            
            var finalPrice = CalcFinalPrice(dto.Price, voucher);

            // Kiểm tra payment TRƯỚC khi giữ lượt voucher, để từ chối thì không phải trả lại lượt
            var flow = ResolveFlowStatus(boothId, dto, finalPrice);
            if (!flow.IsSuccess)
                return ServiceResult<InvoiceDto>.ValidationError(flow.Message);
            var (flowStatus, payment) = flow.Data;

            if (voucher != null)
            {
                // Giu 1 luot bang UPDATE co dieu kien: 2 booth dung cung luc khong vuot UsageLimit
                if (!await _voucherUsage.TryConsumeAsync(voucher.VoucherId, DateTime.UtcNow))
                    return ServiceResult<InvoiceDto>.ValidationError("Voucher đã hết lượt sử dụng");
            }
            try
            {
                Invoice invoice = new Invoice
                {
                    InvoiceCode = $"INV-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..8].ToUpper()}",
                    BoothId = boothId,
                    VoucherId = voucher?.VoucherId,
                    Price = dto.Price,
                    FinalPrice = finalPrice,
                    FlowStatus = flowStatus,
                    Quantity = dto.Quantity,
                    PaymentMethod = dto.PaymentMethod,
                    CreatedAt = DateTime.UtcNow
                };
                _repository.Add(invoice);
                // Liên kết payment -> invoice. Payment chưa Paid thì khi EPAY báo Paid
                // (PaymentNotifyServices) sẽ tìm invoice theo mã này và bật FlowStatus = true
                if (payment != null)
                    payment.InvoiceCode = invoice.InvoiceCode;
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
                // Hoa don khong tao duoc => tra lai luot voucher da giu
                if (voucher != null)
                    await _voucherUsage.ReleaseAsync(voucher.VoucherId);
                return ServiceResult<InvoiceDto>.InternalServerError($"Lỗi tạo Invoice: {ex.Message}");
            }
        }

        // FlowStatus = hóa đơn đã được xác nhận thu tiền, chỉ hóa đơn true mới tính doanh thu.
        // - Cash: booth thu trực tiếp -> true.
        // - Banking: đọc trạng thái Payment (EPAY). Paid -> true; Created/Pending -> false, chờ EPAY báo Paid.
        //   Không gửi PaymentId (booth bản cũ) -> false.
        // - Momo, VNPT: chưa có luồng thanh toán, tạm giữ như cũ (true), xử lý sau.
        private ServiceResult<(bool FlowStatus, Payment? Payment)> ResolveFlowStatus(
            Guid boothId, CreateInvoicesDto dto, decimal finalPrice)
        {
            if (dto.PaymentMethod != PaymentMethodStatus.Banking)
                return ServiceResult<(bool, Payment?)>.Success((true, null));

            if (dto.PaymentId is not int paymentId)
                return ServiceResult<(bool, Payment?)>.Success((false, null));

            Payment payment;
            try
            {
                payment = _paymentRepository.GetSingleByCondition(
                    p => p.PaymentId == paymentId, [nameof(Payment.Booth)]);
            }
            catch (KeyNotFoundException)
            {
                return ServiceResult<(bool, Payment?)>.ValidationError($"Không tồn tại PaymentId = {paymentId}");
            }

            // Booth chỉ được dùng payment của chính nó
            if (payment.Booth?.BoothId != boothId)
                return ServiceResult<(bool, Payment?)>.ValidationError("Payment không thuộc booth này");

            // Một payment chỉ gắn với một hóa đơn
            if (!string.IsNullOrEmpty(payment.InvoiceCode))
                return ServiceResult<(bool, Payment?)>.ValidationError(
                    $"Payment đã được dùng cho hóa đơn {payment.InvoiceCode}");

            if (payment.Amount != finalPrice)
                return ServiceResult<(bool, Payment?)>.ValidationError(
                    $"Số tiền thanh toán ({payment.Amount}) không khớp giá hóa đơn ({finalPrice})");

            return payment.Status switch
            {
                PaymentStatus.Paid => ServiceResult<(bool, Payment?)>.Success((true, payment)),
                PaymentStatus.Created or PaymentStatus.Pending => ServiceResult<(bool, Payment?)>.Success((false, payment)),
                _ => ServiceResult<(bool, Payment?)>.ValidationError($"Payment ở trạng thái {payment.Status}, không thể lập hóa đơn")
            };
        }

        // Tinh bang decimal (float lam 0.1 thanh 0.0999...), chan giam gia ngoai 0-100%, lam tron ve dong
        private static decimal CalcFinalPrice(decimal price, Voucher? voucher)
        {
            if (voucher == null) return price;
            var discount = Math.Clamp((decimal)voucher.DiscountPercent, 0m, 1m);
            return Math.Round(price * (1m - discount), 0, MidpointRounding.AwayFromZero);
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
                return ServiceResult.NotFound($"Không tồn tại BoothId = {boothId}");
            }
            return ServiceResult.Success();
        }
        public UsedStatus VoucherStatus(string? voucherCode)
        {
            if (voucherCode == null) return UsedStatus.NoVoucher;

            var voucher = _voucherRepository.Query().FirstOrDefault(v => v.VoucherCode == voucherCode);
            // Ma khong ton tai: coi nhu khong dung duoc (truoc day nem KeyNotFoundException => 500)
            return voucher == null ? UsedStatus.Expired : VoucherStatus(voucher);
        }

        private static UsedStatus VoucherStatus(Voucher voucher)
        {
            DateTime now = DateTime.UtcNow;
            if (voucher.StartDate > now) return UsedStatus.UpComing;
            if (voucher.EndDate < now || (voucher.UsageLimit != null && voucher.UsageCount >= voucher.UsageLimit)) return UsedStatus.Expired;
            return UsedStatus.Active;
        }
    }
}