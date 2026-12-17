using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Application.DTOs.Identites.Payment;
using Application.DTOs.Realtime;
using Application.Interfaces;
using Application.Interfaces.Commons;
using Application.Interfaces.Repositories;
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
    private readonly IPaymentStatusRepository _statusRepository;

    public PaymentNotifyServices(
        IGenericRepository<PaymentNotification, int> notificationRepository,
        IGenericRepository<Payment, int> paymentRepository,
        IGenericRepository<Invoice, int> invoiceRepository,
        IOptions<EpayOptions> options,
        IEPAYClientService epay,
        IUnitOfWork unitOfWork,
        ILogger<PaymentNotifyServices> logger,
        IBoothNotifier boothNotifier,
        IPaymentStatusRepository statusRepository)
    {
        _statusRepository = statusRepository;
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
        if (dto.RequestTime == null) errors.Add(nameof(dto.RequestTime));
        if (string.IsNullOrWhiteSpace(dto.ReferenceId)) errors.Add(nameof(dto.ReferenceId));
        if (string.IsNullOrWhiteSpace(dto.MapId)) errors.Add(nameof(dto.MapId));
        if (dto.Amount == null) errors.Add(nameof(dto.Amount));
        if (string.IsNullOrWhiteSpace(dto.Signature)) errors.Add(nameof(dto.Signature));
        if (string.IsNullOrWhiteSpace(dto.MerchantCode)) errors.Add(nameof(dto.MerchantCode));
        if (dto.Fee == null) errors.Add(nameof(dto.Fee));
        if (string.IsNullOrWhiteSpace(dto.VaName)) errors.Add(nameof(dto.VaName));
        if (string.IsNullOrWhiteSpace(dto.VaAcc)) errors.Add(nameof(dto.VaAcc));

        if (errors.Count > 0)
            return Respond("124", $"{NotifyResponseMessage["124"]}: {string.Join(", ", errors)}");

        // Từ đây các trường bắt buộc đã có giá trị
        var requestId = dto.RequestId!; var referenceId = dto.ReferenceId!; var mapId = dto.MapId!;
        var merchantCode = dto.MerchantCode!; var vaName = dto.VaName!; var vaAcc = dto.VaAcc!;
        var amountReceived = dto.Amount!.Value; var fee = dto.Fee!.Value; var requestTime = dto.RequestTime!.Value;

        // 2. Vượt độ dài
        if (dto.RequestId!.Length > 50) errors.Add(nameof(dto.RequestId));
        if (dto.ReferenceId!.Length > 50) errors.Add(nameof(dto.ReferenceId));
        if (dto.MapId!.Length > 50) errors.Add(nameof(dto.MapId));
        // Tài liệu ghi Signature String(200) nhưng chữ ký mẫu (hex, RSA 1024) dài 256 ký tự => chỉ chặn chuỗi quá lớn
        if (dto.Signature!.Length > MaxSignatureLength) errors.Add(nameof(dto.Signature));
        if (dto.BankCode?.Length > 50) errors.Add(nameof(dto.BankCode));
        if (dto.BankName?.Length > 50) errors.Add(nameof(dto.BankName));
        if (dto.Remark?.Length > 500) errors.Add(nameof(dto.Remark));
        if (dto.MerchantCode!.Length > 50) errors.Add(nameof(dto.MerchantCode));
        if (dto.VaName!.Length > 50) errors.Add(nameof(dto.VaName));
        if (dto.VaAcc!.Length > 50) errors.Add(nameof(dto.VaAcc));

        if (errors.Count > 0)
            return Respond("124", $"{NotifyResponseMessage["124"]}: {string.Join(", ", errors)} vượt quá độ dài cho phép");

        // 3. Chữ ký: kiểm tra TRƯỚC khi đọc DB, chữ ký hỏng định dạng => 103 chứ không phải 500
        if (!VerifySignature(dto, _options.PublicKey))
            return Respond("103");

        if (merchantCode != _options.MerchantCode)
            return Respond("110");

        // 4. Tìm payment (repository ném KeyNotFoundException khi không thấy)
        Payment payment;
        try
        {
            payment = _paymentRepository.GetSingleByCondition(p => p.map_id == mapId && p.account_no == vaAcc, new[] { nameof(Payment.Booth) });
        }
        catch (KeyNotFoundException)
        {
            // Có thể là VA mồ côi (EPAY tạo VA nhưng mình chưa kịp lưu account_no): tiền về mà không có payment, cần đối soát tay
            _logger.LogWarning("EPAY notify không tìm thấy payment: map_id={MapId}, VaAcc={VaAcc}, ReferenceId={ReferenceId}, số tiền {Amount}",
                mapId, vaAcc, referenceId, amountReceived);
            return Respond("11");
        }

        if (_notificationRepository.CheckContains(r => r.ReferenceId == referenceId))
            return Respond("102");

        // 5. Chỉ chấp nhận payment đang chờ thanh toán (chặn notify lặp / payment đã Paid, Failed)
        if (payment.Status != PaymentStatus.Pending)
        {
            // Tiền về cho VA đã huỷ / hết hạn: cần đối soát tay với EPAY
            if (payment.Status is PaymentStatus.Cancelled or PaymentStatus.Expired)
                _logger.LogWarning("EPAY notify cho payment {PaymentId} đã {Status}: map_id={MapId}, ReferenceId={ReferenceId}, số tiền {Amount}",
                    payment.PaymentId, payment.Status, mapId, referenceId, amountReceived);
            return Respond("11", $"{NotifyResponseMessage["11"]}: giao dịch không ở trạng thái chờ thanh toán");
        }

        var nowVn = PaymentConstants.NowVn();
        if (nowVn > payment.CreatedAt.AddMinutes(15))
            return Respond("99");

        // 6. Số tiền phải khớp đúng số tiền đã đăng ký
        if (amountReceived != payment.Amount)
        {
            _logger.LogWarning("EPAY notify sai số tiền: map_id={MapId}, nhận {Received}, cần {Expected}",
                mapId, amountReceived, payment.Amount);
            return Respond("125");
        }

        // Notify và huỷ có thể đến cùng lúc (STR-NTF-05: 2/100 payment vừa được báo huỷ vừa nhận tiền).
        // Chuyển Pending -> Paid bằng UPDATE có điều kiện trong một transaction cùng với bản ghi notification:
        // chỉ một bên (notify hoặc huỷ) giành được dòng Pending. Request trùng ReferenceId chờ khoá dòng rồi thấy Paid.
        try
        {
            await _unitOfWork.BeginTransactionAsync();
            if (!await _statusRepository.TryChangeStatusAsync(payment.PaymentId, PaymentStatus.Pending, PaymentStatus.Paid))
            {
                await _unitOfWork.RollbackTransactionAsync();
                if (_notificationRepository.CheckContains(r => r.ReferenceId == referenceId))
                    return Respond("102");
                _logger.LogWarning("EPAY notify mất cuộc đua với huỷ/hết hạn cho payment {PaymentId}: map_id={MapId}, ReferenceId={ReferenceId}, số tiền {Amount}, cần đối soát tay",
                    payment.PaymentId, mapId, referenceId, amountReceived);
                return Respond("11", $"{NotifyResponseMessage["11"]}: giao dịch không ở trạng thái chờ thanh toán");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi DB khi giành payment {PaymentId} sang Paid (mở transaction/UPDATE), ReferenceId={ReferenceId}", payment.PaymentId, referenceId);
            try { await _unitOfWork.RollbackTransactionAsync(); } catch { /* transaction có thể đã đóng */ }
            return Respond("11");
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
            RequestId = requestId,
            RequestTime = requestTime,
            BankTranTime = dto.BankTranTime,
            ReferenceId = referenceId,
            MapId = mapId,
            Amount = amountReceived,
            // Cột DB chỉ rộng 200 ký tự; chữ ký đã verify xong nên chỉ cần lưu phần đầu để tra cứu
            Signature = dto.Signature!.Length > SignatureColumnLength ? dto.Signature[..SignatureColumnLength] : dto.Signature,
            MerchantCode = merchantCode,
            Fee = fee,
            VaName = vaName,
            VaAcc = vaAcc,
            BankCode = dto.BankCode,
            BankName = dto.BankName,
            Remark = dto.Remark
        };
        _notificationRepository.Add(notification);

        try
        {
            await _unitOfWork.CommitTransactionAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi lưu EPAY notify ReferenceId={ReferenceId}", referenceId);
            try { await _unitOfWork.RollbackTransactionAsync(); } catch { /* transaction có thể đã đóng */ }
            _notificationRepository.Detach(notification);
            payment.Status = PaymentStatus.Pending; // lần lưu lỗi: không để bản trong bộ nhớ báo Paid

            // 102 chỉ khi ReferenceId thật sự đã có (2 notify trùng chạy song song, unique index chặn).
            // Lỗi khác (DB lỗi...) trả 11 để EPAY đẩy lại, không được báo "đã nhận" khi chưa ghi nhận tiền.
            return _notificationRepository.CheckContains(r => r.ReferenceId == referenceId)
                ? Respond("102")
                : Respond("11");
        }

        // 7. Báo booth qua WebSocket. Đã lưu DB xong nên lỗi gửi không ảnh hưởng phản hồi cho EPAY
        if (payment.Booth != null)
        {
            try
            {
                await _boothNotifier.PaymentPaidAsync(payment.Booth.BoothId, new PaymentPaidMessage
                {
                    PaymentId = payment.PaymentId,
                    MapId = payment.map_id,
                    Amount = payment.Amount,
                    Status = payment.Status,
                    ReferenceId = referenceId,
                    PaidAt = now,
                });
            }
            catch (Exception ex)
            {
                // Tiền đã ghi nhận xong: lỗi báo booth không được làm EPAY thấy thất bại (sẽ đẩy lại)
                _logger.LogError(ex, "Gửi thông báo thanh toán tới booth thất bại, payment {PaymentId}", payment.PaymentId);
            }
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

    private const int MaxSignatureLength = 1024;
    private const int SignatureColumnLength = 200;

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
            var signatureBytes = DecodeSignature(dto.Signature!);
            if (signatureBytes == null)
                return false;

            using var rsa = RSA.Create();
            rsa.ImportSubjectPublicKeyInfo(Convert.FromBase64String(publicKeyBase64), out _);

            // Chuỗi ký (6.6.2): RequestId|ReferenceId|RequestTime|Amount|Fee|VaAcc|MapId.
            // Tài liệu không nói rõ dạng số (200000 hay 200000.00) nên thử cả hai, luôn dùng InvariantCulture.
            var time = dto.RequestTime!.Value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            foreach (var amount in NumberForms(dto.Amount!.Value))
            foreach (var fee in NumberForms(dto.Fee!.Value))
            {
                var rawData = $"{dto.RequestId}|{dto.ReferenceId}|{time}|{amount}|{fee}|{dto.VaAcc}|{dto.MapId}";
                if (rsa.VerifyData(Encoding.UTF8.GetBytes(rawData), signatureBytes, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1))
                    return true;
            }
            return false;
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException)
        {
            _logger.LogWarning(ex, "Chữ ký EPAY không hợp lệ ReferenceId={ReferenceId}", dto.ReferenceId);
            return false;
        }
    }

    // Chữ ký mẫu trong tài liệu EPAY là chuỗi hex; cũng chấp nhận Base64 (chuỗi hex hợp lệ luôn coi là hex)
    private static byte[]? DecodeSignature(string signature)
    {
        var s = signature.Trim();
        if (s.Length % 2 == 0 && s.All(Uri.IsHexDigit))
            return Convert.FromHexString(s);
        return Convert.FromBase64String(s);
    }

    // Dạng số khi đưa vào chuỗi ký: nguyên bản (giữ số 0 thừa) và đã bỏ số 0 thừa
    private static IEnumerable<string> NumberForms(decimal value)
    {
        var raw = value.ToString(CultureInfo.InvariantCulture);
        var trimmed = (value / 1.0000000000000000000000000000m).ToString(CultureInfo.InvariantCulture);
        return raw == trimmed ? new[] { raw } : new[] { raw, trimmed };
    }
}
