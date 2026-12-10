# Data model

> Owner · Last verified · Review: khi đổi schema · Source of truth: migrations (file này mô tả ý định và ràng buộc)

## Theo module
### Module `<tên>`
| Bảng | Cột chính | Ràng buộc (PK, UNIQUE, CHECK, NOT NULL, FK **trong module**) | Tham chiếu sang module khác (bằng ID) | Ghi chú dữ liệu cá nhân / thời hạn lưu |
|---|---|---|---|---|

## Quy ước
- Tiền: `<decimal(p,s) | integer đơn vị nhỏ nhất>` · Thời điểm: UTC · Lịch tương lai theo giờ địa phương: + timezone ID (S-DATA-4)
- Xóa mềm/cứng: <chính sách, ADR-n> (T-12)
- Index cho truy vấn nóng: <danh sách>
