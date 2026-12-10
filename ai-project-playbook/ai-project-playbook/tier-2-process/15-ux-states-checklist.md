# 15 — Checklist trạng thái UX (Tầng 2)

> Chi tiết hóa S-UX-1..6. Dùng khi viết spec (mục "Trạng thái UI") và review PR (G1B-8). Thiết bị/trình duyệt/mức a11y mục tiêu: profile ⚙`T-21`.

| Hạng mục | Câu hỏi | Rule |
|---|---|---|
| Loading | API chậm 2–3 giây / 4G chập chờn: skeleton, spinner hay tiến trình? | S-UX-1 |
| Chống bấm trùng | Nút ghi dữ liệu bị khóa khi xử lý? Backend có idempotency? | S-UX-2, S-CON-3 |
| Empty | Người dùng mới chưa có dữ liệu thấy gì? Có hướng dẫn bước đầu? | S-UX-1 |
| Error | Mất mạng, 4xx, 5xx, timeout: nói rõ chuyện gì + làm gì tiếp? Có thử lại? Không lộ mã kỹ thuật? | S-UX-3, S-ERR-1 |
| Validation | Lỗi hiện đúng trường, ngay lập tức, giữ dữ liệu đã nhập? Backend validate lại? | S-DATA-1 |
| Partial / Offline | Dữ liệu tải một phần, cũ, đang đồng bộ, mất kết nối? | S-UX-1 |
| Session | Hết phiên giữa chừng: giữ công việc dở và đưa về đăng nhập mượt? | S-SEC-5 |
| Permission | Không có quyền: ẩn, vô hiệu hóa hay giải thích? (Backend vẫn chặn) | S-SEC-2 |
| Responsive | Màn nhỏ, tablet, desktop; chữ dài; nút quan trọng không bị che | S-UX-4 |
| Trình duyệt | Đủ trình duyệt mục tiêu ở profile | S-UX-4 |
| Dữ liệu cực đoan | Tên rất dài, danh sách rất dài (phân trang), 0 phần tử, Unicode/emoji | S-DATA-2, R-EXP-7 |
| Hành động nguy hiểm | Xóa / không hoàn tác có xác nhận hoặc undo? | — |
| Thành công | Biết đã thành công và bước tiếp theo? | — |
| Truy cập | Nhãn form, tương phản, bàn phím, focus rõ | S-UX-6 |
| Định dạng | Ngày, tiền, múi giờ, ngôn ngữ đúng người dùng | S-DATA-4 |
| Đầu ra LLM (nếu có) | Đang sinh, sinh lỗi, sinh nội dung không phù hợp, chậm: hiển thị thế nào? Người dùng sửa/hủy được không? | S-LLM-2, S-LLM-5 |
