# 16 — Cài đặt & tùy biến cho một project (Tầng 2)

> AI có thể làm các bước này, nhưng **người duyệt** ở bước 4 và 7. L0: chỉ cần `18-quick-start.md`.

## 1. Vị trí cài đặt (mỗi file một nơi, không có bản trùng)

| Nguồn trong playbook | Đặt vào repo tại | Tầng trong project | Ghi chú |
|---|---|---|---|
| `README.md`, `CHANGELOG.md`, `tier-1-stable/`, `tier-2-process/` (gồm `gates.yaml`) | `docs/playbook/` | Bản sao **chỉ đọc** | Không sửa theo project; thay toàn bộ khi nâng phiên bản |
| `tier-2-process/10-project-profile.md` | `docs/PROFILE.md` | 3 | Copy rồi điền |
| `tier-3-living/AGENTS.md` | `AGENTS.md` (gốc repo) | 3 | |
| `tier-3-living/{STATE, MODULE_MAP, DECISIONS, ENV_INVENTORY, RUNBOOK, RISKS_AND_DEBT, TAILORING_LESSONS}.md` | `docs/` | 3 | |
| `templates/SPEC_TEMPLATE.md` | `docs/specs/_TEMPLATE.md` | 3 | |
| `templates/DATA_MODEL_TEMPLATE.md`, `AUTHZ_MATRIX_TEMPLATE.md` | `docs/data-model.md`, `docs/authz-matrix.md` | 3 | L2+ |
| `templates/CODEOWNERS.example` | `.github/CODEOWNERS` | 3 | Thay tên người/nhóm/bot |
| `templates/ci/generate_gates.py` | `tools/generate_gates.py` | 3 (công cụ) | Cần PyYAML |
| `templates/ci/check_doc_freshness.py` (+ test) | `tools/` | 3 (công cụ) | |
| `templates/ci/ci-checks.md` | (tham khảo khi viết CI) | — | |
| *(sinh tự động)* | `docs/GATES_EFFECTIVE.md`, `.github/pull_request_template.md`, `docs/gates/_TEMPLATE-<GATE>.md` | 3 | **Không sửa tay**; sinh lại khi PROFILE đổi |
| `knowledge/tailoring-lessons.md` | **không cài** | — | Đọc ở playbook gốc khi lập profile |

**Tầng của `templates/`:** bản nguồn trong playbook thuộc Tầng 2 (đổi theo phiên bản playbook); bản đã cài vào project thuộc Tầng 3 (có owner, đổi theo project).
Sau khi cài: không giữ `tier-3-living/`, `templates/`, `knowledge/` trong `docs/playbook/`.

## 2. Bảy bước tùy biến

1. **Phân loại.** 6 câu Q-L1..Q-L6 (`10` §2) → điền bảng "Kết quả phân loại": `level`, `team_mode`, `llm_features`. L0 → dừng, theo `18`.
2. **Hỏi theo mức.** Chỉ các câu ở `11` §3 có mức ≤ `level`; 5–7 câu mỗi lượt; không đoán. Chưa trả lời → câu hỏi mở (STATE) hoặc ASM.
3. **Điền PROFILE §3–§5.** Với mỗi mục ⚙`T-nn`: đọc `17-tailoring-guide.md`, tham khảo `knowledge/tailoring-lessons.md` (lọc theo loại project). Để trống = mặc định của mức. Không hạ dưới "Sàn".
4. **Người duyệt PROFILE** (PROFILE §8).
5. **Sinh gate:** `python3 tools/generate_gates.py project --gates docs/playbook/tier-2-process/gates.yaml --profile docs/PROFILE.md --out .` → `docs/GATES_EFFECTIVE.md`, PR template, khung gate record. Script báo ngưỡng nào chưa điền.
6. **Cài tự động hóa:** CODEOWNERS, branch protection (solo: tài khoản bot + bypass có log, PROFILE §5), job CI theo `templates/ci/ci-checks.md` — gồm job `gates-up-to-date` để PR đổi PROFILE mà quên sinh lại sẽ bị đỏ.
7. **Chạy G0**, lưu `docs/gates/G0-<ngày>.md` (copy từ `_TEMPLATE-G0.md`).

## 3. Khi nào chạy lại

| Sự kiện | Làm lại từ bước |
|---|---|
| Mức, chế độ, LLM thay đổi (G3Q-5) | 1 |
| Đổi tham số/ngưỡng (G3M-7) | 3 → 5 |
| Nâng phiên bản playbook | §4 |
| PoC được chọn lên production | 1 (R-PRE-2) |

## 4. Phiên bản playbook

- Phiên bản ghi ở đầu `README.md` và `gates.yaml`; project ghi phiên bản đang dùng ở PROFILE.
- Nâng phiên bản: đọc `CHANGELOG.md` từ bản đang dùng → thay `docs/playbook/` → cập nhật PROFILE nếu có key mới → chạy lại bước 5 → ghi ADR "Nâng playbook lên vX.Y".
- Đóng góp ngược: bài học ở `docs/TAILORING_LESSONS.md` → PR về `knowledge/tailoring-lessons.md` của playbook gốc. Đề xuất đổi rule/gate → PR sửa `gates.yaml` hoặc file Tầng 1/2, chạy `generate_gates.py check` + `render-playbook`, ghi CHANGELOG.
