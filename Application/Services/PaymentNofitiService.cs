using System.Security.Cryptography;
using System.Text;
using Application.DTOs.Identites.Payment;
using Application.DTOs.Realtime;
using Application.Interfaces;
using Application.Interfaces.Commons;
using Domain.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shared;
using Shared.Results;

namespace Application.Services;

public class PaymentNotifyServices : IPaymentNotificationService
{
    private readonly IGenericRepository<PaymentNotification, int> _notificationRepository;
    private readonly IGenericRepository<Payment, int> _paymentRepository;
    private readonly IGenericRepository<Invoice, int> _invoiceRepository;
    private readonly EpayOptions _options;
    private readonly IEPAYClientService _epay;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<PaymentNotifyServices> _logger;
    private readonly IBoothNotifier _boothNotifier;

    public PaymentNotifyServices(
        IGenericRepository<PaymentNotification, int> notificationRepository,
        IGenericRepository<Payment, int> paymentRepository,
        IGenericRepository<Invoice, int> invoiceRepository,
        IOptions<EpayOptions> options,
        IEPAYClientService epay,
        IUnitOfWork unitOfWork,
        ILogger<PaymentNotifyServices> logger,
        IBoothNotifier boothNotifier)
    {
        _notificationRepository = notificationRepository;
        _paymentRepository = paymentRepository;
        _invoiceRepository = invoiceRepository;
        _options = options.Value;
        _unitOfWork = unitOfWork;
        _epay = epay;
        _logger = logger;
        _boothNotifier = boothNotifier;
    }

    public async Task<ServiceResult<PaymentNotifyDto>> EPAY_Request(CreatePaymentNotifyDto dto)
    {
        var now = DateTime.UtcNow;
        var errors = new List<string>();

        // 1. Thiếu trường
        if (string.IsNullOrWhiteSpace(dto.RequestId)) errors.Add(nameof(dto.RequestId));
        if (string.IsNullOrWhiteSpace(dto.ReferenceId)) errors.Add(nameof(dto.ReferenceId));
        if (string.IsNullOrWhiteSpace(dto.MapId)) errors.Add(nameof(dto.MapId));
        if (string.IsNullOrWhiteSpace(dto.Signature)) errors.Add(nameof(dto.Signature));
        if (string.IsNullOrWhiteSpace(dto.MerchantCode)) errors.Add(nameof(dto.MerchantCode));
        if (string.IsNullOrWhiteSpace(dto.VaName)) errors.Add(nameof(dto.VaName));
        if (string.IsNullOrWhiteSpace(dto.VaAcc)) errors.Add(nameof(dto.VaAcc));

        if (errors.Count > 0)
            return Respond("124", $"{NotifyResponseMessage["124"]}: {string.Join(", ", errors)}");

        // 2. Vượt độ dài
        if (dto.RequestId.Length > 50) errors.Add(nameof(dto.RequestId));
        if (dto.ReferenceId.Length > 50) errors.Add(nameof(dto.ReferenceId));
        if (dto.MapId.Length > 50) errors.Add(nameof(dto.MapId));
        if (dto.Signature.Length > 200) errors.Add(nameof(dto.Signature));
        if (dto.MerchantCode.Length > 50) errors.Add(nameof(dto.MerchantCode));
        if (dto.VaName.Length > 50) errors.Add(nameof(dto.VaName));
        if (dto.VaAcc.Length > 50) errors.Add(nameof(dto.VaAcc));

        if (errors.Count > 0)
            return Respond("124", $"{NotifyResponseMessage["124"]}: {string.Join(", ", errors)} vượt quá độ dài cho phép");

        // 3. Chữ ký: kiểm tra TRƯỚC khi đọc DB, chữ ký hỏng định dạng => 103 chứ không phải 500
        if (!VerifySignature(dto, _options.PublicKey))
            return Respond("103");

        if (dto.MerchantCode != _options.MerchantCode)
            return Respond("110");

        // 4. Tìm payment (repository ném KeyNotFoundException khi không thấy)
        Payment payment;
        try
        {
            payment = _paymentRepository.GetSingleByCondition(p => p.map_id == dto.MapId && p.account_no == dto.VaAcc, new[] { nameof(Payment.Booth) });
        }
        catch (KeyNotFoundException)
        {
            return Respond("11");
        }

        if (_notificationRepository.CheckContains(r => r.ReferenceId == dto.ReferenceId))
            return Respond("102");

        // 5. Chỉ chấp nhận payment đang chờ thanh toán (chặn notify lặp / payment đã Paid, Failed)
        if (payment.Status != PaymentStatus.Pending)
        {
            // Tiền về cho VA đã huỷ / hết hạn: cần đối soát tay với EPAY
            if (payment.Status is PaymentStatus.Cancelled or PaymentStatus.Expired)
                _logger.LogWarning("EPAY notify cho payment {PaymentId} đã {Status}: map_id={MapId}, ReferenceId={ReferenceId}, số tiền {Amount}",
                    payment.PaymentId, payment.Status, dto.MapId, dto.ReferenceId, dto.Amount);
            return Respond("11", $"{NotifyResponseMessage["11"]}: giao dịch không ở trạng thái chờ thanh toán");
        }

        var nowVn = PaymentConstants.NowVn();
        if (nowVn > payment.CreatedAt.AddMinutes(15))
            return Respond("99");

        // 6. Số tiền phải khớp đúng số tiền đã đăng ký
        if (dto.Amount != payment.Amount)
        {
            _logger.LogWarning("EPAY notify sai số tiền: map_id={MapId}, nhận {Received}, cần {Expected}",
                dto.MapId, dto.Amount, payment.Amount);
            return Respond("125");
        }

        payment.Status = PaymentStatus.Paid;

        // Hóa đơn đã lập trước khi tiền về (FlowStatus = false): giờ đã thu tiền thì tính doanh thu.
        // Lưu cùng một SaveChanges với trạng thái Paid.
        if (!string.IsNullOrEmpty(payment.InvoiceCode))
        {
            var invoice = _invoiceRepository.Query().FirstOrDefault(i => i.InvoiceCode == payment.InvoiceCode);
            if (invoice != null)
                invoice.FlowStatus = true;
            else
                _logger.LogWarning("Payment {PaymentId} gắn InvoiceCode {InvoiceCode} nhưng không tìm thấy hóa đơn",
                    payment.PaymentId, payment.InvoiceCode);
        }

        var notification = new PaymentNotification
        {
            ReceivedAt = now,
            PaymentId = payment.PaymentId,
            RequestId = dto.RequestId,
            RequestTime = dto.RequestTime,
            BankTranTime = dto.BankTranTime,
            ReferenceId = dto.ReferenceId,
            MapId = dto.MapId,
            Amount = dto.Amount,
            Signature = dto.Signature,
            MerchantCode = dto.MerchantCode,
            Fee = dto.Fee,
            VaName = dto.VaName,
            VaAcc = dto.VaAcc,
            BankCode = dto.BankCode,
            BankName = dto.BankName,
            Remark = dto.Remark
        };
        _notificationRepository.Add(notification);

        try
        {
            await _unitOfWork.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            // Unique index trên ReferenceId: 2 notify trùng chạy song song -> request thứ hai rơi vào đây
            _logger.LogError(ex, "Lỗi lưu EPAY notify ReferenceId={ReferenceId}", dto.ReferenceId);
            _notificationRepository.Detach(notification);
            return Respond("102");
        }

        // 7. Báo booth qua WebSocket. Đã lưu DB xong nên lỗi gửi không ảnh hưởng phản hồi cho EPAY
        if (payment.Booth != null)
        {
            await _boothNotifier.PaymentPaidAsync(payment.Booth.BoothId, new PaymentPaidMessage
            {
                PaymentId = payment.PaymentId,
                MapId = payment.map_id,
                Amount = payment.Amount,
                Status = payment.Status,
                ReferenceId = dto.ReferenceId,
                PaidAt = now,
            });
        }
        else
        {
            _logger.LogWarning("Payment {PaymentId} không gắn booth, không gửi được thông báo", payment.PaymentId);
        }

        return Respond("200");
    }

    private static ServiceResult<PaymentNotifyDto> Respond(string code, string? message = null)
        => ServiceResult<PaymentNotifyDto>.Success(new PaymentNotifyDto
        {
            ResponseCode = code,
            ResponseMessage = message ?? NotifyResponseMessage[code]
        });

    private static readonly Dictionary<string,string> NotifyResponseMessage = new()
    {
        ["200"] = "Thành công",
        ["99"] = "Timeout",
        ["11"] = "Thất bại",
        ["102"] = "Trùng ReferenceId",
        ["103"] = "Sai chữ ký",
        ["110"] = "Sai PartnerCode",
        ["125"] = "Sai số tiền",
        ["124"] = "Thiếu trường",
    };

    private bool VerifySignature(CreatePaymentNotifyDto dto, string publicKeyBase64)
    {
        if (string.IsNullOrWhiteSpace(publicKeyBase64))
        {
            _logger.LogError("Thiếu cấu hình Epay:PublicKey, từ chối mọi notify");
            return false;
        }
        try
        {
            var rawData = $"{dto.RequestId}|{dto.ReferenceId}|{dto.RequestTime:yyyy-MM-dd HH:mm:ss}|{dto.Amount}|{dto.Fee}|{dto.VaAcc}|{dto.MapId}";
            var dataBytes = Encoding.UTF8.GetBytes(rawData);
            var signatureBytes = Convert.FromBase64String(dto.Signature);

            using var rsa = RSA.Create();
            rsa.ImportSubjectPublicKeyInfo(Convert.FromBase64String(publicKeyBase64), out _);

            return rsa.VerifyData(dataBytes, signatureBytes, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException)
        {
            _logger.LogWarning(ex, "Chữ ký EPAY không hợp lệ ReferenceId={ReferenceId}", dto.ReferenceId);
            return false;
        }
    }
}