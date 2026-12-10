# AI Project Playbook — Rule, gate & câu hỏi cho dự án có AI/Vibe coding

> **Phiên bản: 1.2** (2026-12-06) · Thay đổi: `CHANGELOG.md`
> Mục tiêu: thu hẹp khoảng cách giữa **demo chạy được** và **hệ thống chạy thật**.
> Khung **chung** — trước khi áp vào một project phải **hỏi lại và tùy chỉnh** theo `tier-2-process/16-install-and-customize.md`. PoC/tool nhỏ: bắt đầu ở `tier-2-process/18-quick-start.md`.

## 1. Tầng theo tốc độ thay đổi

```
Tầng 1 · ỔN ĐỊNH        ≤ 1 lần/năm, cả team review            Nguyên tắc, chuẩn kỹ thuật, rule AI, chính sách tài liệu
   ▲ ràng buộc
Tầng 2 · TRUNG BÌNH     đổi theo phiên bản playbook             Quy trình 4 phase, gates.yaml, profile, tùy chỉnh, template nguồn
   ▲ ràng buộc
Tầng 3 · SỐNG (DỄ ROT)  đổi theo PR / tuần, có owner + hạn      Tài liệu của project; kho bài học của playbook
```
Ưu tiên khi mâu thuẫn: Tầng 1 > Tầng 2 > Tầng 3. Riêng sự thật về hành vi hệ thống: **code/test thắng tài liệu**.

| Tầng | File | Nội dung |
|---|---|---|
| **1 · Ổn định** | `tier-1-stable/01-principles.md` | Quy ước ID, 12 nguyên tắc (NT-01..12) từ hạn chế của AI, mức L0–L3, quy tắc mức của gate, ngoại lệ |
| | `tier-1-stable/02-module-architecture-rules.md` | Modular monolith, phụ thuộc, nhất quán & đọc xuyên module, development-friendly / expandable / sustainable |
| | `tier-1-stable/03-engineering-standards.md` | Dữ liệu, concurrency, lỗi, bảo mật, UX, test, quan sát, vận hành, tính năng LLM |
| | `tier-1-stable/04-ai-collaboration-rules.md` | Rule làm việc với AI: phạm vi, trung thực, dependency, chất lượng test, ngữ cảnh, quyền agent |
| | `tier-1-stable/05-doc-freshness-policy.md` | Chống rot, bản đồ "một thông tin – một nơi" |
| **2 · Trung bình** | `tier-2-process/gates.yaml` | **Nguồn duy nhất của mọi gate** (109 mục); bảng gate trong 11–14 sinh từ đây |
| | `tier-2-process/10-project-profile.md` | Template PROFILE: phân loại, tham số có Key máy đọc, chế độ solo |
| | `tier-2-process/11`–`14` | 4 phase: rule · câu hỏi gắn mức · gate (sinh tự động) |
| | `tier-2-process/15-ux-states-checklist.md` | Checklist trạng thái UX |
| | `tier-2-process/16-install-and-customize.md` | Vị trí cài đặt, 7 bước tùy biến, phiên bản |
| | `tier-2-process/17-tailoring-guide.md` | **Cách tùy chỉnh** 25 mục ⚙`T-nn` (7 trường mỗi mục), mục không được tùy chỉnh, cấu hình theo loại project |
| | `tier-2-process/18-quick-start.md` | Đường đi nhẹ cho L0 và L1 |
| | `templates/` (bản nguồn) | Spec, data model, ma trận phân quyền, CODEOWNERS, danh sách job CI, `generate_gates.py`, `check_doc_freshness.py` + test |
| **3 · Sống** | `tier-3-living/*.md` | Template tài liệu sống của project: AGENTS, STATE, MODULE_MAP, DECISIONS, ENV_INVENTORY, RUNBOOK, RISKS_AND_DEBT, TAILORING_LESSONS |
| | `knowledge/tailoring-lessons.md` | **Kho bài học tùy chỉnh** của playbook, nhận PR từ các project |

## 2. Vòng đời & gate

```
Phase 0 ─[G0]→ Phase 1: khung ─[G1A]→ từng PR ─[G1B]→ milestone ─[G1C]→ Phase 2 ─[G2]→ go-live
   → Phase 3 ─[G3H 48h]─[G3M 30 ngày]─[G3Q hằng quý]
        └─ sự cố / số liệu thật → docs/TAILORING_LESSONS.md → knowledge/ → CHANGELOG → rule, gate, mặc định
```

| Gate | Câu hỏi cốt lõi | Bằng chứng lưu ở |
|---|---|---|
| G0 | Đủ spec/profile để AI không phải đoán? | `docs/gates/G0-<ngày>.md` |
| G1A | Khung, CI, CODEOWNERS đã chặn được sai lầm? | `docs/gates/G1A-<ngày>.md` |
| G1B | PR có bằng chứng và có người hiểu? | chính PR (CI + PR template sinh tự động) |
| G1C | Milestone chịu được đời thực? | `docs/gates/G1C-<milestone>-<ngày>.md` |
| G2 | Vận hành, giám sát, hồi phục, rollback được? | `docs/gates/G2-<ngày>.md` |
| G3H/M/Q | Hệ thống sống tốt và có học hỏi? | `docs/gates/G3*-<...>.md` |

Số mục gate áp dụng (sinh bằng `generate_gates.py project --dry-run`):

| Profile | Số mục | Ghi chú |
|---|---|---|
| L0 | 6 | không có G2/G3 |
| L1, solo, không LLM | 66 | G1B: 15 mục, mỗi PR thường 6–9 mục liên quan |
| L2, team, có LLM | 106 | |
| L3, có LLM | 109 | |

## 3. Ký hiệu
- `[L0]..[L3]`: áp dụng từ mức đó trở lên. Mức của gate ≥ mức cao nhất của rule nó dẫn chiếu (kiểm tự động).
- ⚙`T-nn`: mục **tùy chỉnh theo project** — `17-tailoring-guide.md`. Không có ⚙ → áp nguyên văn; muốn khác phải có `EXC-n`.
- Gate dẫn chiếu ID rule, không chép nội dung rule.

## 4. Bắt đầu
1. Cài theo bảng vị trí ở `16` §1.
2. Yêu cầu AI: *"Đọc docs/playbook/README.md và Tầng 1. Chạy 7 bước ở 16-install-and-customize.md: hỏi tôi 6 câu phân loại trước, rồi chỉ hỏi các câu đúng mức, điền docs/PROFILE.md theo 17-tailoring-guide.md, rồi chạy tools/generate_gates.py project."*
3. Duyệt PROFILE, cài CI/CODEOWNERS (solo: tài khoản bot), chạy G0. Chỉ code khi G0 pass.
4. Mỗi gate: copy `docs/gates/_TEMPLATE-<GATE>.md`, điền bằng chứng. Hằng tuần chạy `tools/check_doc_freshness.py`; release chạy thêm `--strict`.
5. Sau G3M và mỗi quý: ghi bài học vào `docs/TAILORING_LESSONS.md`, gửi mục đáng chia sẻ về `knowledge/tailoring-lessons.md`.

## 5. Bảo trì playbook
Sửa gate trong `gates.yaml` → `python3 templates/ci/generate_gates.py check --gates tier-2-process/gates.yaml --playbook .` → `render-playbook` → ghi CHANGELOG. Test script: `python3 -m unittest templates/ci/test_check_doc_freshness.py`.
