# Ma trận phân quyền

> Owner · Last verified · Review: khi đổi vai trò/quyền · Mặc định: **từ chối** (S-SEC-2) · Mỗi ô "Có" và một số ô "Không" phải có test (S-SEC-3, G1C-5)

| Tài nguyên · Hành động | <Vai trò 1> | <Vai trò 2> | <Vai trò 3> | Điều kiện thêm (sở hữu, trạng thái, phê duyệt) |
|---|---|---|---|---|
| Đơn hàng · xem | | | | chỉ đơn của mình (chống IDOR) |
| Đơn hàng · tạo | | | | |
| Đơn hàng · duyệt | | | | |
| Người dùng · đổi vai trò | | | | audit log (S-SEC-8) |
