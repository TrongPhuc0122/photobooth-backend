using System.Diagnostics;
using System.Linq.Expressions;
using System.Reflection.Metadata;
using System.Text.Json;
using Application.DTOs.Commons;
using Application.DTOs.Identites.Payment;
using Application.Interfaces;
using Application.Interfaces.Commons;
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
        ILogger<PaymentService> logger
    ) : base(repository, mapper, unitOfWork)
    {
        _boothRepository = boothRepository;
        _notifyRepositpry = notifyRepository;
        _options = options.Value;
        _epayClient = ePAYClient;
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
                    await _epayClient.CancelAsync(cancel);
                }
                await _unitOfWork.SaveChangesAsync();
            }
            // Không trả ex ra client (lộ stack trace / cấu hình)
            return ServiceResult<PaymentDto>.InternalServerError("Lỗi tạo payment");
        }
    }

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
