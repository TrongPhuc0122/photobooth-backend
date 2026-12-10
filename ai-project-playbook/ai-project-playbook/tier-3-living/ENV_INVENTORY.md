# ENV_INVENTORY.md — Biến môi trường, secret & dịch vụ ngoài

> Owner: <tên> · Last verified: <YYYY-MM-DD> · Review: hằng quý + mỗi lần thêm biến · Source of truth: config schema trong code (ưu tiên sinh tự động)
> **Không ghi giá trị secret.** Không được xóa file này vì STALE (F-5).

| Biến | Mục đích | Bắt buộc ở (dev/stg/prod) | Nơi lưu giá trị | Secret? | Xoay vòng | Module dùng |
|---|---|---|---|---|---|---|

## Dịch vụ bên thứ ba
| Dịch vụ | Mục đích | Sandbox/Prod | Giới hạn/phí | Khi dịch vụ chết | Owner tài khoản | Key hết hạn |
|---|---|---|---|---|---|---|

## Quy tắc
- Biến có trong code mà không có ở đây → CI fail (khi tự động được).
- Người được truy cập secret prod: <danh sách>. Công cụ/agent AI: **không** (R-AI-12).
