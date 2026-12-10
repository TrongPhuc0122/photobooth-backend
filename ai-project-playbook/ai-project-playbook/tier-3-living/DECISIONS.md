# DECISIONS.md — Quyết định (ADR) & ngoại lệ (EXC)

> Owner: <tech owner> · Last verified: <YYYY-MM-DD> · Review: hằng quý (rà EXC hết hạn) · Source of truth: file này
> **Quy tắc ghi:** nội dung một ADR/EXC **không sửa** sau khi `Accepted`. Chỉ được cập nhật trường *Trạng thái* và bảng chỉ mục. Muốn đổi quyết định → ADR mới, đánh dấu cũ `Superseded by ADR-n`.
> Đây là nơi **duy nhất** ghi ngoại lệ so với playbook. Không được xóa file này vì STALE (F-5).

## Chỉ mục
| ID | Tiêu đề | Trạng thái | Ngày | Hết hạn (EXC) |
|---|---|---|---|---|
| ADR-001 | Kiến trúc modular monolith | Proposed | | |
| ADR-002 | Stack & công cụ | Proposed | | |
| ADR-003 | Kế hoạch kiểm chứng | Proposed | | |

## Mẫu ADR
```markdown
### ADR-000: <tiêu đề>
- Ngày · Trạng thái: Proposed / Accepted / Superseded by ADR-xxx · Người quyết định
- Bối cảnh & ràng buộc:
- Các lựa chọn (ưu/nhược):
- Quyết định:
- Hệ quả (tốt / xấu / việc phải làm):
- Xem lại khi:
```

## Mẫu EXC
```markdown
### EXC-000: Bỏ qua/giảm <Rule ID>
- Ngày · Trạng thái: Active / Closed · Người duyệt
- Lý do & phạm vi:
- Rủi ro chấp nhận · Người chịu trách nhiệm:
- **Hết hạn:** <YYYY-MM-DD> · Việc cần làm để đóng:
```
