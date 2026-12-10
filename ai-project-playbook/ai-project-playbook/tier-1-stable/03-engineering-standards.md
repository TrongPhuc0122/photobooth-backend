# 03 — Tiêu chuẩn kỹ thuật (Tầng 1 · Ổn định)

> Nguồn sự thật duy nhất cho các chuẩn kỹ thuật. Gate dẫn chiếu ID ở đây. Ngưỡng số nằm ở `10-project-profile.md` §3.

## A. Dữ liệu & validation
- **S-DATA-1** `[L1]` Validate ở backend (nguồn sự thật) và frontend (trải nghiệm).
- **S-DATA-2** `[L1]` Giả định dữ liệu bẩn: sai định dạng, rỗng, quá dài, ký tự đặc biệt/Unicode/emoji, khoảng trắng, trùng lặp.
- **S-DATA-3** `[L1]` Ràng buộc toàn vẹn ở DB (NOT NULL, UNIQUE, CHECK, FK trong module — R-DEP-7).
- **S-DATA-4** `[L1]` Tiền/số lượng dùng decimal hoặc số nguyên đơn vị nhỏ nhất, không float. Thời điểm đã xảy ra lưu **UTC**; sự kiện tương lai theo giờ địa phương (lịch hẹn) lưu thêm **timezone ID** (ví dụ `Asia/Ho_Chi_Minh`).
- **S-DATA-5** ⚙`T-12` `[L2]` Xóa mềm hay xóa cứng với dữ liệu quan trọng là quyết định có ADR.

## B. Concurrency & nhất quán
- **S-CON-1** `[L1]` Thao tác nhiều bước thay đổi dữ liệu nằm trong transaction (xuyên module: `02` §4).
- **S-CON-2** ⚙`T-13` `[L2]` Tài nguyên khan hiếm (kho, số dư, slot, mã giảm giá): khóa, optimistic locking hoặc update nguyên tử có điều kiện. Cấm "đọc rồi ghi" rời rạc.
- **S-CON-3** ⚙`T-13` `[L2]` Thao tác có thể gửi trùng: idempotency key hoặc unique constraint.
- **S-CON-4** `[L2]` Test mô phỏng đồng thời cho luồng tiền, kho, số dư, slot.
- **S-CON-5** `[L2]` Pool kết nối DB, worker, timeout cấu hình dựa trên số đo (load test).
- **S-CON-6** `[L2]` Cấm "dual write": ghi DB rồi publish event/gọi HTTP ngoài transaction mà không có transactional outbox hoặc cơ chế bù (`02` §4).

## C. Xử lý lỗi
- **S-ERR-1** `[L1]` Phân biệt lỗi người dùng (4xx, thông điệp thân thiện) và lỗi hệ thống (5xx, log chi tiết, người dùng thấy mã tham chiếu).
- **S-ERR-2** `[L1]` Không nuốt lỗi im lặng; không lộ stack trace ra người dùng.
- **S-ERR-3** `[L2]` Gọi ra ngoài có timeout, retry giới hạn + backoff, hành vi khi thất bại hẳn.
- **S-ERR-4** `[L1]` Có xử lý cho 404, 403, 500, mất mạng, hết phiên.

## D. Bảo mật & phân quyền
- **S-SEC-1** `[L0]` Không hardcode secret; quét secret bằng **pre-commit** (L0) và **CI** (từ L1, xem G1A-2).
- **S-SEC-2** `[L1]` Authentication + authorization kiểm tra ở backend cho mỗi request; deny-by-default.
- **S-SEC-3** `[L2]` Ma trận phân quyền (vai trò × tài nguyên × hành động) ở `docs/authz-matrix.md`, có test cho cả ca **bị từ chối**.
- **S-SEC-4** `[L1]` Chống lỗ hổng cơ bản: truy vấn tham số hóa, mã hóa đầu ra (XSS), CSRF, kiểm tra upload, chống IDOR (kiểm tra quyền sở hữu đối tượng).
- **S-SEC-5** `[L1]` Phiên/token có hạn, refresh, đăng xuất; UI xử lý hết hạn mượt.
- **S-SEC-6** `[L2]` Rate limit cho đăng nhập, OTP, tìm kiếm, tạo hàng loạt.
- **S-SEC-7** ⚙`T-19, T-12` `[L2]` Dữ liệu cá nhân: biết lưu gì, ở đâu, bao lâu, ai xem; mã hóa khi lưu/truyền; có đường xóa/xuất; tuân thủ quy định áp dụng (xác minh khung pháp lý hiện hành khi lập profile).
- **S-SEC-8** `[L2]` Audit log cho hành động nhạy cảm.
- **S-SEC-9** `[L1]` Quét lỗ hổng dependency trong CI; cập nhật bản vá theo nhịp.
- **S-SEC-10** `[L1]` HTTPS, header bảo mật, CORS chặt.
- **S-SEC-11** `[L0]` Secret **đã lộ** (commit, log, chat, prompt) → **xoay vòng ngay**. Xóa commit/lịch sử là không đủ.
- **S-SEC-12** ⚙`T-20` `[L1]` **Checklist bảo mật** = các rule trong mục D này **áp dụng cho mức của project**, tick khi qua G1C-6. `[L3]` có thêm threat model (STRIDE hoặc tương đương) ở `docs/threat-model.md`.

## E. Trải nghiệm người dùng (checklist chi tiết: `15-ux-states-checklist.md`)
- **S-UX-1** `[L1]` Mỗi màn hình có đủ trạng thái: loading · empty · error · success · partial/offline.
- **S-UX-2** `[L1]` Nút gây ghi dữ liệu bị khóa khi đang xử lý (kết hợp S-CON-3 phía backend).
- **S-UX-3** `[L1]` Thông báo lỗi nói chuyện gì xảy ra + làm gì tiếp.
- **S-UX-4** ⚙`T-21` `[L1]` Responsive trên thiết bị/trình duyệt mục tiêu của profile (tối thiểu 1 desktop + 1 mobile).
- **S-UX-5** `[L2]` Thử với mạng chậm/chập chờn.
- **S-UX-6** ⚙`T-21` `[L2]` Truy cập cơ bản: tương phản, nhãn form, bàn phím.

## F. Kiểm thử & kiểm chứng
- **S-TEST-1** ⚙`T-14` `[L1]` Tháp test: nhiều unit → integration với **DB thật** (container) → ít e2e cho luồng sống còn.
- **S-TEST-2** `[L1]` Logic lõi (tiền, quyền, state machine) có test ca biên và ca lỗi.
- **S-TEST-3** `[L1]` Test chạy trong CI; merge bị chặn khi CI đỏ (branch protection).
- **S-TEST-4** `[L2]` Contract test cho API giữa module và với client.
- **S-TEST-5** `[L1]` Smoke test sau deploy chạy bằng một lệnh.
- **S-TEST-6** ⚙`T-15` `[L2]` Load test tới N× tải kỳ vọng (N, mục tiêu p95, tỉ lệ lỗi ở profile §3).
- **S-TEST-7** `[L1]` Bug production → test tái hiện trước, sửa sau.
- **S-TEST-8** `[L1]` Chất lượng test (đặc biệt test do AI viết): xem R-AI-9. Độ phủ (coverage) chỉ để tìm vùng thiếu test, không phải mục tiêu.

## G. Quan sát & vận hành
- **S-OBS-1** `[L1]` Log có cấu trúc, có level, correlation id; không log secret/PII.
- **S-OBS-2** `[L2]` Log tập trung, tìm kiếm được.
- **S-OBS-3** `[L1]` Health endpoint (liveness/readiness).
- **S-OBS-4** ⚙`T-16` `[L2]` Metrics: tỉ lệ lỗi, độ trễ p50/p95/p99, CPU/RAM/đĩa, kết nối DB, độ sâu hàng đợi.
- **S-OBS-5** ⚙`T-16` `[L2]` Alert theo ngưỡng ở profile §3, có người nhận và hướng dẫn xử lý trong RUNBOOK; đã thử bắn.
- **S-OBS-6** `[L1]` Restart policy + phát hiện crash-loop.

## H. Hạ tầng & phát hành
- **S-OPS-1** ⚙`T-18` `[L1]` Tách dev/prod; staging riêng `[L2]`. Khác biệt giữa môi trường chỉ nằm ở biến môi trường.
- **S-OPS-2** `[L1]` Build tái lập được; cùng một artifact đi qua các môi trường.
- **S-OPS-3** ⚙`T-18` `[L2]` CI/CD tự động; deploy không gián đoạn hoặc có cửa sổ bảo trì được thông báo.
- **S-OPS-4** ⚙`T-17` `[L1]` Backup tự động, lưu ngoài máy chủ chính, **đã restore thử thành công**.
- **S-OPS-5** `[L1]` Kế hoạch rollback cho code và dữ liệu (R-EXP-4); diễn tập ở `[L2]`.
- **S-OPS-6** `[L2]` Giới hạn tài nguyên và cảnh báo chi phí.

## I. Tính năng LLM trong sản phẩm (chỉ áp dụng nếu sản phẩm gọi LLM) ⚙`T-22`
- **S-LLM-1** `[L1]` Coi **mọi đầu vào** đưa vào prompt (người dùng, tài liệu, web, email) là không tin cậy. Thiết kế cho prompt injection: tách chỉ dẫn hệ thống khỏi dữ liệu; không để nội dung bên ngoài thay đổi quyền.
- **S-LLM-2** `[L1]` Coi **đầu ra của model** là không tin cậy: validate theo schema; mã hóa trước khi hiển thị; không thực thi trực tiếp (SQL, shell, HTML, URL) khi chưa kiểm tra.
- **S-LLM-3** `[L2]` Công cụ (tool/function) model được gọi theo **allowlist + quyền tối thiểu**; hành động có hậu quả (gửi tiền, xóa, gửi ra ngoài) cần người xác nhận.
- **S-LLM-4** `[L2]` Có **bộ đánh giá (eval set)** cho tác vụ chính, chạy khi đổi prompt/model; kết quả ghi lại.
- **S-LLM-5** `[L1]` Ghim phiên bản model; có timeout, fallback khi nhà cung cấp lỗi/chậm.
- **S-LLM-6** `[L1]` Giới hạn chi phí: ngân sách token, rate limit theo user, cảnh báo chi phí.
- **S-LLM-7** `[L2]` Quyết định rõ dữ liệu nào (PII, bí mật kinh doanh) được gửi tới nhà cung cấp LLM; điều khoản lưu trữ dữ liệu của nhà cung cấp; log prompt có che PII.
