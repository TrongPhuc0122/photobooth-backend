# 10 — Project Profile (Tầng 2 · template → cài thành `docs/PROFILE.md`)

> Owner: <tech owner> · Last verified: <YYYY-MM-DD> · Review: mỗi milestone hoặc khi scope/rủi ro đổi · Source of truth: file này
> **Playbook version dùng:** `1.2`
> Nơi **duy nhất** chứa mức nghiêm ngặt, tham số, ngưỡng, stack của project. Cách quyết định từng mục: `17-tailoring-guide.md` (mã ⚙`T-nn`). Quy trình: `16-install-and-customize.md`.
> Cột **Key** được `tools/generate_gates.py` đọc — không đổi tên key. Project L0: chỉ cần điền §1, §2, §8 (xem `18-quick-start.md`).

## 1. Thông tin cơ bản

| Mục | Giá trị |
|---|---|
| Tên project | |
| Mục tiêu kinh doanh (1 câu) | |
| Loại sản phẩm (web / mobile / API / batch / nội bộ) | |
| Người dùng & số **đồng thời** dự kiến (ngày 1 / 6 tháng / 2 năm) | |
| Vòng đời (bỏ đi / ~1 năm / dài hạn) | |
| Product owner · Tech owner | |

## 2. Chọn mức nghiêm ngặt ⚙`T-01` — trả lời TRƯỚC mọi câu hỏi khác

Lấy **mức cao nhất** mà một câu "Có" kéo tới.

| # | Câu hỏi phân loại | Có → tối thiểu | Trả lời |
|---|---|---|---|
| Q-L1 | Chỉ để demo/thử ý tưởng, chắc chắn sẽ bỏ hoặc viết lại, không đưa cho người dùng thật? (Nếu "Có" và mọi câu dưới "Không" → L0) | L0 | |
| Q-L2 | Có người dùng thật ngoài người làm ra nó (kể cả đồng nghiệp nội bộ)? | L1 | |
| Q-L3 | Có người dùng **ngoài tổ chức**, **hoặc** lưu dữ liệu cá nhân của **người ngoài tổ chức** (khách hàng, đối tác, công dân)? *Dữ liệu nhân viên chỉ dùng để đăng nhập/phân quyền không tính.* | L2 | |
| Q-L4 | Xử lý tiền/số dư/tồn kho có giá trị thật? | L2 | |
| Q-L5 | Dữ liệu cá nhân **nhạy cảm** (sức khỏe, tài chính cá nhân, sinh trắc học, vị trí chính xác, trẻ em…) — kể cả của nhân viên — hoặc ngành có quy định riêng (y tế, tài chính, bảo hiểm…)? | L3 | |
| Q-L6 | Sự cố gây thiệt hại tài chính/an toàn/uy tín nghiêm trọng hoặc khó đảo ngược? | L3 | |

> Ghi chú pháp lý: luật bảo vệ dữ liệu cá nhân áp cho mọi dữ liệu cá nhân, kể cả của nhân viên; nghĩa vụ cơ bản nằm ở S-SEC-7 (áp từ L2) và ở mục tối thiểu cho L1 trong `17` T-19. Chỉ dữ liệu **nhạy cảm** hoặc ngành có quy định riêng mới đẩy lên L3. Xác minh khung pháp lý hiện hành khi lập profile.

**Kết quả phân loại** (máy đọc):

| Key | Giá trị | Ghi chú |
|---|---|---|
| level | | `L0` / `L1` / `L2` / `L3` |
| team_mode | | `team` / `solo` (§5) |
| llm_features | | `yes` / `no` — sản phẩm có gọi LLM không (bật `03` mục I, T-22) |

Lý do chọn mức: ______

## 3. Tham số & ngưỡng

Để trống cột "Giá trị" = dùng mặc định theo mức. Ghi **lý do** nếu khác mặc định. Không hạ dưới "Sàn" trong `17`.

| Tham số | Key | T-nn | Mặc định L1 | Mặc định L2 | Mặc định L3 | Giá trị | Lý do nếu khác |
|---|---|---|---|---|---|---|---|
| Kích thước file / hàm / module / PR (dòng, giới hạn mềm) | size_limits | T-04 | 400/60/8k/600 | 300/50/5k/400 | 300/50/5k/400 | | |
| Thời gian dựng project từ máy sạch | setup_time | T-05 | 30 phút | 15 phút | 15 phút | | |
| Thời gian chạy toàn bộ unit test | unit_test_time | T-05 | 3 phút | 2 phút | 2 phút | | |
| Ngân sách trả nợ kỹ thuật mỗi chu kỳ | debt_budget | T-08 | – | 10–20% | 15–25% | | |
| Hệ số load test (× tải đồng thời kỳ vọng) | load_factor | T-15 | – | 3 | 5 | | |
| Mục tiêu độ trễ p95 (API chính) | p95_target | T-15 | – | 500 ms | 300 ms | | |
| Tỉ lệ lỗi 5xx tối đa | error_rate_max | T-15 | 2% | 1% | 0.1% | | |
| Ngưỡng alert | alert_thresholds | T-16 | – | lỗi/p95 > 2× mục tiêu trong 5 phút; CPU/RAM/đĩa > 85%; backup thất bại | như L2 + on-call | | |
| SLO khả dụng | slo | T-16 | – | 99.5% | 99.9% | | |
| RPO (mất dữ liệu tối đa) | rpo | T-17 | 24 giờ | 4 giờ | 1 giờ | | |
| RTO (thời gian phục hồi tối đa) | rto | T-17 | 1 ngày | 4 giờ | 1 giờ | | |
| Tần suất backup | backup_freq | T-17 | hằng ngày | hằng ngày + PITR nếu RPO < 24h | PITR | | |
| Staging riêng | staging | T-18 | không bắt buộc | bắt buộc | bắt buộc | | |
| Chiến lược deploy | deploy_strategy | T-18 | cửa sổ bảo trì | rolling / blue-green | blue-green / canary | | |
| Review code | review_policy | T-24 | 1 người | 1 người hiểu module | 2 người, 1 có chuyên môn bảo mật | | |
| Kiểm thử bảo mật | security_testing | T-20 | checklist L1 | checklist + quét tự động | + threat model + đánh giá độc lập | | |
| Mutation testing / chèn lỗi | mutation_testing | T-14 | – | chèn lỗi thủ công mỗi milestone | mutation testing logic lõi | | |
| Thiết bị / trình duyệt / a11y mục tiêu | ux_targets | T-21 | 1 desktop + 1 mobile | 2 trình duyệt + mobile | + chuẩn a11y cụ thể | | |
| Số ngày của "mỗi milestone" (cho script freshness) | doc_milestone_days | T-25 | 90 | 60 | 60 | | |

## 4. Quyết định & stack (mỗi lựa chọn quan trọng → ADR)

| Hạng mục | T-nn | Lựa chọn | ADR |
|---|---|---|---|
| Kiến trúc (mặc định modular monolith) | T-03 | | |
| Cấu trúc thư mục theo stack | T-02 | | |
| Backend / Frontend / DB / Queue / Cache | T-02 | | |
| Cách nhất quán xuyên module (UoW / outbox) | T-06 | | |
| Công cụ kiểm tra ranh giới module | T-07 | | |
| Công cụ test (unit / integration / e2e / load / mutation) | T-14 | | |
| Logging / metrics / alert | T-16 | | |
| Hosting / CI/CD | T-18 | | |
| Quản lý secret | – | | |
| Công cụ AI, chế độ (gợi ý/agent), quyền, tài khoản bot | T-23 | | |
| Feature flag (dùng/không, công cụ) | T-10 | | |
| Version API công khai | T-11 | | |
| Chính sách lưu trữ / xóa mềm-cứng / ẩn danh hóa | T-12 | | |
| Tài nguyên khan hiếm & cơ chế đồng thời (liệt kê; chi tiết trong spec) | T-13 | | |
| Quy định pháp lý / ngành / hợp đồng áp dụng | T-19 | | |

## 5. Chế độ đội ngũ ⚙`T-09`

`solo` = **một người** phát triển. Đội từ 2 người dùng `team` (review chéo lẫn nhau).

**Cấu hình bắt buộc khi `solo`** — để branch protection và CODEOWNERS vẫn hoạt động (GitHub/GitLab không cho tác giả tự approve PR của mình):
1. **Agent dùng tài khoản bot riêng** để commit và mở PR. Người là CODEOWNER và approve PR của bot như bình thường → R-AI-2 vẫn được cưỡng chế bằng công cụ.
2. **PR do chính người viết**: dùng ruleset cho phép chủ repo bypass **có ghi log**, kèm job CI `protected-paths-check`: nếu diff chạm đường dẫn được bảo vệ mà PR không có nhãn `reviewed-self` và ghi chú self-review → CI đỏ.
3. Không tắt branch protection; không merge bằng quyền admin ngoài cơ chế ở bước 2.

**Thay thế được phép mà không cần EXC:**

| Rule / gate gốc | Thay thế khi `solo` |
|---|---|
| R-SUS-2 bus factor ≥ 2 | Tài liệu kiến trúc module lõi + bản ghi walkthrough + người dự phòng được chỉ định có quyền truy cập |
| R-SUS-8, G1C-11, G3Q-4 onboarding với người mới | Dựng lại từ máy/container sạch **chỉ theo README**, ghi chỗ vấp |
| T-24, G1B-12 review bởi người khác | PR của bot: người approve. PR của người: self-review sau ≥ 12 giờ theo checklist + nhãn `reviewed-self` + review AI độc lập. L3 vẫn bắt buộc reviewer bên ngoài cho thay đổi lõi |
| G2-25 người trực | Alert về điện thoại cá nhân + giờ hỗ trợ công bố cho người dùng |

## 6. Module lõi

Danh sách đầy đủ ở `docs/MODULE_MAP.md`. Module **lõi** (mức kiểm thử cao nhất; có thể áp mức cao hơn mức project — `17` T-01): ______

## 7. Ngoại lệ & giả định (chỉ link)

- Ngoại lệ đang hiệu lực: `EXC-___` (chi tiết ở `docs/DECISIONS.md`)
- Giả định chưa xác nhận: `docs/RISKS_AND_DEBT.md` mục ASM

## 8. Phê duyệt

`Profile approved by <tên> on <YYYY-MM-DD>` — commit cùng `docs/gates/G0-<ngày>.md`. Sau khi duyệt hoặc mỗi lần sửa: chạy `tools/generate_gates.py project` để sinh lại GATES_EFFECTIVE và PR template.
