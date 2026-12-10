# Kho bài học tùy chỉnh của playbook (knowledge · append-only)

> Owner: <người bảo trì playbook> · Last verified: <YYYY-MM-DD> · Review: hằng quý (gộp bài học, đề xuất đổi mặc định) · Source of truth: file này
> **Mục đích:** để project sau biết project trước đã chỉnh gì, vì sao, và kết quả ra sao.
> **Luồng ghi:** mỗi project ghi vào `docs/TAILORING_LESSONS.md` **của project** (G3M-7, G3Q-5, sau postmortem). Khi kết thúc milestone/project, tech owner gửi PR về file này ở playbook gốc. **Không** ghi vào bản sao `docs/playbook/` trong project (bản chỉ đọc, bị ghi đè khi nâng phiên bản).
> **Tầng:** đây là tài liệu sống của playbook (tốc độ thay đổi kiểu Tầng 3), không thuộc Tầng 2.
> **Cách dùng:** khi lập profile mới, lọc theo "Loại project" và "T-nn" để tham khảo. Bài học lặp lại ở ≥ 2 project → đề xuất đổi mặc định trong `tier-2-process/17-tailoring-guide.md` hoặc `10-project-profile.md` (ghi CHANGELOG).
> **Quy tắc:** chỉ thêm, không sửa mục cũ (thêm mục mới nếu kết luận thay đổi). Không ghi thông tin bí mật của khách hàng.

## Mẫu một mục

```markdown
### LES-<số>: <tóm tắt một dòng>
- Ngày · Project (tên hoặc mã) · Loại project · Mức L · Chế độ team/solo
- Mục tùy chỉnh: T-nn (và rule liên quan)
- Đã chỉnh gì: <giá trị mặc định> → <giá trị đã dùng>
- Vì sao: <bằng chứng / bối cảnh lúc quyết định>
- Kết quả thực tế: <tốt / xấu / không rõ, kèm số liệu nếu có>
- Khuyến nghị cho project sau: <giữ mặc định / chỉnh tương tự khi ... / tránh ...>
- Có đề xuất đổi playbook không: không / có → <mô tả>, trạng thái <chờ / đã áp dụng ở v...>
```

## Ví dụ (minh họa cách ghi, không phải dữ liệu thật)

### LES-000: Tool nội bộ không load test vẫn cạn pool DB ngày chốt kỳ
- 2026-xx-xx · Project mẫu · Tool nội bộ · L1 · solo
- Mục tùy chỉnh: T-15 (S-TEST-6), S-CON-5
- Đã chỉnh gì: giữ mặc định L1 (không load test), giữ cấu hình pool mặc định của framework
- Vì sao: ~30 người dùng, nghĩ là không có đột biến
- Kết quả thực tế: ngày chốt báo cáo cuối tháng, cả 30 người mở cùng lúc → cạn pool kết nối mặc định
- Khuyến nghị: L1 vẫn chạy một kịch bản đơn giản "toàn bộ người dùng thao tác cùng lúc"; hỏi rõ có ngày chốt kỳ không (Q-B2)
- Đề xuất đổi playbook: có → đã đưa vào T-15 ở v1.2

---

## Nhật ký

| ID | Ngày | Loại project | T-nn | Tóm tắt | Đề xuất playbook |
|---|---|---|---|---|---|
| | | | | | |
