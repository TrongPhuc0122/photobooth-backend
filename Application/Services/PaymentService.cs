using System.Collections.Concurrent;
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

        if(dto.Amount <= 0)
        {
            return ServiceResult<PaymentDto>.BadRequest("Không thể tạo thanh toán: số tiền phải lớn hơn 0");
        }

        // EPAY chỉ nhận số nguyên VNĐ: làm tròn lên một lần, dùng đúng giá trị này cho DB, EPAY và phản hồi Booth
        // (webhook báo về số tiền đã làm tròn nên phải khớp với payment.Amount)
        var amount = Math.Ceiling(dto.Amount);
        if (amount > PaymentConstants.MaxAmount)
        {
            return ServiceResult<PaymentDto>.BadRequest("Không thể tạo thanh toán: số tiền tối đa là 500.000.000đ");
        }

        // Không cho tạo trùng: booth đang có giao dịch chưa hoàn tất thì phải huỷ giao dịch cũ trước
        var active = await FindActivePaymentAsync(booth);
        if (active != null)
        {
            return ServiceResult<PaymentDto>.Conflict(
                $"PAYMENT_DUPLICATE: Booth đang có giao dịch chưa hoàn tất (PaymentId = {active.PaymentId}). Hãy huỷ giao dịch cũ trước khi tạo mới");
        }

        Payment? payment = null;
        try
        {
            var nowVn = PaymentConstants.NowVn();
            payment = new Payment
            {
                Booth = booth,                              // gán FK BoothId thật (trước đây luôn null)
                BoothPaymentId = booth.BoothPaymentId,      // trước đây hard-code = 1 cho mọi booth
                Amount = amount,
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
                amount = amount,
                start_date = startDate.ToString("yyyyMMddHHmmss"),
                end_date = endDate.ToString("yyyyMMddHHmmss"),
                condition = "03",
                customer_name = _options.CustomerName,
                request_id = GenRequestId(_options.MerchantCode, booth.BoothPaymentId),
                bank_code = "BIDV"
            };
            payment.map_id = data_regis.map_id;

            var registerResult = await _epayClient.RegisterAsync(data_regis);

            var reg = registerResult.Data;
            if (!registerResult.IsSuccess || reg == null || reg.response_code != "00")
            {
                // Chi tiết lỗi của EPAY chỉ ghi log, không trả cho Booth
                _logger.LogWarning("EPAY đăng ký VA thất bại, payment {PaymentId}: code={Code} message={Message}",
                    payment.PaymentId, reg?.response_code, reg?.message ?? registerResult.Message);
                payment.Status = PaymentStatus.Failed;
                await _unitOfWork.SaveChangesAsync();
                return ServiceResult<PaymentDto>.InternalServerError(RegisterFailedMessage);
            }

            if (string.IsNullOrWhiteSpace(reg.account_no) || string.IsNullOrWhiteSpace(reg.qr_dataRaw))
            {
                // EPAY báo "00" nhưng thiếu dữ liệu để Booth hiện QR: coi là thất bại, huỷ VA nếu đã có
                _logger.LogWarning("EPAY trả 00 nhưng thiếu account_no/qr_dataRaw, payment {PaymentId}", payment.PaymentId);
                payment.account_no = string.IsNullOrWhiteSpace(reg.account_no) ? null : reg.account_no;
                payment.Status = PaymentStatus.Failed;
                await CancelVaAsync(payment, booth);
                await _unitOfWork.SaveChangesAsync();
                return ServiceResult<PaymentDto>.InternalServerError(RegisterFailedMessage);
            }

            payment.account_no = reg.account_no;
            payment.qr_rawdata = reg.qr_dataRaw;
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
                await CancelVaAsync(payment, booth);
                await _unitOfWork.SaveChangesAsync();
            }
            // Không trả ex ra client (lộ stack trace / cấu hình)
            return ServiceResult<PaymentDto>.InternalServerError("Lỗi tạo payment");
        }
    }

    private const string RegisterFailedMessage = "Không tạo được mã thanh toán, vui lòng thử lại";

    // Huỷ VA đã đăng ký bên EPAY sau khi tạo payment thất bại (chỉ ghi log nếu huỷ cũng lỗi). Không có account_no thì không làm gì.
    private async Task CancelVaAsync(Payment payment, Booths booth)
    {
        if (payment.account_no == null) return;

        var cancelResult = await _epayClient.CancelAsync(new CreateCancelDto
        {
            map_id = payment.map_id,
            request_id = GenRequestId(_options.MerchantCode, booth.BoothPaymentId),
            account_no = payment.account_no
        });
        if (!cancelResult.IsSuccess || cancelResult.Data!.response_code != "00")
            _logger.LogWarning("Huỷ VA thất bại sau lỗi tạo payment {PaymentId}: {Message}",
                payment.PaymentId, cancelResult.Data?.message ?? cancelResult.Message);
    }

    // Giao dịch chưa hoàn tất của booth (Created / Pending còn trong 15 phút).
    // Giao dịch quá hạn được đóng luôn để không chặn booth mãi: Pending -> Expired (EPAY tự huỷ VA quá end_date,
    // không gọi EPAY), Created -> Failed (kẹt do đăng ký VA không xong).
    private async Task<Payment?> FindActivePaymentAsync(Booths booth)
    {
        var open = _repository.Query()
            .Where(p => p.BoothPaymentId == booth.BoothPaymentId
                        && (p.Status == PaymentStatus.Created || p.Status == PaymentStatus.Pending))
            .ToList();

        var limit = PaymentConstants.NowVn().AddMinutes(-PaymentConstants.ExpireMinutes);
        Payment? active = null;
        foreach (var p in open)
        {
            if (p.CreatedAt >= limit)
            {
                active ??= p;
                continue;
            }
            var to = p.Status == PaymentStatus.Pending ? PaymentStatus.Expired : PaymentStatus.Failed;
            await _statusRepository.TryChangeStatusAsync(p.PaymentId, p.Status, to);
        }
        return active;
    }

    // Các payment đang được huỷ trong tiến trình này (chặn 2 request huỷ cùng lúc cho cùng một payment).
    // Chỉ có tác dụng trong một instance; nếu chạy nhiều instance cần khoá ở DB (xem CAN-CONC-02).
    private static readonly ConcurrentDictionary<int, byte> _cancelling = new();

    // Booth huỷ giao dịch (khách bỏ thanh toán): thử huỷ mapping VA bên EPAY rồi đánh dấu Cancelled.
    // Ưu tiên thuận tiện cho khách: EPAY huỷ lỗi vẫn đánh Cancelled ở phía mình để khách thanh toán lại ngay.
    // VA cũ có thể còn sống tới end_date; tiền về VA đó sẽ được webhook trả mã 11 + log để đối soát tay.
    // TODO (Q5): báo lỗi huỷ cho Web Admin.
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
            case PaymentStatus.Pending:
                break; // tiếp tục huỷ ở phần bên dưới
            case PaymentStatus.Cancelled:
            case PaymentStatus.Expired:
            case PaymentStatus.Failed:
                // Đã kết thúc: trả về trạng thái hiện tại để booth gọi lại (retry) không bị lỗi
                return ServiceResult<PaymentDto>.Success(ToDto(payment));
            case PaymentStatus.Created:
                // Đang đăng ký VA (CreatePayment chưa xong) => chưa có account_no để huỷ
                return ServiceResult<PaymentDto>.Conflict("Payment đang đăng ký VA, thử lại sau vài giây");
        }

        // Hai request huỷ đến cùng lúc: chỉ một request được xử lý, request kia bị từ chối (Booth thử lại sau vài giây)
        if (!_cancelling.TryAdd(payment.PaymentId, 0))
            return ServiceResult<PaymentDto>.Conflict("Payment đang được huỷ, thử lại sau vài giây");

        try
        {
            // Quá end_date thì EPAY tự huỷ D.C (tài liệu mục 6.1) => không gọi EPAY, chỉ đánh dấu Expired
            if (PaymentConstants.NowVn() > payment.CreatedAt.AddMinutes(PaymentConstants.ExpireMinutes))
                return await FinishAsync(payment, PaymentStatus.Expired);

            // Chưa có account_no = chưa đăng ký D.C bên EPAY => không có gì để huỷ
            if (string.IsNullOrEmpty(payment.account_no))
                return await FinishAsync(payment, PaymentStatus.Cancelled);

            await CancelVaOnEpayAsync(payment, booth);
            return await FinishAsync(payment, PaymentStatus.Cancelled);
        }
        finally
        {
            _cancelling.TryRemove(payment.PaymentId, out _);
        }
    }

    // Gọi EPAY huỷ VA. Mọi lỗi (mã khác "00", HTTP lỗi, exception) chỉ ghi log, không làm hỏng việc huỷ của Booth.
    // Gồm cả trường hợp EPAY báo VA không có liên kết (xem như chưa đăng ký D.C).
    private async Task CancelVaOnEpayAsync(Payment payment, Booths booth)
    {
        try
        {
            var cancelResult = await _epayClient.CancelAsync(new CreateCancelDto
            {
                map_id = payment.map_id,
                request_id = GenRequestId(_options.MerchantCode, booth.BoothPaymentId),
                account_no = payment.account_no!
            });

            if (!cancelResult.IsSuccess || cancelResult.Data == null || cancelResult.Data.response_code != "00")
                _logger.LogWarning("Huỷ VA payment {PaymentId} thất bại, vẫn đánh Cancelled ở phía mình: {Code} {Message}",
                    payment.PaymentId, cancelResult.Data?.response_code, cancelResult.Data?.message ?? cancelResult.Message);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Huỷ VA payment {PaymentId} bị lỗi, vẫn đánh Cancelled ở phía mình", payment.PaymentId);
        }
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
        QR = string.Empty // payment đã kết thúc: không trả lại QR của VA đã huỷ/hết hạn (Q3)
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
