# RUNBOOK.md — Vận hành & sự cố

> Owner: <tên> · Last verified: <YYYY-MM-DD> · Review: hằng quý + sau mỗi sự cố · Source of truth: hạ tầng thực + diễn tập
> Viết cho người đang hoảng lúc 3 giờ sáng: ngắn, lệnh chạy được. Không được xóa vì STALE (F-5).

## 1. Tổng quan
Sơ đồ: <link> · Môi trường & địa chỉ: <...> · Cách xin quyền truy cập: <...>

## 2. Thao tác
| Việc | Lệnh / cách làm | Diễn tập gần nhất | Thời gian đo được |
|---|---|---|---|
| Deploy | | | |
| Rollback code | | | |
| Bù trừ migration | | | |
| Restart | | | |
| Xem log theo correlation id | | | |
| Restore backup | | | |
| Xoay vòng secret (S-SEC-11) | | | |

## 3. Sự cố thường gặp
| Triệu chứng | Nguyên nhân hay gặp | Kiểm tra | Xử lý | Báo ai |
|---|---|---|---|---|
| 5xx tăng | | | | |
| Cạn kết nối DB | | | | |
| Đầy đĩa / hết RAM | | | | |
| Dịch vụ ngoài chết | | | | |
| SSL hết hạn | | | | |
| Chi phí LLM/hạ tầng tăng đột biến | | | | |

## 4. Quy trình sự cố
Xác nhận & phân loại (SEV1/2/3) → thông báo → giảm thiểu (ưu tiên khôi phục, rollback) → xử lý gốc → postmortem ≤ 5 ngày làm việc (R-RUN-2).

## 5. Liên hệ & trực
| Vai trò | Người | Liên hệ | Lịch |
|---|---|---|---|

## 6. Mẫu postmortem
Tóm tắt · Tác động · Dòng thời gian · Nguyên nhân gốc · Phát hiện thế nào · Điều làm tốt/chưa tốt · Hành động (người, hạn) · **Rule/gate/test/alert/tham số nào ngăn tái diễn?** (→ CHANGELOG hoặc `18-tailoring-lessons.md`)
