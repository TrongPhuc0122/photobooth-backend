# 12 — Phase 1: Trong khi phát triển (Tầng 2 · Quy trình chung)

> Kiến trúc: `02`. Chuẩn kỹ thuật: `03`. Rule AI: `04`. File này chỉ quy định **quy trình** và **gate** (gate dẫn chiếu ID, không chép nội dung).

## 1. Thứ tự
1. Dựng khung → **G1A**.
2. Lặp từng lát cắt dọc: spec → contract → test → AI cài đặt → tự chất vấn → CI → người review → **G1B** (mỗi PR).
3. Cuối milestone: tích hợp, hiệu năng, UX, bảo mật → **G1C**.

## 2. Rule
- **R-BUILD-1** `[L1]` Khung (skeleton) do người duyệt: cấu trúc module rỗng + README contract, `shared/` tối thiểu, CI (`templates/ci/ci-checks.md`), pre-commit, Docker local, `.env.example`, seed data (sạch + bẩn), migration runner, health endpoint, logging có correlation id, `AGENTS.md`, CODEOWNERS, PR template sinh tự động, cấu hình công cụ AI (sandbox, tài khoản bot nếu solo).
- **R-BUILD-2** `[L1]` Mọi tác vụ giao AI phải đạt **Definition of Ready** (§3).
- **R-BUILD-3** `[L0]` Phát hiện tín hiệu cảnh báo (§5) → dừng, quay về thiết kế.

## 3. Definition of Ready (trước khi giao AI)
- [ ] Có spec + AC + ca lỗi (`docs/specs/`)
- [ ] Biết module được sửa; contract xuyên module đã duyệt
- [ ] Đổi schema → migration đã duyệt (R-EXP-4)
- [ ] Test của logic lõi đã có và được duyệt (R-AI-9; test-first ở L2, R-AI-10)
- [ ] Trạng thái UI cần có đã liệt kê (`15`)

### Mẫu chỉ thị cho AI
```markdown
Đọc: AGENTS.md, docs/STATE.md, src/modules/<X>/README.md, docs/specs/<Y>.md.
Nhiệm vụ: <một việc cụ thể>.
Được sửa: src/modules/<X>/** và test tương ứng. KHÔNG sửa: shared/, api/ module khác, schema, CI, dependency/lockfile.
Đầu ra: code + test; GIẢ ĐỊNH; ca CHƯA xử lý; lệnh chạy test; tài liệu cần cập nhật.
Chạy test liên quan ở local trước khi báo xong. Thiếu thông tin: hỏi, không đoán.
```

### Câu hỏi tự chất vấn (trả lời bằng test hoặc lý giải, không bằng lời hứa)
1. Mất mạng/timeout ở bước này: dữ liệu có nửa vời không?
2. Hai người cùng thao tác trên cùng dữ liệu: có âm/trùng không?
3. Bấm 5 lần liên tục?
4. Dữ liệu rỗng / quá dài / ký tự lạ / sai định dạng?
5. Không có quyền hoặc hết phiên giữa chừng?
6. Dịch vụ ngoài chết/chậm?
7. Màn hình khi đang tải, rỗng, lỗi, trên điện thoại?
8. Lỗi xảy ra thì biết bằng log/metric nào? Log có lộ PII không?
9. Có phá contract/API/schema hiện có? Migration có expand/contract?
10. Rollback thế nào?
11. Có truy vấn N+1 hoặc truy vấn không index trên đường nóng?
12. Phần nào tôi **chưa giải thích được**? (→ chưa merge)

## 4. Gate

### G1A — Khung sẵn sàng cho AI viết nghiệp vụ
Ghi vào `docs/gates/G1A-<ngày>.md`.

<!-- BEGIN GENERATED: G1A — sửa ở gates.yaml, không sửa tay -->
| ID | Điều kiện | Rule | Mức | Kiểm tra | Bằng chứng | Ghi chú |
|---|---|---|---|---|---|---|
| G1A-1 | Dựng từ máy sạch bằng một lệnh, trong ≤ ‹setup_time› | R-DEV-1, R-DEV-2 | L1 | Thủ công | ghi thời gian trong gate record |  |
| G1A-2 | CI: lint + test + quét secret + quét lỗ hổng dependency; branch protection chặn merge khi đỏ | S-TEST-3, S-SEC-1, S-SEC-9 | L1 | Tự động | link CI, ảnh cài đặt branch protection |  |
| G1A-3 | Kiểm tra ranh giới module trong CI | R-DEP-6 | L2 | Tự động | job CI |  |
| G1A-4 | Mỗi module có README contract + owner | — | L1 | Thủ công | `src/modules/*/README.md` |  |
| G1A-5 | `.env.example` đủ; không secret trong repo; pre-commit quét secret | R-DEV-6, S-SEC-1 | L0 | Tự động | pre-commit config |  |
| G1A-6 | Error model, logging, validation, auth middleware, UoW dùng chung có sẵn | S-ERR-1, S-CON-1 | L1 | Thủ công | `src/shared/` | UoW dùng chung: `02` §4 |
| G1A-7 | `AGENTS.md` phản ánh stack thực | R-AI-11 | L0 | Thủ công | `AGENTS.md` |  |
| G1A-8 | Migration chạy tiến được trên DB trống | R-DEP-8 | L1 | Tự động | job CI |  |
| G1A-9 | CODEOWNERS bảo vệ `shared/`, `*/api/`, migrations, `ops/`, `.github/`, lockfile | R-AI-2 | L1 | Tự động | `.github/CODEOWNERS` | Solo: agent commit/mở PR bằng tài khoản bot riêng, người approve; PR do chính người viết đi qua ruleset bypass có log + job CI `protected-paths-check` (PROFILE §5) |
| G1A-10 | CI kiểm tra kích thước file/PR (bỏ qua file sinh tự động, migration, fixture) | R-SUS-1 | L2 | Tự động | job CI |  |
| G1A-11 | CI: PR thêm/bỏ dependency **trực tiếp** (đổi manifest) phải dẫn ADR; bump phiên bản bởi bot/nhịp cập nhật được miễn | R-AI-8, R-SUS-5 | L1 | Tự động | job CI `manifest-change-requires-adr` |  |
| G1A-12 | Công cụ/agent AI chạy trong sandbox hoặc môi trường dev, không có credential prod; file secret (.env…) bị loại khỏi ngữ cảnh AI; lệnh phá hủy cần duyệt | R-AI-12, R-AI-14 | L1 | Thủ công | cấu hình công cụ AI + danh sách quyền |  |
| G1A-13 | CI cảnh báo khi test bị xóa hoặc thêm skip; PR đó cần nhãn duyệt | R-AI-3 | L1 | Tự động | job CI `test-deletion-guard` |  |
<!-- END GENERATED: G1A -->

### G1B — Mỗi PR trước khi merge
Bằng chứng = **chính PR**. PR template được **sinh** từ `gates.yaml` theo mức của project (`generate_gates.py project`): mục *Tự động* do CI/CODEOWNERS chặn, người chỉ tick mục *Thủ công*; mục có "Chỉ khi …" bỏ qua nếu PR không liên quan.

<!-- BEGIN GENERATED: G1B — sửa ở gates.yaml, không sửa tay -->
| ID | Điều kiện | Rule | Mức | Kiểm tra | Bằng chứng | Ghi chú |
|---|---|---|---|---|---|---|
| G1B-1 | CI xanh (lint, test, ranh giới, secret, dependency) | S-TEST-3, R-AI-4 | L1 | Tự động | PR (CI + checklist) |  |
| G1B-2 | Mỗi AC có test; ca lỗi/biên chính có test; test đạt R-AI-9 | NT-01, R-AI-9 | L1 | Thủ công | PR (CI + checklist) |  |
| G1B-3 | Không sửa/skip/xóa test để qua (hoặc có lý do + người duyệt) | R-AI-3 | L0 | Tự động + Thủ công | PR (CI + checklist) | Chỉ khi: PR sửa/xóa test; CI cảnh báo test bị xóa/skip (G1A-13) từ L1 |
| G1B-4 | Không thêm/bỏ dependency trực tiếp, hoặc có ADR + xác minh package | R-AI-8, R-SUS-5 | L1 | Tự động + Thủ công | PR (CI + checklist) | Chỉ khi: PR đổi dependency; CI kiểm manifest (G1A-11) |
| G1B-5 | Không đụng ngoài phạm vi; đường dẫn bảo vệ được CODEOWNER duyệt | R-AI-1, R-AI-2 | L1 | Tự động | PR (CI + checklist) | CODEOWNERS (G1A-9) |
| G1B-6 | Validate backend; authz backend; không secret | S-DATA-1, S-SEC-2, S-SEC-1 | L1 | Tự động + Thủ công | PR (CI + checklist) | secret scan tự động |
| G1B-7 | Thao tác nhiều bước thay đổi dữ liệu nằm trong transaction (xuyên module: UoW) | S-CON-1 | L1 | Thủ công | PR (CI + checklist) | Chỉ khi: PR ghi/sửa dữ liệu |
| G1B-8 | UI đủ trạng thái, khóa nút khi xử lý, đã xem trên thiết bị mục tiêu | S-UX-1, S-UX-2, S-UX-3, S-UX-4 | L1 | Thủ công | PR (CI + checklist) | Chỉ khi: PR có UI |
| G1B-9 | Gọi ngoài có timeout/retry/fallback | S-ERR-3 | L2 | Thủ công | PR (CI + checklist) | Chỉ khi: PR gọi dịch vụ ngoài |
| G1B-10 | Log đủ chẩn đoán, không lộ PII/secret | S-OBS-1 | L1 | Thủ công | PR (CI + checklist) |  |
| G1B-11 | Migration expand/contract, forward-only | R-EXP-4, S-OPS-5 | L1 | Thủ công | PR (CI + checklist) | Chỉ khi: PR đổi schema |
| G1B-12 | Một người **hiểu** code đã review | R-AI-7 | L1 | Tự động | PR (CI + checklist) | required review; Solo: PR của agent (tài khoản bot) do người approve; PR do người viết: self-review sau ≥ 12 giờ theo checklist + nhãn `reviewed-self` + review AI độc lập |
| G1B-13 | Tài liệu bị ảnh hưởng đã cập nhật | F-4 | L1 | Tự động + Thủ công | PR (CI + checklist) | CI cảnh báo khi src đổi mà docs không đổi |
| G1B-14 | Giả định + ca chưa xử lý từ AI đã xử lý hoặc ghi ASM/DEBT | R-AI-6 | L1 | Thủ công | PR (CI + checklist) |  |
| G1B-15 | PR trong giới hạn kích thước hoặc có giải thích | R-SUS-1 | L1 | Thủ công | PR (CI + checklist) | tự động từ L2 (G1A-10) |
| G1B-16 | Tính năng LLM: đầu vào prompt và đầu ra model được coi là không tin cậy (tách chỉ dẫn/dữ liệu, validate schema, không thực thi trực tiếp) | S-LLM-1, S-LLM-2 | L1 | Thủ công | PR (CI + checklist) | Chỉ khi: PR chạm code gọi LLM; Chỉ khi có tính năng LLM |
| G1B-17 | Tài nguyên khan hiếm có cơ chế đồng thời; không dual write; luồng tiền/kho có test đồng thời | S-CON-2, S-CON-3, S-CON-4, S-CON-6 | L2 | Thủ công | PR (CI + checklist) | Chỉ khi: PR chạm tài nguyên khan hiếm/tiền/kho |
| G1B-18 | Công cụ model được gọi theo allowlist, quyền tối thiểu; hành động có hậu quả cần người xác nhận | S-LLM-3 | L2 | Thủ công | PR (CI + checklist) | Chỉ khi: PR chạm công cụ của model; Chỉ khi có tính năng LLM |
| G1B-19 | Mô tả PR nêu lệnh test đã chạy ở local; "xong" chỉ tính khi CI xanh | R-AI-13, R-AI-4 | L1 | Thủ công | PR (CI + checklist) |  |
<!-- END GENERATED: G1B -->

### G1C — Cuối milestone / ứng viên phát hành
Ghi vào `docs/gates/G1C-<milestone>-<ngày>.md`.

<!-- BEGIN GENERATED: G1C — sửa ở gates.yaml, không sửa tay -->
| ID | Điều kiện | Rule | Mức | Kiểm tra | Bằng chứng | Ghi chú |
|---|---|---|---|---|---|---|
| G1C-1 | Toàn bộ test xanh trên môi trường giống production (DB thật trong container) | S-TEST-1, NT-02 | L1 | Tự động | link CI |  |
| G1C-2 | Test đồng thời cho tiền/kho/số dư/slot | S-CON-4 | L2 | Tự động | job/test report |  |
| G1C-3 | Load test đạt ‹load_factor›× tải kỳ vọng, p95 ≤ ‹p95_target›, lỗi 5xx < ‹error_rate_max›; điểm nghẽn đã xác định | S-TEST-6 | L2 | Tự động + Thủ công | báo cáo load test |  |
| G1C-4 | UX trên thiết bị/trình duyệt mục tiêu của profile (‹ux_targets›) | S-UX-4 | L1 | Thủ công | ảnh/ghi chú |  |
| G1C-5 | Ma trận phân quyền được test (cả ca bị từ chối) | S-SEC-3 | L2 | Tự động | test report |  |
| G1C-6 | Checklist bảo mật (các rule mục D của `03` áp dụng cho mức project) đã tick; quét secret/dependency sạch | S-SEC-12 | L1 | Tự động + Thủ công | gate record |  |
| G1C-7 | Threat model cập nhật + đánh giá độc lập | S-SEC-12 | L3 | Thủ công | `docs/threat-model.md`, báo cáo |  |
| G1C-8 | Ranh giới module sạch; vượt giới hạn đều có giải thích | R-DEP-6, R-SUS-1 | L2 | Tự động | job CI |  |
| G1C-9 | Không tài liệu sống nào STALE (`check_doc_freshness.py --strict`) | F-5 | L1 | Tự động | output `check_doc_freshness.py` |  |
| G1C-10 | Nợ & rủi ro còn lại có chủ và hạn | R-SUS-4 | L1 | Thủ công | `docs/RISKS_AND_DEBT.md` |  |
| G1C-11 | Thử onboarding (người mới hoặc máy sạch ở chế độ solo) | R-SUS-8 | L2 | Thủ công | gate record | Solo: dựng lại từ máy/container sạch chỉ theo README, ghi chỗ vấp |
| G1C-12 | UAT với người nghiệp vụ, dữ liệu thật hoặc giống thật | — | L1 | Thủ công | biên bản/chữ ký trong gate record |  |
| G1C-13 | Eval set của tính năng LLM đạt ngưỡng (nếu có) | S-LLM-4 | L2 | Tự động | báo cáo eval | Chỉ khi có tính năng LLM |
| G1C-14 | Chèn lỗi / mutation testing cho logic lõi (‹mutation_testing›) | R-AI-10 | L2 | Tự động + Thủ công | báo cáo |  |
| G1C-15 | Thử dưới mạng chậm/chập chờn và với độ trễ giả lập giữa app và DB (lộ N+1, race) | S-UX-5, R-DEV-10, NT-02 | L2 | Tự động + Thủ công | ghi chú/ảnh + kết quả chạy với độ trễ |  |
<!-- END GENERATED: G1C -->

## 5. Tín hiệu cảnh báo (R-BUILD-3)
- AI "sửa lỗi" liên tục sinh lỗi ở chỗ khác → contract/ranh giới chưa rõ.
- PR ngày càng lớn, không ai giải thích hết.
- Có ai sửa test để qua → coi là sự cố quy trình.
- `shared/` phình ra → nghiệp vụ rò rỉ.
- Số ASM chưa xác nhận tăng → quay lại hỏi người dùng.
- AI đề xuất package lạ/ít người dùng → kiểm tra R-AI-8 kỹ hơn.
