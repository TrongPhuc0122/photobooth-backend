# 11 — Phase 0: Trước khi bắt đầu project (Tầng 2 · Quy trình chung)

> **Mục tiêu:** đủ đặc tả để AI/người không phải đoán. **Đầu ra:** PROFILE, GATES_EFFECTIVE, specs, data model, ma trận phân quyền → qua **G0**.
> Quy trình chung cho mọi project — **không sửa theo project**. Khác biệt đi qua `docs/PROFILE.md` hoặc EXC.

## 1. Rule

- **R-PRE-1** `[L0]` Không viết code ứng dụng khi G0 chưa pass. Spike/PoC được phép nếu gắn nhãn `THROWAWAY`, nằm ngoài `src/`, có ngày xóa.
- **R-PRE-2** `[L0]` Xác định rõ PoC hay production (Q-L1). PoC muốn lên production → chạy lại Phase 0.
- **R-PRE-3** `[L1]` Mô tả entity, luồng, state machine, ràng buộc dữ liệu bằng văn bản có cấu trúc (`templates/SPEC_TEMPLATE.md`).
- **R-PRE-4** `[L1]` Mọi tính năng có acceptance criteria kiểm chứng được và danh sách ca lỗi (NT-01).
- **R-PRE-5** `[L2]` Chốt module, data model, API contract sơ bộ trước khi chia việc cho AI.
- **R-PRE-6** `[L2]` Có danh sách rủi ro ban đầu (RSK-n).
- **R-PRE-7** `[L0]` Câu hỏi chưa trả lời → `docs/STATE.md` (câu hỏi mở, có người/hạn). Giả định phải đặt → ASM-n trong `docs/RISKS_AND_DEBT.md`.

## 2. Thứ tự hỏi

1. **Bước 1 — phân loại (6 câu Q-L1..Q-L6, `10` §2)** → chốt mức `L_`, chế độ `team/solo`, có tính năng LLM hay không. **L0 dừng ở đây**: dùng `18-quick-start.md`.
2. **Bước 2 — chỉ hỏi các câu dưới có mức ≤ mức đã chốt.** Mỗi lượt hỏi 5–7 câu, theo nhóm.
3. Không đoán. Câu không có đáp án → câu hỏi mở (STATE) hoặc giả định (ASM).

## 3. Bộ câu hỏi (gắn mức)

### A. Mục tiêu & phạm vi
| # | Câu hỏi | Mức |
|---|---|---|
| Q-A1 | Bài toán thật là gì, ai đang chịu đau? Đo thành công bằng gì? | L0 |
| Q-A2 | Cái gì nằm **ngoài** phạm vi phiên bản đầu? | L0 |
| Q-A3 | Hạn chót cứng? Ngân sách xây dựng và vận hành hằng tháng? | L1 |

### B. Người dùng & vai trò
| # | Câu hỏi | Mức |
|---|---|---|
| Q-B1 | Có những vai trò nào? Mỗi vai trò thấy gì, sửa gì, duyệt gì? | L1 |
| Q-B2 | Số người dùng và **đồng thời** (ngày 1 / 6 tháng / 2 năm)? Giờ cao điểm? | L1 |
| Q-B3 | Thiết bị, trình duyệt, chất lượng mạng thực tế của người dùng? | L1 |
| Q-B4 | Ngôn ngữ, múi giờ, định dạng tiền/ngày? | L1 |

### C. Đối tượng, luồng & nghiệp vụ
| # | Câu hỏi | Mức |
|---|---|---|
| Q-C1 | Các entity chính và quan hệ? | L0 |
| Q-C2 | Entity nào có vòng đời? Chuyển trạng thái nào hợp lệ, ai được làm, có quay lui không? | L1 |
| Q-C3 | Có tài nguyên khan hiếm/dùng chung? Hai người cùng lấy thì sao? | L1 |
| Q-C4 | Quy tắc nghiệp vụ "không bao giờ được sai"? Ví dụ ca biên? | L1 |
| Q-C5 | Dữ liệu vào từ đâu (nhập tay, import file, hệ thống khác)? Mức "bẩn" mong đợi? | L1 |
| Q-C6 | Thao tác nào không thể hoàn tác, cần xác nhận/phê duyệt? | L1 |

### D. Dữ liệu, bảo mật, tuân thủ
| # | Câu hỏi | Mức |
|---|---|---|
| Q-D1 | Dữ liệu nào là cá nhân/nhạy cảm? Lưu bao lâu? Ai xem? Có yêu cầu xóa/xuất? | L1 |
| Q-D2 | Quy định pháp lý/ngành/hợp đồng nào áp dụng? | L2 |
| Q-D3 | Xác thực thế nào (mật khẩu, SSO, OTP)? Chính sách phiên? | L1 |
| Q-D4 | Hành động nào cần audit log? | L2 |
| Q-D5 | Có dữ liệu cũ cần migrate? Chất lượng? | L1 |

### E. Tích hợp & phụ thuộc
| # | Câu hỏi | Mức |
|---|---|---|
| Q-E1 | Tích hợp ngoài nào (thanh toán, email/SMS, ERP, LLM…)? Giới hạn, phí, sandbox? | L1 |
| Q-E2 | Mỗi tích hợp **chết hoặc chậm** thì hệ thống làm gì? | L2 |
| Q-E3 | Sản phẩm có tính năng LLM? Dữ liệu nào được gửi cho nhà cung cấp? Hành động nào model được kích hoạt? | L1 |

### F. Hạ tầng & vận hành
| # | Câu hỏi | Mức |
|---|---|---|
| Q-F1 | Chạy ở đâu? Ai quản trị? Có sẵn domain, SSL, CI? | L1 |
| Q-F2 | Downtime chấp nhận được? RPO/RTO? | L1 |
| Q-F3 | Ai xử lý khi có sự cố? Kênh liên lạc? Giờ hỗ trợ? | L2 |

### G. Đội ngũ & AI
| # | Câu hỏi | Mức |
|---|---|---|
| Q-G1 | Ai owner từng module? Ai review? Ai **hiểu** phần lõi? (team hay solo) | L1 |
| Q-G2 | Công cụ AI nào, chế độ gì? Dữ liệu nào **không** được đưa cho AI? Agent có được chạy lệnh không? | L0 |
| Q-G3 | Ràng buộc stack, kỹ năng team? | L1 |

### H. Pre-mortem
| # | Câu hỏi | Mức |
|---|---|---|
| Q-H1 | Giả sử 6 tháng sau dự án thất bại: 3 nguyên nhân khả dĩ nhất? | L1 |
| Q-H2 | Điều tồi tệ nhất nếu hệ thống sai/chết/lộ dữ liệu? | L2 |

## 4. Đầu ra & vị trí

| Đầu ra | Vị trí | Template | Mức |
|---|---|---|---|
| Profile đã duyệt | `docs/PROFILE.md` | `10-project-profile.md` | L0 |
| Gate áp dụng (sinh tự động) | `docs/GATES_EFFECTIVE.md` | `tools/generate_gates.py project` | L1 |
| Spec mỗi tính năng milestone 1 | `docs/specs/<feature>.md` | `templates/SPEC_TEMPLATE.md` | L1 |
| Data model + ràng buộc | `docs/data-model.md` | `templates/DATA_MODEL_TEMPLATE.md` | L2 |
| Ma trận phân quyền | `docs/authz-matrix.md` | `templates/AUTHZ_MATRIX_TEMPLATE.md` | L2 |
| ADR kiến trúc & stack | `docs/DECISIONS.md` | — | L1 |
| Rủi ro, giả định ban đầu | `docs/RISKS_AND_DEBT.md` | — | L1 |
| Chỉ dẫn AI | `AGENTS.md` | — | L0 |
| Kế hoạch kiểm chứng (loại test, công cụ, ai duyệt test lõi) | ADR trong `docs/DECISIONS.md` | — | L1 |
| Kế hoạch hạ tầng sơ bộ | ADR trong `docs/DECISIONS.md` | — | L2 |

## 5. GATE G0 — Cho phép bắt đầu phát triển

Ghi kết quả vào `docs/gates/G0-<YYYY-MM-DD>.md` — copy từ khung `docs/gates/_TEMPLATE-G0.md` do `generate_gates.py` sinh. Bảng dưới sinh từ `gates.yaml`; cột Mức = áp dụng từ mức đó trở lên.

<!-- BEGIN GENERATED: G0 — sửa ở gates.yaml, không sửa tay -->
| ID | Điều kiện | Rule | Mức | Kiểm tra | Bằng chứng | Ghi chú |
|---|---|---|---|---|---|---|
| G0-1 | Profile điền đủ theo mức (L0: chỉ §1, §2, §8), có dòng phê duyệt | — | L0 | Thủ công | `docs/PROFILE.md` §8 |  |
| G0-2 | Đã xác định PoC hay production | R-PRE-2 | L0 | Thủ công | PROFILE §2 |  |
| G0-3 | Tính năng milestone 1 có spec + AC | R-PRE-3, R-PRE-4 | L1 | Thủ công | `docs/specs/` |  |
| G0-4 | Mỗi luồng chính có danh sách ca lỗi/ngoại lệ | NT-01 | L1 | Thủ công | mục "Ca lỗi" trong spec |  |
| G0-5 | Module lõi, owner, dữ liệu sở hữu đã xác định | — | L1 | Thủ công | `docs/MODULE_MAP.md` | Contract module: `02` §3 |
| G0-6 | Data model + ràng buộc được người duyệt | S-DATA-3, R-DEP-7 | L2 | Thủ công | `docs/data-model.md` |  |
| G0-7 | Ma trận phân quyền đã viết | S-SEC-3 | L2 | Thủ công | `docs/authz-matrix.md` |  |
| G0-8 | Rủi ro chính + biện pháp | R-PRE-6 | L2 | Thủ công | RSK-n |  |
| G0-9 | Kế hoạch kiểm chứng | S-TEST-1, S-TEST-2, R-AI-9 | L1 | Thủ công | ADR |  |
| G0-10 | Kế hoạch hạ tầng sơ bộ | S-OPS-1, S-OPS-4, S-OPS-5 | L2 | Thủ công | ADR |  |
| G0-11 | Không còn câu hỏi mở **chặn** | R-PRE-7 | L1 | Thủ công | `docs/STATE.md` |  |
| G0-12 | Người có quyền quyết định xác nhận phạm vi — **ghi trong repo** | — | L0 | Thủ công | chữ ký trong gate record |  |
| G0-13 | `GATES_EFFECTIVE.md` đã sinh từ profile | — | L1 | Thủ công | `docs/GATES_EFFECTIVE.md` |  |
<!-- END GENERATED: G0 -->

Thiếu mục bắt buộc → **dừng, hỏi lại**. Không "tạm code thử".
