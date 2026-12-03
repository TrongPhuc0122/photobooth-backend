using System.Security.Cryptography;
using System.Text;
using Application.DTOs.Identites.Payment;
using Application.Interfaces;
using Application.Interfaces.Commons;
using Domain.Entities;
using Microsoft.Extensions.Options;
using Shared;
using Shared.Results;

namespace Application.Services;

public class PaymentNotifyServices : IPaymentNotificationService
{
    private readonly IGenericRepository<PaymentNotification, int> _notificationRepository;
    private readonly IGenericRepository<Payment, int> _paymentRepository;
    private readonly EpayOptions _options;
    private readonly IEPAYClientService _epay;
    private readonly IUnitOfWork _unitOfWork;

    public PaymentNotifyServices(
        IGenericRepository<PaymentNotification, int> notificationRepository,
        IGenericRepository<Payment, int> paymentRepository,
        IOptions<EpayOptions> options,
        IEPAYClientService epay,
        IUnitOfWork unitOfWork)
    {
        _notificationRepository = notificationRepository;
        _paymentRepository = paymentRepository;
        _options = options.Value;
        _unitOfWork = unitOfWork;
        _epay = epay;
    }

    public async Task<ServiceResult<PaymentNotifyDto>> EPAY_Request(CreatePaymentNotifyDto dto)
    {
        var now = DateTime.UtcNow;
        var errors = new List<string>();
        var payment = _paymentRepository.GetSingleByCondition(p => p.map_id == dto.MapId && p.account_no == dto.VaAcc);

        if(payment == null)
        {
            return ServiceResult<PaymentNotifyDto>.Success(new PaymentNotifyDto
            {
                ResponseCode = "11",
                ResponseMessage = NotifyResponseMessage["11"]
            });
        }

        if (string.IsNullOrWhiteSpace(dto.RequestId)) errors.Add(nameof(dto.RequestId));
        if (string.IsNullOrWhiteSpace(dto.ReferenceId)) errors.Add(nameof(dto.ReferenceId));
        if (string.IsNullOrWhiteSpace(dto.MapId)) errors.Add(nameof(dto.MapId));
        if (string.IsNullOrWhiteSpace(dto.Signature)) errors.Add(nameof(dto.Signature));
        if (string.IsNullOrWhiteSpace(dto.MerchantCode)) errors.Add(nameof(dto.MerchantCode));
        if (string.IsNullOrWhiteSpace(dto.VaName)) errors.Add(nameof(dto.VaName));
        if (string.IsNullOrWhiteSpace(dto.VaAcc)) errors.Add(nameof(dto.VaAcc));

        if (errors.Count > 0)
        {
            return ServiceResult<PaymentNotifyDto>.Success(new PaymentNotifyDto
            {
                ResponseCode = "124",
                ResponseMessage = $"{NotifyResponseMessage["124"]}: {string.Join(", ", errors)}"
            });
        }

        if (dto.RequestId.Length > 50) errors.Add(nameof(dto.RequestId));
        if (dto.ReferenceId.Length > 50) errors.Add(nameof(dto.ReferenceId));
        if (dto.MapId.Length > 50) errors.Add(nameof(dto.MapId));
        if (dto.Signature.Length > 200) errors.Add(nameof(dto.Signature));
        if (dto.MerchantCode.Length > 50) errors.Add(nameof(dto.MerchantCode));
        if (dto.VaName.Length > 50) errors.Add(nameof(dto.VaName));
        if (dto.VaAcc.Length > 50) errors.Add(nameof(dto.VaAcc));

        if (errors.Count > 0)
        {
            return ServiceResult<PaymentNotifyDto>.Success(new PaymentNotifyDto
            {
                ResponseCode = "124",
                ResponseMessage = $"{NotifyResponseMessage["124"]}: {string.Join(", ", errors)} vượt quá độ dài cho phép"
            });
        }
        
        var isDuplicateReferenceId =  _notificationRepository.CheckContains(r => r.ReferenceId == dto.ReferenceId);

        if (isDuplicateReferenceId)
        {
            return ServiceResult<PaymentNotifyDto>.Success(new PaymentNotifyDto
            {
                ResponseCode = "102",
                ResponseMessage = NotifyResponseMessage["102"]
            });
        }
        if (!VerifySignature(dto, _options.PublicKey))
        {
            return ServiceResult<PaymentNotifyDto>.Success(new PaymentNotifyDto
            {
                ResponseCode = "103",
                ResponseMessage = NotifyResponseMessage["103"]
            });
        }
        if(dto.MerchantCode != _options.MerchantCode)
        {
            return ServiceResult<PaymentNotifyDto>.Success(new PaymentNotifyDto
            {
                ResponseCode = "110",
                ResponseMessage = NotifyResponseMessage["110"]
            });
        }
        
        var nowVn = PaymentConstants.NowVn();
        if(nowVn > payment.CreatedAt.AddMinutes(15))
        {
            return ServiceResult<PaymentNotifyDto>.Success(new PaymentNotifyDto
            {
                ResponseCode = "99",
                ResponseMessage = NotifyResponseMessage["99"]
            });
        }

        payment.Status = PaymentStatus.Paid;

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
        await _unitOfWork.SaveChangesAsync();
        
        return ServiceResult<PaymentNotifyDto>.Success(new PaymentNotifyDto
        {
            ResponseCode = "200",
            ResponseMessage = NotifyResponseMessage["200"]
        });
    }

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
        var rawData = $"{dto.RequestId}|{dto.ReferenceId}|{dto.RequestTime:yyyy-MM-dd HH:mm:ss}|{dto.Amount}|{dto.Fee}|{dto.VaAcc}|{dto.MapId}";
        var dataBytes = Encoding.UTF8.GetBytes(rawData);
        var signatureBytes = Convert.FromBase64String(dto.Signature);

        using var rsa = RSA.Create();
        rsa.ImportSubjectPublicKeyInfo(Convert.FromBase64String(publicKeyBase64), out _);

        return rsa.VerifyData(dataBytes, signatureBytes, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
    }
}