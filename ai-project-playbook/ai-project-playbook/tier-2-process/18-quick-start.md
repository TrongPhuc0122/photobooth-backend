# 18 — Bắt đầu nhanh cho L0 và L1 (Tầng 2)

> Đường đi nhẹ nhất mà vẫn giữ các rule "không được thỏa hiệp". Số mục gate dưới đây lấy từ `gates.yaml` v1.2 (`generate_gates.py project --dry-run`); nếu lệch, số của script là đúng.

## L0 — PoC / demo (không go-live)

**Một trang, khoảng 30 phút thiết lập.**

1. Điền PROFILE §1, §2 (`level: L0`), §8. Bỏ qua §3–§7.
2. Đặt code trong thư mục/nhánh gắn nhãn `THROWAWAY`, ghi **ngày xóa**. Không dùng dữ liệu thật của khách hàng.
3. Bật pre-commit quét secret; có `.env.example`; không commit `.env` (S-SEC-1, R-DEV-6).
4. Viết `AGENTS.md` ngắn: stack, lệnh chạy, quy tắc cứng 1, 3, 4, 8.
5. Rule áp dụng: R-AI-1, R-AI-3, R-AI-5, R-AI-6, R-AI-11, R-AI-14, S-SEC-1, S-SEC-11, R-PRE-1, R-PRE-2.

**Gate L0 (6 mục):** G0-1, G0-2, G0-12 · G1A-5, G1A-7 · G1B-3.
**Không có G2/G3.** Muốn đưa cho người dùng thật → đổi `level`, chạy lại Phase 0 từ đầu (R-PRE-2). Code PoC không được nâng thẳng lên production.

## L1 — Tool nội bộ / người dùng ít, không dữ liệu người ngoài

**Khoảng 66 mục gate (solo, không LLM)**, nhưng phần lớn gánh nặng là **thiết lập một lần** và **CI tự kiểm**:

| Khi nào | Việc | Mục gate |
|---|---|---|
| Một lần, đầu project | Phase 0 rút gọn: chỉ câu hỏi gắn `L0`/`L1` ở `11` §3; spec cho tính năng đầu; ADR stack + kế hoạch kiểm chứng | G0 (9 mục) |
| Một lần, dựng khung | Cài theo `16`: CI theo `templates/ci/ci-checks.md` (cột L1), CODEOWNERS, tài khoản bot nếu solo, sinh PR template | G1A (11 mục, 6 tự động) |
| Mỗi PR | Tick checklist sinh tự động; mục "Chỉ khi …" không liên quan thì bỏ | G1B (15 mục, 3 chỉ tự động; thường 6–9 mục liên quan mỗi PR) |
| Cuối milestone | Test trên DB thật, UX trên thiết bị mục tiêu, checklist bảo mật L1, UAT | G1C (6 mục) |
| Trước go-live | Backup đã restore thử, kế hoạch rollback viết ra, RUNBOOK, smoke test | G2 (14 mục) |
| Sau go-live | 48h, 30 ngày, hằng quý | G3H/G3M/G3Q (11 mục) |

**Mặc định L1 đáng chú ý:** không bắt buộc staging, load test, SLO, ngân sách nợ, mutation testing (PROFILE §3 cột L1 = "–"). Vẫn chạy một kịch bản "mọi người dùng cùng lúc" (T-15).

## Lệnh

```bash
# Sau khi điền PROFILE:
python3 tools/generate_gates.py project --gates docs/playbook/tier-2-process/gates.yaml --profile docs/PROFILE.md --out . --dry-run   # xem số mục
python3 tools/generate_gates.py project --gates docs/playbook/tier-2-process/gates.yaml --profile docs/PROFILE.md --out .             # sinh file
```
