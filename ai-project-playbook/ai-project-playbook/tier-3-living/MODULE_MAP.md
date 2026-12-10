# MODULE_MAP.md — Bản đồ module

> Owner: <tên> · Last verified: <YYYY-MM-DD> · Review: hằng tháng · Source of truth: code (ưu tiên sinh tự động bằng công cụ T-07)

| Module | Mục đích | Owner | Lõi? | Public API (tóm tắt) | Dữ liệu sở hữu | Phụ thuộc | Kích thước (dòng) |
|---|---|---|---|---|---|---|---|

## Sơ đồ phụ thuộc
```mermaid
graph LR
  app --> orders
  app --> inventory
  orders -->|api| inventory
  orders --> shared
  inventory --> shared
```
Mũi tên giữa module chỉ trỏ tới `api/`. Có chu trình = vi phạm R-DEP-4.

## Module cần chú ý
| Module | Vấn đề (vượt giới hạn, bus factor 1, sửa nhiều) | Kế hoạch / DEBT-n |
|---|---|---|
