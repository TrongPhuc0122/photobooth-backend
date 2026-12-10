# CHANGELOG

Định dạng: mỗi thay đổi ghi **ảnh hưởng project** (có/không) để project đang dùng biết phải cập nhật gì khi nâng phiên bản (`16` §4).

## 1.2 — 2026-12-06

Sửa theo review độc lập lần 2 (Opus). Ảnh hưởng project: **có** — thêm cột Key vào PROFILE, sinh lại gate bằng script, chuyển bài học sang `docs/TAILORING_LESSONS.md`.

**Gate có một nguồn duy nhất**
- Mới `tier-2-process/gates.yaml` (109 mục) + `templates/ci/generate_gates.py`:
  - `check`: ID trùng, rule không tồn tại, **mức gate thấp hơn mức rule**, placeholder không có trong PROFILE;
  - `render-playbook`: sinh bảng gate trong 11–14;
  - `project`: đọc PROFILE → sinh `docs/GATES_EFFECTIVE.md`, PR template, khung gate record; thay ngưỡng thật; áp chế độ solo và cờ LLM.
- Bỏ các template viết tay dễ lệch: `templates/pull_request_template.md`, `templates/GATE_RECORD_TEMPLATE.md`, `tier-3-living/GATES_EFFECTIVE.md`.
- Mọi gate (kể cả G3) có cột Rule, Bằng chứng; mục G1B có trường "Chỉ khi …" để bỏ qua mục không liên quan tới PR.

**Nhãn mức & gate mới**
- Quy tắc ở `01` §4: mức gate ≥ mức cao nhất của rule dẫn chiếu; L0 không go-live.
- Tách gate lệch mức: G1B-7 (L1, transaction) / G1B-17 (L2, đồng thời); G1C-4 (L1) / G1C-15 (L2, mạng chậm + độ trễ giả lập); G2-30 (L1) / G2-31 (L2, dữ liệu gửi LLM); lockfile check tách thành G1A-11 (L1). G2-2 → L1; G3Q chạy từ L1.
- Gate mới: G1A-12 (agent sandbox, không credential prod, secret ngoài ngữ cảnh AI), G1A-13 (CI phát hiện test bị xóa/skip), G1B-16/18 (S-LLM-1..3), G1B-19 (R-AI-13 hồi quy trước khi báo xong), G2-32 (kế hoạch rollback viết ra, L1).
- Rule: S-SEC-12 → L1 ("các rule mục D áp dụng cho mức"); R-SUS-4 tách thành R-SUS-4 (L1, ghi nợ) + R-SUS-9 (L2, ngân sách); S-UX-4 theo thiết bị mục tiêu của profile.

**Đội nhỏ & phân loại**
- Chế độ solo = 1 người; cấu hình bắt buộc: agent dùng tài khoản bot, PR của người đi qua bypass có log + job `protected-paths-check` (PROFILE §5, T-09, T-23, CODEOWNERS).
- Q-L3 chỉ tính người dùng / dữ liệu cá nhân **ngoài tổ chức**; dữ liệu nhân viên dùng để đăng nhập không đẩy lên L2.
- Mới `18-quick-start.md`: L0 một trang (6 mục gate), L1 theo nhịp một lần / mỗi PR / milestone.

**Tùy chỉnh**
- `17-tailoring-guide.md` viết lại: đủ 7 trường cho cả 25 mục; R-DEP-1 có ⚙T-02/T-03 với phần sàn; S-OPS-4 tách "tần suất" (tùy chỉnh) và "restore thử" (không tùy chỉnh); thống nhất T-15 cho L1.
- PROFILE: cột Key máy đọc, bảng kết quả phân loại (`level`, `team_mode`, `llm_features`), dòng cho T-12/T-13/T-19, `doc_milestone_days`.
- Bài học: project ghi `docs/TAILORING_LESSONS.md` (Tầng 3) rồi gửi PR về `knowledge/tailoring-lessons.md` (thay cho `18-tailoring-lessons.md` cũ); sửa ví dụ LES-000.
- Chỉ **thêm/bỏ dependency trực tiếp** mới cần ADR; bump phiên bản bởi bot được miễn (R-AI-8, R-SUS-5, job `manifest-change-requires-adr`).

**Script freshness**
- Chuẩn hóa NFC; nhận "hằng/hàng/mỗi", "<n> tuần/tháng/ngày"; file critical không đọc được cadence → chặn; ngày sai/tương lai không còn traceback; `--strict` cho release; kiểm thêm specs, data model, ma trận phân quyền, README module (tùy chọn); không gợi ý xóa PROFILE/RISKS/AGENTS/TAILORING_LESSONS; milestone lấy từ PROFILE. Thêm 12 test.

**Khác**
- Đổi tiền tố nguyên tắc `PR-` → `NT-` (tránh nhầm với pull request); mã câu hỏi `Q-A1..`, `Q-D1..`, `Q-R1..`.
- `02`: hướng dẫn đọc/báo cáo xuyên module (read model, DB view chỉ đọc); R-EXP-4 sửa "rollback an toàn cho tới khi chạy bước contract".
- CODEOWNERS bổ sung manifest/lockfile các hệ sinh thái, `PROFILE`, `GATES_EFFECTIVE`, `tools/`, `docs/playbook/`. Job CI mới: `test-deletion-guard`, `gates-up-to-date`, `protected-paths-check`.
- `templates/` xếp tầng rõ: bản nguồn Tầng 2, bản cài vào project Tầng 3.

## 1.1 — 2026-12-06

Sửa theo review độc lập (Opus). Ảnh hưởng project: **có**, mọi project dùng 1.0 nên cài lại theo `16`.

**Định danh & một nguồn sự thật**
- Mức project đổi `P0..P3` → `L0..L3`; nguyên tắc đổi `P1..P12` → `PR-01..PR-12` (hết trùng ID).
- ID gate thống nhất: `G0-n, G1A-n, G1B-n, G1C-n, G2-n, G3H-n, G3M-n, G3Q-n`; rule theo phase: `R-PRE/BUILD/DEPLOY/RUN-n`.
- Ngoại lệ chỉ ở `DECISIONS.md` (EXC); giả định chỉ ở `RISKS_AND_DEBT.md` (ASM); câu hỏi mở chỉ ở `STATE.md`.
- Gate dẫn chiếu ID rule thay vì chép lại; `AGENTS.md` dẫn ID R-AI.

**Tùy biến**
- Thứ tự mới: 6 câu phân loại → chỉ hỏi câu đúng mức (mọi câu Phase 0 gắn mức) → PROFILE → sinh `GATES_EFFECTIVE.md`.
- Mới: `16-install-and-customize.md` (bảng vị trí cài đặt, 7 bước, phiên bản), `17-tailoring-guide.md` (25 mục ⚙T-nn: mặc định, câu hỏi, chỉnh theo loại project, xem lại khi, sàn; danh sách không được tùy chỉnh; cấu hình theo loại project), `18-tailoring-lessons.md` (bài học giữa các project).
- Ngưỡng số (kích thước, thời gian onboarding, p95, tỉ lệ lỗi, SLO, alert, RPO/RTO, N load test) chuyển từ Tầng 1 vào PROFILE §3.
- Chế độ `solo` với các thay thế chính thức.
- Sửa câu phân loại: dữ liệu cá nhân thông thường → L2; chỉ dữ liệu nhạy cảm / ngành có quy định → L3.

**Bằng chứng & tự động hóa**
- Mọi gate có cột Mức, Kiểm tra (Tự động/Thủ công), Bằng chứng; gate record lưu ở `docs/gates/`.
- Mới: PR template (chỉ mục thủ công), CODEOWNERS mẫu, danh sách job CI, script `check_doc_freshness.py`, template spec/data model/ma trận phân quyền.

**Rule mới / sửa**
- Mới `04-ai-collaboration-rules.md`: xác minh package (chống slopsquatting), chỉ tin CI, chất lượng test AI (fail trước, mock ở biên, mutation/chèn lỗi), vệ sinh ngữ cảnh, sandbox & không credential prod, prompt injection vào agent, chạy hồi quy trước khi báo xong.
- Mới `03` mục I `S-LLM-1..7` cho tính năng LLM trong sản phẩm.
- Kiến trúc: port/adapter rõ (R-DEP-1), FK chỉ trong module (R-DEP-7), một trình chạy migration (R-DEP-8), nhất quán xuyên module bằng UoW / outbox (`02` §4), cấm dual write (S-CON-6).
- Thống nhất mức: S-CON-4 = L2; quét secret pre-commit L0 / CI L1; rollback plan L1, diễn tập L2; G3 có cột mức.
- `05-doc-freshness-policy.md` chuyển lên Tầng 1; RUNBOOK/DECISIONS/ENV_INVENTORY không bao giờ bị xóa vì STALE mà leo thang + chặn release.
- DECISIONS: nội dung bất biến sau Accepted, chỉ sửa trạng thái/chỉ mục.
- Sửa nhỏ: R-EXP-4 forward-only + migration bù trừ; R-EXP-7 index cho truy vấn nóng + chống N+1; R-EXP-5 hạn gỡ feature flag; S-DATA-4 timezone ID cho lịch tương lai; S-SEC-11 xoay vòng khi lộ secret; R-DEV-10 giả lập độ trễ; định nghĩa "checklist bảo mật" (S-SEC-12); nhịp Phase 3 sắp lại, Ngày 7 ghi rõ không có gate.

## 1.0 — 2026-12-06
Phiên bản đầu.
