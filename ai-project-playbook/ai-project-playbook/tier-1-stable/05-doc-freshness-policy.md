# 05 — Chính sách chống rot tài liệu (Tầng 1 · Ổn định)

> Chính sách thì ổn định; **các file nó quản lý** (Tầng 3) mới là thứ dễ rot.

- **F-1** ⚙`T-25` Mỗi tài liệu sống có header: `Owner · Last verified (YYYY-MM-DD) · Review cadence · Source of truth`.
- **F-2** Ưu tiên **sinh tự động từ code** (OpenAPI, sơ đồ phụ thuộc, danh sách env) thay vì viết tay.
- **F-3** Tài liệu viết tay phải ngắn; chi tiết sống cạnh code (README module).
- **F-4** PR thay đổi hành vi phải cập nhật tài liệu liên quan (G1B-13). CI cảnh báo khi `src/` đổi mà `docs/` hoặc README module không đổi.
- **F-5** Quá hạn rà soát → tự động đánh dấu `STALE` (script `tools/check_doc_freshness.py`).
  - **Không bao giờ xóa vì STALE**: `RUNBOOK.md`, `DECISIONS.md`, `ENV_INVENTORY.md`, `PROFILE.md`, `RISKS_AND_DEBT.md`, `AGENTS.md`, `TAILORING_LESSONS.md` — STALE thì leo thang lên tech owner.
  - Trong số đó, **RUNBOOK, DECISIONS, ENV_INVENTORY** STALE là lỗi **chặn** ở mọi lần chạy script; các file khác chặn release qua `--strict` (G1C-9, G2-24, G3M-5).
  - Tài liệu còn lại (spec cũ, ghi chú) STALE quá 2 chu kỳ → xóa hoặc giao owner mới.
- **F-6** Khi tài liệu mâu thuẫn với code/test → code là sự thật về hành vi hiện tại; báo để sửa tài liệu (hoặc sửa code nếu tài liệu đúng về ý định).
- **F-7** Một loại thông tin chỉ ở **một nơi** (bảng dưới). Nơi khác chỉ đặt link/ID.

## Bản đồ nguồn sự thật

| Thông tin | Nơi duy nhất | Cadence | Trigger bắt buộc | Tự sinh? |
|---|---|---|---|---|
| Chỉ dẫn cho AI | `AGENTS.md` | mỗi milestone | đổi stack/cấu trúc/rule; AI lặp lỗi | một phần |
| Trạng thái, việc đang làm, **câu hỏi mở** | `docs/STATE.md` | hằng tuần | cuối phiên, đổi ưu tiên | không |
| Module, owner, phụ thuộc | `docs/MODULE_MAP.md` | hằng tháng | thêm/đổi module | **có** |
| Quyết định (ADR), **ngoại lệ (EXC)** | `docs/DECISIONS.md` | hằng quý (rà EXC) | quyết định mới, ngoại lệ | không |
| Biến môi trường, dịch vụ ngoài | `docs/ENV_INVENTORY.md` | hằng quý | thêm/xóa biến, đổi nhà cung cấp | **có** |
| Vận hành, sự cố | `docs/RUNBOOK.md` | hằng quý | sự cố mới, đổi hạ tầng | không |
| Rủi ro, nợ, **giả định (ASM)** | `docs/RISKS_AND_DEBT.md` | hằng tháng | phát hiện mới | không |
| Profile, tham số, ngưỡng | `docs/PROFILE.md` | mỗi milestone | đổi scope/rủi ro | không |
| Bài học tùy chỉnh của project | `docs/TAILORING_LESSONS.md` | khi có bài học; rà ở G3M/G3Q | G3M-7, postmortem | không |
| Gate áp dụng cho project | `docs/GATES_EFFECTIVE.md` | khi đổi profile | đổi mức/tham số | **sinh** bằng `generate_gates.py` |
| Định nghĩa gate | `docs/playbook/tier-2-process/gates.yaml` (chỉ đọc) | theo phiên bản playbook | — | — |
| **Bằng chứng gate** | `docs/gates/<gate>-<YYYY-MM-DD>.md` | mỗi lần chạy gate | — | một phần |
| Spec | `docs/specs/<feature>.md` | theo tính năng | đổi yêu cầu | không |
| Data model | `docs/data-model.md` | theo milestone | đổi schema | có thể |
| Ma trận phân quyền | `docs/authz-matrix.md` | theo milestone | đổi vai trò/quyền | không |

## Kiểm tra định kỳ (hằng tháng và trước mỗi release)
1. Chạy `tools/check_doc_freshness.py` → danh sách file quá hạn.
2. Với mỗi file: chọn ngẫu nhiên 3 mệnh đề, kiểm tra còn đúng với code/hạ tầng.
3. Owner còn trong team không?
4. Ghi kết quả vào `docs/gates/freshness-<YYYY-MM-DD>.md` (không ghi vào STATE).

**Nguồn của cadence:** header từng file là giá trị đang áp dụng; bảng trên là mặc định khi cài. Số ngày của "mỗi milestone" lấy từ khóa `doc_milestone_days` trong PROFILE §3.
