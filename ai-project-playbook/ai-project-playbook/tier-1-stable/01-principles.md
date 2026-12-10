# 01 — Nguyên tắc nền tảng (Tầng 1 · Ổn định)

> **Tần suất đổi:** ≤ 1 lần/năm, cần cả team review, ghi vào `CHANGELOG.md`.
> **Vai trò:** "Hiến pháp". Mọi file Tầng 2, Tầng 3 không được mâu thuẫn với file này.

## 1. Quy ước định danh (dùng thống nhất toàn bộ playbook)

| Tiền tố | Ý nghĩa | Định nghĩa tại |
|---|---|---|
| `NT-01..NT-12` | Nguyên tắc (principle) | file này §2 |
| `L0..L3` | Mức nghiêm ngặt của project (level) | file này §4 |
| `R-DEP/DEV/EXP/SUS-n` | Rule kiến trúc & module | `02` |
| `S-<NHÓM>-n` | Tiêu chuẩn kỹ thuật | `03` |
| `R-AI-n` | Rule làm việc với AI | `04` |
| `F-n` | Rule chống rot tài liệu | `05` |
| `R-PRE/BUILD/DEPLOY/RUN-n` | Rule theo phase (trước / trong / deploy / sau) | `11`–`14` |
| `G0-n, G1A-n, G1B-n, G1C-n, G2-n, G3H-n, G3M-n, G3Q-n` | Mục của gate | `tier-2-process/gates.yaml` (bảng trong `11`–`14` sinh từ đây) |
| `ADR-n`, `EXC-n` | Quyết định, ngoại lệ | `DECISIONS.md` |
| `LES-n` | Bài học tùy chỉnh | `docs/TAILORING_LESSONS.md` (project), `knowledge/tailoring-lessons.md` (playbook) |
| `Q-L1..6`, `Q-A1..`, `Q-D1..`, `Q-R1..` | Câu hỏi phân loại / Phase 0 / deploy / sau deploy | `10`, `11`, `13`, `14` |
| `RSK-n`, `DEBT-n`, `ASM-n` | Rủi ro, nợ kỹ thuật, giả định | `RISKS_AND_DEBT.md` |

**Dấu ⚙`T-nn`:** mục được phép/cần **tùy chỉnh theo project**. Cách quyết định, giá trị mặc định, ví dụ theo loại project và "sàn không được hạ" nằm ở `tier-2-process/17-tailoring-guide.md` mục T-nn. Mục **không** có ⚙ thì áp dụng nguyên văn theo mức `[Lx]`; muốn khác → EXC.

**Nguyên tắc chống trùng lặp:** gate **dẫn chiếu** ID rule, không chép lại nội dung rule. Nội dung chi tiết chỉ có ở một nơi.

## 2. Từ hạn chế của AI/Vibe coding → nguyên tắc

| ID | Hạn chế quan sát được (bài viết) | Nguyên tắc | Cưỡng chế tại |
|---|---|---|---|
| NT-01 | Chỉ tối ưu **happy path**; bias khi tự test sản phẩm của mình | Mọi luồng có danh sách ca lỗi/ngoại lệ **trước khi code** | G0-4, G1B-2 |
| NT-02 | Chạy tốt trên **localhost**: không latency, 1 user, DB cục bộ | "Chạy trên máy tôi" không phải bằng chứng; kiểm chứng ở môi trường gần production, có độ trễ thật | S-TEST-1, G1C-1, G1C-4 |
| NT-03 | Bỏ quên **concurrency / race condition** | Mọi thao tác ghi dữ liệu dùng chung nêu rõ cơ chế (transaction, lock, constraint, idempotency) | S-CON-*, G1B-7 |
| NT-04 | Bỏ quên **UX thực tế** khi thiếu spec | Mỗi màn hình khai báo đủ trạng thái | S-UX-*, `15`, G1B-8 |
| NT-05 | Dữ liệu đời thực **bẩn** | Validate ở backend (nguồn sự thật) và frontend; ràng buộc ở DB | S-DATA-*, G1B-6 |
| NT-06 | **Phân quyền / bảo mật** sơ sài, hardcode secret | Deny-by-default ở backend; secret ngoài mã nguồn; ma trận phân quyền có test | S-SEC-*, G0-7, G1C-5 |
| NT-07 | Codebase **phình to không cấu trúc** | Module có ranh giới, contract, owner, giới hạn kích thước | `02`, G1A-3 |
| NT-08 | AI **tự ý cài thư viện, phá cấu trúc** | AI làm trong phạm vi hẹp; thay đổi cấu trúc/dependency cần người duyệt và được **cưỡng chế bằng công cụ** | `04`, CODEOWNERS |
| NT-09 | Nghiệm thu bằng **nhìn demo** | "Xong" = bằng chứng tự động (CI) + người review; bằng chứng được **lưu lại** | mọi gate, `docs/gates/` |
| NT-10 | Thiếu **hạ tầng, giám sát, hồi phục** | Deploy là giai đoạn có gate riêng: rollback, backup đã restore thử, monitoring, runbook | `13`, G2 |
| NT-11 | Không ai **hiểu** code AI viết | Mỗi dòng vào hệ thống thật có một người hiểu và chịu trách nhiệm | R-AI-7, G1B-12 |
| NT-12 | Spec mơ hồ → AI đoán | Thiếu thông tin thì hỏi; giả định bắt buộc ghi vào `RISKS_AND_DEBT.md` (ASM-n) | `11`, R-AI-5 |

## 3. Năm nguyên tắc vận hành

1. **Spec trước, code sau.** Không có spec + acceptance criteria thì không giao việc cho AI.
2. **Khung trước, thịt sau.** Kiến trúc, data model, API contract, CI và test khung có trước; AI điền từng module.
3. **Prototype ≠ Production.** Code PoC không được nâng thẳng lên production.
4. **Bằng chứng, không phải cảm giác** — và bằng chứng phải được ghi lại ở nơi kiểm tra được.
5. **Có người chịu trách nhiệm** cho mỗi module, mỗi quyết định, mỗi tài liệu sống.

## 4. Mức nghiêm ngặt L0–L3 ⚙`T-01`

| Mức | Loại project | Ví dụ |
|---|---|---|
| `L0` | Prototype / PoC, sẽ bỏ hoặc viết lại | Demo ý tưởng với khách |
| `L1` | Công cụ nội bộ, ít user, dữ liệu không nhạy cảm | Tool báo cáo nội bộ |
| `L2` | Production có người dùng ngoài, có dữ liệu cá nhân thông thường | Web bán hàng, CRM |
| `L3` | Rủi ro cao: tiền thật quy mô lớn, dữ liệu cá nhân **nhạy cảm**, ngành có quy định riêng | Thanh toán, y tế, tài chính |

- Nhãn `[Lx]` trên rule/gate = **áp dụng từ mức x trở lên**. Ví dụ `[L1]` áp cho L1, L2, L3.
- Không dùng nhãn kép kiểu "[L2] ([L3] bắt buộc)". Mỗi mục chỉ có **một** mức.
- **Mức của gate không được thấp hơn mức cao nhất của các rule nó dẫn chiếu.** Muốn kiểm phần rule ở mức thấp hơn → tách thành gate riêng. Quy tắc này được `generate_gates.py --check` kiểm tự động.
- **L0 không go-live**: L0 không có G2/G3; muốn đưa ra người dùng thật → nâng mức và chạy lại Phase 0 (R-PRE-2).
- Cách chọn mức: `10-project-profile.md` §2.

## 5. Xung đột, ngoại lệ, thay đổi

- Ưu tiên: Tầng 1 > Tầng 2 > Tầng 3. Riêng **sự thật về hệ thống** (hành vi, cấu hình): code/test thắng tài liệu (F-6).
- Bỏ qua/giảm một rule → tạo `EXC-n` trong `DECISIONS.md`: lý do, phạm vi, người chịu rủi ro, người duyệt, **ngày hết hạn**. Không có ngày hết hạn = không hợp lệ. Đây là **nơi duy nhất** ghi ngoại lệ.
- Sau mỗi sự cố nghiêm trọng: "Rule/gate nào lẽ ra đã ngăn được?" → đề xuất thay đổi playbook, ghi vào `CHANGELOG.md`.
