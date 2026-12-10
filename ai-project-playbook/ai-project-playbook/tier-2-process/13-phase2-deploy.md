# 13 — Phase 2: Khi deploy (Tầng 2 · Quy trình chung)

> Deploy lần đầu là một **dự án con**, không phải bấm nút. Ghi kết quả gate vào `docs/gates/G2-<ngày>.md`.

## 1. Rule
- **R-DEPLOY-1** `[L1]` Không deploy từ máy cá nhân; deploy qua CI/CD với artifact bất biến (S-OPS-2).
- **R-DEPLOY-2** `[L1]` Secret riêng từng môi trường; staging và prod không dùng chung DB.
- **R-DEPLOY-3** `[L1]` Thay đổi hạ tầng được ghi lại (IaC trong `ops/` hoặc `docs/RUNBOOK.md`).
- **R-DEPLOY-4** `[L2]` Có kế hoạch go-live: thứ tự, người, thời điểm, **tiêu chí dừng/rollback**, người quyết định.
- **R-DEPLOY-5** `[L2]` Triển khai tăng dần (canary/blue-green/nhóm thử) khi có thể (T-18).
- **R-DEPLOY-6** `[L2]` Không deploy khi không có người theo dõi (cuối ngày, trước nghỉ lễ).

## 2. Câu hỏi trước khi deploy
| # | Câu hỏi | Mức |
|---|---|---|
| Q-D1 | Cấu hình tài nguyên dựa trên **số đo** nào (load test), không phải cảm giác? | L2 |
| Q-D2 | Secret ở đâu, ai truy cập được, xoay vòng thế nào? | L1 |
| Q-D3 | DNS, SSL (tự gia hạn?), reverse proxy, firewall, cổng mở đã kiểm tra? | L1 |
| Q-D4 | Migration trên dữ liệu thật mất bao lâu, có khóa bảng, có expand/contract? | L1 |
| Q-D5 | Bản phát hành lỗi thì mất **bao lâu** để quay lại? Ai quyết định? | L1 |
| Q-D6 | Backup đã **restore thử** chưa? Thời gian restore có đạt RTO? | L1 |
| Q-D7 | Service sập: ai biết đầu tiên, bằng cách nào, ai xử lý? | L1 |
| Q-D8 | Dữ liệu seed, tài khoản test/mặc định có lọt vào prod? | L1 |
| Q-D9 | Dịch vụ ngoài dùng key/webhook đúng môi trường prod? Giới hạn, phí? | L1 |
| Q-D10 | Người dùng được thông báo gì? Kênh hỗ trợ? | L2 |
| Q-D11 | Có chạy song song hệ thống cũ? Kế hoạch chuyển đổi dữ liệu? | L2 |
| Q-D12 | Công cụ/agent AI có lỡ được cấp credential prod không? | L1 |

## 3. GATE G2 — Cho phép go-live

<!-- BEGIN GENERATED: G2 — sửa ở gates.yaml, không sửa tay -->
| ID | Điều kiện | Rule | Mức | Kiểm tra | Bằng chứng | Ghi chú |
|---|---|---|---|---|---|---|
| **Hạ tầng & phát hành** |||||||
| G2-1 | CI/CD deploy staging → prod bằng cùng artifact | S-OPS-2, R-DEPLOY-1 | L1 | Tự động | link pipeline |  |
| G2-2 | Biến môi trường prod khớp `ENV_INVENTORY.md`; không secret trong repo/image/log | S-SEC-1 | L1 | Tự động + Thủ công | output kiểm tra |  |
| G2-3 | HTTPS hợp lệ, header bảo mật, CORS chặt, cổng thừa đã đóng | S-SEC-10 | L1 | Tự động | báo cáo quét | (scanner) |
| G2-4 | Restart policy, giới hạn tài nguyên, health check | S-OBS-3, S-OBS-6 | L1 | Thủ công | cấu hình trong `ops/` |  |
| G2-5 | Staging đã chạy smoke + e2e + UAT | S-OPS-1 | L2 | Tự động + Thủ công | link CI |  |
| G2-6 | Rollback code + dữ liệu **đã diễn tập** | S-OPS-5 | L2 | Thủ công | thời gian rollback trong gate record |  |
| G2-7 | Deploy không gián đoạn hoặc cửa sổ bảo trì đã thông báo | S-OPS-3 | L2 | Thủ công | thông báo bảo trì / cấu hình deploy |  |
| **Dữ liệu** |||||||
| G2-8 | Backup tự động, lưu ngoài máy chủ chính | S-OPS-4 | L1 | Thủ công | cấu hình |  |
| G2-9 | Restore thử thành công; đạt RPO ‹rpo› / RTO ‹rto› | S-OPS-4 | L1 | Thủ công | thời gian đo được |  |
| G2-10 | Migration dữ liệu cũ chạy thử trên bản sao + đối chiếu số liệu | — | L2 | Thủ công | báo cáo đối chiếu |  |
| G2-11 | Không còn dữ liệu seed/test; tài khoản mặc định đã xóa/đổi | — | L1 | Thủ công | kết quả truy vấn kiểm tra dữ liệu/tài khoản |  |
| **Hiệu năng & ổn định** |||||||
| G2-12 | Load test đạt ngưỡng profile (‹load_factor›×, p95 ≤ ‹p95_target›); kế thừa G1C-3 nếu hạ tầng không đổi | S-TEST-6 | L2 | Tự động | báo cáo |  |
| G2-13 | Pool DB, timeout, bộ nhớ cấu hình theo số đo | S-CON-5 | L2 | Thủ công | cấu hình + số đo tham chiếu |  |
| G2-14 | Thử DB/dịch vụ ngoài chậm hoặc chết (chaos cơ bản) | S-ERR-3 | L3 | Thủ công | báo cáo |  |
| **Bảo mật** |||||||
| G2-15 | Quét lỗ hổng dependency/image sạch (hoặc EXC) | S-SEC-9 | L1 | Tự động | báo cáo |  |
| G2-16 | Không endpoint debug/admin mở ra ngoài | S-SEC-2 | L1 | Thủ công | danh sách route/endpoint đã rà |  |
| G2-17 | Rate limit, chống brute force bật | S-SEC-6 | L2 | Thủ công | cấu hình rate limit + kết quả thử |  |
| G2-18 | Audit log hoạt động; log không lộ PII/secret | S-SEC-8, S-OBS-1 | L2 | Thủ công | mẫu log |  |
| G2-19 | Rà soát tuân thủ dữ liệu cá nhân | S-SEC-7 | L2 | Thủ công | checklist |  |
| G2-20 | Đánh giá bảo mật độc lập, lỗi nghiêm trọng đã xử lý | S-SEC-12 | L3 | Thủ công | báo cáo |  |
| G2-21 | Công cụ/agent AI không có credential prod | R-AI-12 | L1 | Thủ công | danh sách quyền |  |
| **Quan sát & vận hành** |||||||
| G2-22 | Log tập trung, tìm được theo correlation id | S-OBS-2 | L2 | Thủ công | truy vấn log mẫu theo correlation id |  |
| G2-23 | Dashboard + alert theo ngưỡng profile (‹alert_thresholds›), đã thử bắn | S-OBS-4, S-OBS-5 | L2 | Thủ công | ảnh alert test |  |
| G2-24 | `RUNBOOK.md` đủ (start/stop, deploy, rollback, sự cố, liên hệ); RUNBOOK/ENV_INVENTORY/DECISIONS không `STALE` | F-5 | L1 | Tự động + Thủ công | output freshness |  |
| G2-25 | Người trực & kênh sự cố đã xác định | — | L2 | Thủ công | RUNBOOK §5 | Solo: alert về điện thoại cá nhân + giờ hỗ trợ công bố cho người dùng |
| **Con người & kinh doanh** |||||||
| G2-26 | UAT được người nghiệp vụ xác nhận | — | L1 | Thủ công | chữ ký trong gate record |  |
| G2-27 | Kế hoạch go-live + tiêu chí dừng/rollback | R-DEPLOY-4 | L2 | Thủ công | gate record |  |
| G2-28 | Thông báo người dùng + kênh hỗ trợ | — | L2 | Thủ công | nội dung thông báo |  |
| G2-29 | Smoke test sau deploy chạy bằng một lệnh | S-TEST-5 | L1 | Tự động | lệnh |  |
| G2-30 | Tính năng LLM: ghim phiên bản model, timeout/fallback, giới hạn chi phí token | S-LLM-5, S-LLM-6 | L1 | Thủ công | ADR + cấu hình | Chỉ khi có tính năng LLM |
| G2-31 | Tính năng LLM: chính sách dữ liệu gửi nhà cung cấp, điều khoản lưu trữ, log prompt che PII | S-LLM-7 | L2 | Thủ công | ADR | Chỉ khi có tính năng LLM |
| G2-32 | Kế hoạch rollback code + bù trừ dữ liệu được viết trong RUNBOOK (diễn tập: G2-6) | S-OPS-5 | L1 | Thủ công | RUNBOOK §2 |  |
<!-- END GENERATED: G2 -->

Không đạt mục bắt buộc → **không go-live**, trừ khi có EXC (rủi ro, người chịu, hạn khắc phục).
