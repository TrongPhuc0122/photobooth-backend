# 14 — Phase 3: Sau khi deploy (Tầng 2 · Quy trình chung)

> Sản phẩm thật chỉ lộ vấn đề sau khi có người dùng thật. Gate ở phase này **chạy theo nhịp**, không phải một lần.

## 1. Rule
- **R-RUN-1** `[L2]` 48 giờ đầu: theo dõi sát, có người sẵn sàng rollback/hotfix.
- **R-RUN-2** `[L2]` Sự cố đáng kể → postmortem không đổ lỗi trong ≤ 5 ngày làm việc (mẫu ở `RUNBOOK.md` §6). Kết luận phải trả lời: rule/gate/test/alert/tham số nào ngăn tái diễn → `docs/TAILORING_LESSONS.md` hoặc đề xuất cho playbook.
- **R-RUN-3** `[L1]` Bug production → test tái hiện trước, sửa sau (S-TEST-7).
- **R-RUN-4** `[L1]` Hotfix vẫn đi qua G1B + smoke. Không "sửa nhanh trên server".
- **R-RUN-5** `[L2]` Diễn tập restore, rollback định kỳ (G3Q).
- **R-RUN-6** `[L1]` Phản hồi người dùng và số liệu thật cập nhật lại spec, backlog, profile (nếu tải/rủi ro khác dự kiến).
- **R-RUN-7** `[L1]` Cập nhật dependency/bản vá theo nhịp cố định.

## 2. Nhịp rà soát

**Mốc một lần sau go-live**

| Mốc | Việc | Gate | Mức |
|---|---|---|---|
| Giờ 0–48 | Theo dõi dashboard/alert; kiểm tra luồng sống còn; phân loại feedback; sẵn sàng rollback | **G3H** | L1 |
| Ngày 7 | Rà lỗi, log bất thường, hiệu năng thật so với dự báo; chỉnh tài nguyên; cập nhật RUNBOOK. *Chỉ review, không có gate.* | — | L1 |
| Ngày 30 | So tải/chi phí với giả định; restore thử; nợ kỹ thuật; retro | **G3M** | L1 |

**Định kỳ**

| Nhịp | Việc | Gate | Mức |
|---|---|---|---|
| Hằng tuần | Lỗi mới, alert ồn, bản vá khẩn | — | L1 |
| Hằng tháng | Dependency + quét lỗ hổng; rà quyền truy cập; chi phí; `check_doc_freshness.py` | — | L1 |
| Hằng quý | Rà EXC hết hạn; rà lại profile; dependency (L1) · diễn tập restore/rollback, onboarding test, eval LLM (L2) | **G3Q** | L1 |
| Hằng năm | Rà Tầng 1 playbook; đánh giá bảo mật độc lập (L3); rà tuân thủ | — | L2 |

## 3. Câu hỏi sau deploy
| # | Câu hỏi | Mức |
|---|---|---|
| Q-R1 | Tỉ lệ lỗi, độ trễ, CPU/RAM/đĩa/kết nối DB thực tế so với ngưỡng profile (L1: `error_rate_max`; L2+: thêm p95, SLO)? | L1 |
| Q-R2 | Lỗi nào lặp lại mà chưa có test tái hiện? | L1 |
| Q-R3 | Alert nào ồn? Alert nào lẽ ra phải kêu mà không kêu? | L2 |
| Q-R4 | Người dùng bỏ ở bước nào? Gặp trạng thái nào thiết kế chưa lường? | L1 |
| Q-R5 | Dữ liệu bẩn kiểu mới nào validation chưa chặn? | L1 |
| Q-R6 | Người dùng làm khác spec ở luồng nào? | L1 |
| Q-R7 | Có dữ liệu trùng/âm/lệch (dấu hiệu race condition)? | L1 |
| Q-R8 | Truy cập bất thường? Quyền của người đã rời team đã thu hồi? | L1 |
| Q-R9 | Backup gần nhất restore thử khi nào? RTO thực tế? | L1 |
| Q-R10 | Yêu cầu xóa/xuất dữ liệu cá nhân nào chưa xử lý? | L2 |
| Q-R11 | Module nào phình to, sửa nhiều nhất, chỉ một người hiểu? | L1 |
| Q-R12 | Nợ kỹ thuật tăng hay giảm? EXC nào sắp hết hạn? | L1 |
| Q-R13 | Chi phí vận hành (cả token LLM nếu có) so với kế hoạch? | L1 |
| Q-R14 | Bài học lần này cho thấy rule/gate/câu hỏi/**tham số tùy chỉnh** nào cần đổi? → `docs/TAILORING_LESSONS.md` (project), rồi gửi về playbook gốc | L1 |

## 4. Gate theo nhịp

### G3H — 48 giờ sau go-live (`docs/gates/G3H-<ngày>.md`)
<!-- BEGIN GENERATED: G3H — sửa ở gates.yaml, không sửa tay -->
| ID | Điều kiện | Rule | Mức | Kiểm tra | Bằng chứng | Ghi chú |
|---|---|---|---|---|---|---|
| G3H-1 | Luồng sống còn hoạt động trên prod (smoke + kiểm tay) | S-TEST-5 | L1 | Tự động + Thủ công | kết quả smoke + ghi chú kiểm tay |  |
| G3H-2 | Không alert nghiêm trọng tồn đọng; tỉ lệ lỗi dưới ‹error_rate_max› | S-OBS-5 | L2 | Thủ công | ảnh dashboard/alert |  |
| G3H-3 | Backup đầu tiên sau go-live thành công | S-OPS-4 | L1 | Thủ công | log backup |  |
| G3H-4 | Feedback ban đầu đã phân loại; hotfix (nếu có) đi qua G1B | R-RUN-4 | L1 | Thủ công | danh sách feedback đã phân loại |  |
<!-- END GENERATED: G3H -->

### G3M — 30 ngày (`docs/gates/G3M-<ngày>.md`)
<!-- BEGIN GENERATED: G3M — sửa ở gates.yaml, không sửa tay -->
| ID | Điều kiện | Rule | Mức | Kiểm tra | Bằng chứng | Ghi chú |
|---|---|---|---|---|---|---|
| G3M-1 | Tài nguyên/chi phí trong dự kiến hoặc đã điều chỉnh có ADR | R-RUN-6 | L1 | Thủ công | số liệu tài nguyên/chi phí; ADR nếu điều chỉnh |  |
| G3M-2 | Restore thử sau go-live đạt RPO ‹rpo› / RTO ‹rto› | S-OPS-4 | L1 | Thủ công | thời gian restore đo được |  |
| G3M-3 | RUNBOOK cập nhật theo sự cố thật | — | L1 | Thủ công | diff RUNBOOK |  |
| G3M-4 | Postmortem cho mọi sự cố đáng kể đã xong, hành động đã giao | R-RUN-2 | L2 | Thủ công | postmortem |  |
| G3M-5 | Không tài liệu sống nào `STALE` (F-5) | F-5 | L1 | Tự động | output `check_doc_freshness.py --strict` |  |
| G3M-6 | Backlog nợ có thứ tự ưu tiên và ngân sách (T-08) | R-SUS-9 | L2 | Thủ công | `docs/RISKS_AND_DEBT.md` |  |
| G3M-7 | Profile còn đúng với tải/rủi ro thực tế; nếu không → cập nhật tham số, ghi bài học vào `docs/TAILORING_LESSONS.md` | R-RUN-6 | L1 | Thủ công | diff PROFILE + mục LES |  |
<!-- END GENERATED: G3M -->

### G3Q — Hằng quý (`docs/gates/G3Q-<YYYY>-Q<n>.md`)
<!-- BEGIN GENERATED: G3Q — sửa ở gates.yaml, không sửa tay -->
| ID | Điều kiện | Rule | Mức | Kiểm tra | Bằng chứng | Ghi chú |
|---|---|---|---|---|---|---|
| G3Q-1 | Diễn tập rollback + restore đạt | R-RUN-5, S-OPS-5 | L2 | Thủ công | thời gian rollback/restore đo được |  |
| G3Q-2 | Dependency/bản vá cập nhật; không lỗ hổng nghiêm trọng tồn đọng | R-RUN-7, S-SEC-9 | L1 | Tự động | báo cáo quét |  |
| G3Q-3 | EXC hết hạn đã đóng hoặc gia hạn có lý do | — | L1 | Thủ công | chỉ mục `docs/DECISIONS.md` |  |
| G3Q-4 | Onboarding test đạt (solo: dựng lại từ máy sạch) | R-SUS-8 | L2 | Thủ công | ghi chú chỗ vấp | Solo: dựng lại từ máy/container sạch chỉ theo README |
| G3Q-5 | Mức L và tham số profile còn đúng (người dùng/dữ liệu/rủi ro tăng → nâng mức) | — | L1 | Thủ công | PROFILE (Last verified) |  |
| G3Q-6 | Eval set LLM chạy lại trên model/prompt hiện tại (nếu có) | S-LLM-4 | L2 | Tự động | báo cáo eval | Chỉ khi có tính năng LLM |
<!-- END GENERATED: G3Q -->
