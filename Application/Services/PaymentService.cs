using System.Diagnostics;
using System.Linq.Expressions;
using System.Reflection.Metadata;
using System.Text.Json;
using Application.DTOs.Commons;
using Application.DTOs.Identites.Payment;
using Application.Interfaces;
using Application.Interfaces.Commons;
using Application.Interfaces.Repositories;
using Application.Services.Commons;
using AutoMapper;
using Domain.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shared;
using Shared.QueryParameter;
using Shared.Results;

namespace Application.Services;

public class PaymentService : GenericService<Payment, PaymentDto, CreatePaymentDto, int>, IPaymentService
{
    private readonly IGenericRepository<Booths, Guid> _boothRepository;
    private readonly IGenericRepository<PaymentNotification, int> _notifyRepositpry;
    private readonly IEPAYClientService _epayClient;
    private readonly IPaymentStatusRepository _statusRepository;
    private readonly EpayOptions _options;
    private readonly ILogger<PaymentService> _logger;
    public PaymentService(
        IGenericRepository<Payment, int> repository,
        IGenericRepository<Booths, Guid> boothRepository,
        IGenericRepository<PaymentNotification, int> notifyRepository,
        IMapper mapper,
        IUnitOfWork unitOfWork,
        IOptions<EpayOptions> options,
        IEPAYClientService ePAYClient,
        IPaymentStatusRepository statusRepository,
        ILogger<PaymentService> logger
    ) : base(repository, mapper, unitOfWork)
    {
        _boothRepository = boothRepository;
        _notifyRepositpry = notifyRepository;
        _options = options.Value;
        _epayClient = ePAYClient;
        _statusRepository = statusRepository;
        _logger = logger;
    }

    public async Task<ServiceResult<PaymentDto>> CreatePayment(CreatePaymentDto dto, Guid BoothId)
    {
        Booths booth;
        try
        {
            booth = _boothRepository.GetSingleById(BoothId);
        }
        catch (KeyNotFoundException)
        {
            return ServiceResult<PaymentDto>.NotFound($"Không tồn tại BoothId = {BoothId}");
        }

        Payment? payment = null;
        try
        {
            var nowVn = PaymentConstants.NowVn();
            payment = new Payment
            {
                Booth = booth,                              // gán FK BoothId thật (trước đây luôn null)
                BoothPaymentId = booth.BoothPaymentId,      // trước đây hard-code = 1 cho mọi booth
                Amount = dto.Amount,
                Status = PaymentStatus.Created,
                CreatedAt = nowVn,
            };
            _repository.Add(payment);
            await _unitOfWork.SaveChangesAsync();

            DateTime startDate = nowVn;
            DateTime endDate = nowVn.AddMinutes(15);

            var data_regis = new CreateRegisterReqDto
            {
                map_id = GenRegisterMapId(booth.BoothPaymentId, payment.PaymentId),
                amount = dto.Amount,
                start_date = startDate.ToString("yyyyMMddHHmmss"),
                end_date = endDate.ToString("yyyyMMddHHmmss"),
                condition = "03",
                customer_name = _options.CustomerName,
                request_id = GenRequestId(_options.MerchantCode, booth.BoothPaymentId),
                bank_code = "BIDV"
            };
            payment.map_id = data_regis.map_id;

            var registerResult = await _epayClient.RegisterAsync(data_regis);

            if (!registerResult.IsSuccess || registerResult.Data!.response_code != "00")
            {
                payment.Status = PaymentStatus.Failed;
                await _unitOfWork.SaveChangesAsync();
                return ServiceResult<PaymentDto>.InternalServerError(
                    registerResult.Data?.message ?? "Đăng ký DC thất bại 00");
            }

            payment.account_no = registerResult.Data.account_no;
            payment.qr_rawdata = registerResult.Data.qr_dataRaw;
            payment.Status = PaymentStatus.Pending;
            await _unitOfWork.SaveChangesAsync();

            var result = new PaymentDto
            {
                PaymentId = payment.PaymentId,
                Amount = payment.Amount,
                Status = payment.Status,
                QR = payment.qr_rawdata
            };

            return ServiceResult<PaymentDto>.Success(result);
        }
        catch(Exception ex)
        {
            _logger.LogError(ex, "Lỗi tạo payment cho booth {BoothId}", BoothId);
            if(payment != null)
            {
                payment.Status = PaymentStatus.Failed;
                if(payment.account_no != null)
                {
                    var cancel = new CreateCancelDto
                    {
                        map_id = payment.map_id,
                        request_id = GenRequestId(_options.MerchantCode, booth.BoothPaymentId),
                        account_no = payment.account_no
                    };
                    var cancelResult = await _epayClient.CancelAsync(cancel);
                    if (!cancelResult.IsSuccess || cancelResult.Data!.response_code != "00")
                        _logger.LogWarning("Huỷ VA thất bại sau lỗi tạo payment {PaymentId}: {Message}",
                            payment.PaymentId, cancelResult.Data?.message ?? cancelResult.Message);
                }
                await _unitOfWork.SaveChangesAsync();
            }
            // Không trả ex ra client (lộ stack trace / cấu hình)
            return ServiceResult<PaymentDto>.InternalServerError("Lỗi tạo payment");
        }
    }

    // Booth huỷ giao dịch (khách bỏ thanh toán): huỷ mapping VA bên EPAY rồi mới đánh dấu Cancelled.
    // Thứ tự này đảm bảo: nếu EPAY huỷ lỗi thì VA vẫn sống và payment vẫn Pending, tiền về vẫn được ghi nhận.
    public async Task<ServiceResult<PaymentDto>> CancelPayment(int paymentId, Guid boothId)
    {
        var payment = _repository.Query().FirstOrDefault(p => p.PaymentId == paymentId);
        if (payment == null)
            return ServiceResult<PaymentDto>.NotFound($"Không tồn tại PaymentId = {paymentId}");

        var booth = _boothRepository.Query().FirstOrDefault(b => b.BoothId == boothId);
        if (booth == null || payment.BoothPaymentId != booth.BoothPaymentId)
            return ServiceResult<PaymentDto>.Forbidden("Payment không thuộc booth này");

        switch (payment.Status)
        {
            case PaymentStatus.Paid:
                return ServiceResult<PaymentDto>.Conflict("Khách đã thanh toán, không thể huỷ");
            case PaymentStatus.Cancelled:
            case PaymentStatus.Expired:
            case PaymentStatus.Failed:
                // Đã kết thúc: trả về trạng thái hiện tại để booth gọi lại (retry) không bị lỗi
                return ServiceResult<PaymentDto>.Success(ToDto(payment));
            case PaymentStatus.Created:
                // Đang đăng ký VA (CreatePayment chưa xong) => chưa có account_no để huỷ
                return ServiceResult<PaymentDto>.Conflict("Payment đang đăng ký VA, thử lại sau vài giây");
        }

        // Quá end_date thì EPAY tự huỷ D.C (tài liệu mục 6.1) => không gọi EPAY, chỉ đánh dấu Expired
        if (PaymentConstants.NowVn() > payment.CreatedAt.AddMinutes(PaymentConstants.ExpireMinutes))
            return await FinishAsync(payment, PaymentStatus.Expired);

        if (string.IsNullOrEmpty(payment.account_no))
            return await FinishAsync(payment, PaymentStatus.Cancelled);

        var cancelResult = await _epayClient.CancelAsync(new CreateCancelDto
        {
            map_id = payment.map_id,
            request_id = GenRequestId(_options.MerchantCode, booth.BoothPaymentId),
            account_no = payment.account_no
        });

        if (!cancelResult.IsSuccess || cancelResult.Data!.response_code != "00")
        {
            var message = cancelResult.Data?.message ?? cancelResult.Message;
            _logger.LogWarning("Huỷ VA payment {PaymentId} thất bại: {Code} {Message}",
                payment.PaymentId, cancelResult.Data?.response_code, message);
            return ServiceResult<PaymentDto>.InternalServerError($"EPAY không huỷ được VA: {message}");
        }

        return await FinishAsync(payment, PaymentStatus.Cancelled);
    }

    // Pending -> `to` bằng UPDATE có điều kiện. Nếu webhook đã kịp chuyển sang Paid thì giữ Paid.
    private async Task<ServiceResult<PaymentDto>> FinishAsync(Payment payment, PaymentStatus to)
    {
        if (await _statusRepository.TryChangeStatusAsync(payment.PaymentId, PaymentStatus.Pending, to))
        {
            payment.Status = to;
            return ServiceResult<PaymentDto>.Success(ToDto(payment));
        }

        _logger.LogWarning("Payment {PaymentId} đổi trạng thái trong lúc huỷ, không đánh dấu {Status}",
            payment.PaymentId, to);
        return ServiceResult<PaymentDto>.Conflict("Trạng thái payment vừa thay đổi (có thể khách đã thanh toán), kiểm tra lại");
    }

    private static PaymentDto ToDto(Payment p) => new()
    {
        PaymentId = p.PaymentId,
        Amount = p.Amount,
        Status = p.Status,
        QR = p.qr_rawdata ?? string.Empty
    };

    public ServiceResult<PagedResult<PaymentFEDto>> GetAll(PaymentQueryParameters parameters)
    {
        try
        {
            var genericParams = new GenericQueryParameters
            {
                Take = parameters.Take,
                Index = parameters.Index,
                PageSize = parameters.PageSize,
                SortBy = parameters.SortBy,
                SortDirection = parameters.SortDirection,
                Search = parameters.Search
            };
            Expression<Func<Payment,bool>>? predicate = null;
            if(parameters.Status.HasValue || parameters.BoothId.HasValue)
            {
                predicate = p =>
                    (!parameters.Status.HasValue || p.Status == parameters.Status.Value) &&
                    (!parameters.BoothId.HasValue ||  p.Booth!.BoothId == parameters.BoothId.Value);
            }

            string[] searchProperties = { "Status", "BoothId" };
            string[] includes = { "Booth" };

            var pagedEntities = _repository.GetPaged(predicate, genericParams, searchProperties, includes);
            
            var result = pagedEntities.Items.Select(p => new PaymentFEDto
            {
                PaymentId = p.PaymentId,
                BoothId = p.Booth!.BoothId,
                BoothPaymentId = p.BoothPaymentId,
                amount = p.Amount,
                CreateAt = p.CreatedAt,
            });
            var pagedResult = new PagedResult<PaymentFEDto>(
                result,
                pagedEntities.TotalCount,
                pagedEntities.Index,
                pagedEntities.PageSize
            );
            return ServiceResult<PagedResult<PaymentFEDto>>.Success(pagedResult);
        }
        catch (Exception ex)
        {
            return ServiceResult<PagedResult<PaymentFEDto>>.InternalServerError($"Lỗi truy vấn: {ex.Message}");
        }
    }
    // map_id chứa PaymentId (duy nhất trong DB) -> không trùng giữa các booth hay các lần trong cùng một giây
    private static string GenRegisterMapId(int boothPaymentId, int paymentId)
    {
        string mapId = $"{boothPaymentId}_{paymentId}_{PaymentConstants.NowVn():yyMMddHHmmss}";

        if (mapId.Length > 50)
            throw new ArgumentException("Invalid map_id length");

        return mapId;
    }

    // request_id phải duy nhất cho mỗi lần gọi EPAY (kể cả lệnh huỷ) -> đủ ngày giờ + chuỗi ngẫu nhiên
    private static string GenRequestId(string merchant_code, int boothPaymentId)
    {
        string request_id = $"{merchant_code}_{boothPaymentId}_{PaymentConstants.NowVn():yyMMddHHmmss}_{Guid.NewGuid().ToString("N")[..8]}";
        if (request_id.Length > 50)
            throw new ArgumentException("Invalid request_id length");
        return request_id;
    }

}
