# Test case resilience — Module Upload

Mục tiêu: với input xấu, quá lớn hoặc dồn dập, server phải **từ chối gọn gàng** (400 / 401 / 403 / 409 / 413 / 429)
và **giữ ổn định** (không 500, không rò rỉ RAM/ổ đĩa, không để lại file/bản ghi mồ côi).

Chỉ chạy trên môi trường local/staging của dự án, không chạy load test vào production.

## 1. Phạm vi

| Endpoint | Xác thực | Kiểu body | Giới hạn hiện có (đọc từ code) |
|---|---|---|---|
| `POST api/Photo` | Booth HMAC | JSON, `Base64Image` | Không có `RequestSizeLimit` → mặc định Kestrel ~28,6 MB. Không kiểm tra nội dung là ảnh. |
| `POST api/Video` | Booth HMAC | multipart, 1 file | `RequestSizeLimit(100 MB)`. Không kiểm tra nội dung là MP4. 1 video / hóa đơn (unique index). |
| `POST api/Session/files` | Booth HMAC | multipart, nhiều file | 500 MB / request, tối đa 200 file / phiên, chỉ kiểm tra **đuôi file** (.jpg .jpeg .png .mp4 .mov). |
| `POST api/Frames` | JWT admin (FallbackPolicy) | JSON, 3 ảnh base64 | Mặc định Kestrel. `Image.Load` giải mã toàn bộ ảnh rồi mới kiểm tra 1200×1800. |
| `POST api/Topics` | JWT admin | JSON, 1 ảnh base64 | Mặc định Kestrel. |

Nguồn: [PhotoController.cs](../../API/Controllers/PhotoController.cs), [VideoController.cs](../../API/Controllers/VideoController.cs),
[SessionController.cs](../../API/Controllers/SessionController.cs), [SessionService.cs](../../Application/Services/SessionService.cs),
[FrameService.cs](../../Application/Services/FrameService.cs).

## 2. Quy ước

- **Loại:** `U` = unit test (service, mock repo) · `I` = integration test (`WebApplicationFactory` + SQL Server thật) · `L` = load test (k6 / NBomber, staging).
- **Ưu tiên:** P1 = phải có trước khi lên production · P2 = nên có · P3 = khi có thời gian.
- **Hiện trạng:** dự đoán từ việc đọc code, cần chạy test để xác nhận.
  ✅ đã đúng kỳ vọng · ⚠️ nhiều khả năng sai kỳ vọng, cần sửa code · ❓ chưa rõ, test sẽ trả lời.
- **Request chuẩn:** mỗi nhóm có một request hợp lệ. Mỗi case chỉ làm hỏng **một** yếu tố, phần còn lại giữ nguyên.

## 3. Xác thực & phân quyền (chạy trước mọi thứ khác)

| ID | Endpoint | Kịch bản | Kỳ vọng | Hiện trạng | Loại | Ưu tiên |
|---|---|---|---|---|---|---|
| UP-AUTH-01 | Photo, Video, Session/files | Không có header `Authorization` | 401, không ghi file, không đọc hết body | ✅ | I | P1 |
| UP-AUTH-02 | Photo, Video, Session/files | Token booth sai chữ ký | 401 | ✅ | I | P1 |
| UP-AUTH-03 | Photo, Video, Session/files | Token booth hết hạn (ngoài `ClockSkewSeconds`) | 401 | ✅ | I | P1 |
| UP-AUTH-04 | Photo, Video, Session/files | Dùng lại token cũ (cùng nonce) lần 2 | 401 (chống phát lại) | ✅ | I | P1 |
| UP-AUTH-05 | Photo, Video, Session/files | Gọi qua HTTP thường (không HTTPS) | Bị từ chối theo đặc tả booth security | ❓ | I | P2 |
| UP-AUTH-06 | Photo, Video | `BoothId` trong body khác booth trong token | 403 | ✅ | I | P1 |
| UP-AUTH-07 | Photo, Video, Session/files | `InvoiceCode` thuộc booth khác | 400 "Hóa đơn không thuộc booth này", không ghi file | ✅ | I | P1 |
| UP-AUTH-08 | Frames, Topics | Không có JWT | 401 | ✅ | I | P1 |
| UP-AUTH-09 | Frames, Topics | JWT của tài khoản không phải admin | 403 | ❓ (cần kiểm tra policy role) | I | P1 |
| UP-AUTH-10 | Frames, Topics | Dùng token booth gọi API admin | 401/403 | ❓ | I | P2 |

## 4. Kích thước body & file

| ID | Endpoint | Kịch bản | Kỳ vọng | Hiện trạng | Loại | Ưu tiên |
|---|---|---|---|---|---|---|
| UP-SIZE-01 | Video | File đúng 100 MB (biên) | 201 | ❓ (100 MB tính cả phần multipart, file thật phải nhỏ hơn một chút) | I | P2 |
| UP-SIZE-02 | Video | File 101 MB | 413, không ghi file `.tmp` | ❓ | I | P1 |
| UP-SIZE-03 | Video | Header `Content-Length` nhỏ nhưng body gửi lớn hơn | Kestrel cắt, 400/413 | ✅ (Kestrel) | I | P3 |
| UP-SIZE-04 | Session/files | Tổng request > 500 MB | 413, không file nào được ghi | ❓ | I | P1 |
| UP-SIZE-05 | Session/files | 1 file ≈ 499 MB | Cần quyết định: có cho phép 1 file lớn như vậy? Đề xuất thêm giới hạn **mỗi file** (vd ảnh ≤ 20 MB, clip ≤ 200 MB) | ⚠️ chưa có giới hạn mỗi file | U/I | P1 |
| UP-SIZE-06 | Photo | `Base64Image` ≈ 25 MB (dưới mặc định Kestrel) | Nên từ chối nếu vượt mức hợp lý cho ảnh in (đề xuất ≤ 15 MB sau giải mã) | ⚠️ chưa có giới hạn riêng | I | P1 |
| UP-SIZE-07 | Photo | Body JSON > 30 MB | 413 | ❓ (mặc định Kestrel, nên ghi rõ bằng `RequestSizeLimit`) | I | P2 |
| UP-SIZE-08 | Frames | 3 ảnh base64, tổng body > 30 MB | 413 | ❓ | I | P2 |
| UP-SIZE-09 | Mọi endpoint | File 0 byte | 400 "File rỗng"/"Thiếu file" | ✅ Video, Session · ⚠️ Photo (`Base64Image = ""` → ghi file 0 byte?) | U | P1 |
| UP-SIZE-10 | Session/files | Danh sách `files` rỗng | 400 "Thiếu file" | ✅ | U | P2 |

## 5. Nội dung & định dạng file

| ID | Endpoint | Kịch bản | Kỳ vọng | Hiện trạng | Loại | Ưu tiên |
|---|---|---|---|---|---|---|
| UP-FMT-01 | Photo | `Base64Image` không phải base64 | 400 "Base64Image không hợp lệ" | ✅ | U | P1 |
| UP-FMT-02 | Photo | Base64 hợp lệ nhưng nội dung là văn bản / file thực thi | 400, không ghi file | ⚠️ hiện ghi thẳng ra `.png` | U | P1 |
| UP-FMT-03 | Photo | Base64 có tiền tố `data:image/png;base64,` | Thống nhất: hoặc chấp nhận (như Frame) hoặc báo lỗi rõ ràng | ⚠️ Photo không gọi `CleanBase64` → 400 | U | P3 |
| UP-FMT-04 | Session/files | File đuôi `.jpg` nhưng nội dung là HTML/script | 400 (kiểm tra magic bytes) | ⚠️ chỉ kiểm tra đuôi | U | P1 |
| UP-FMT-05 | Session/files | Đuôi in hoa `.JPG`, `.MoV` | 201 | ✅ (`OrdinalIgnoreCase`) | U | P3 |
| UP-FMT-06 | Session/files | Đuôi kép `photo.jpg.exe`, không đuôi, đuôi `.svg` / `.html` | 400 | ✅ | U | P2 |
| UP-FMT-07 | Session/files | Tên file chứa `../`, ký tự đặc biệt, dài 1000 ký tự | Lưu bằng tên GUID, không ghi ra ngoài thư mục phiên | ✅ (tên lưu = GUID + đuôi) | U | P1 |
| UP-FMT-08 | Video | Nội dung không phải MP4 | 400 | ⚠️ hiện lưu mọi byte thành `.mp4` | U | P2 |
| UP-FMT-09 | Frames | Ảnh đúng định dạng nhưng sai kích thước 1200×1800 | 400 kèm kích thước hiện tại | ✅ | U | P2 |
| UP-FMT-10 | Frames, Topics | Base64 hợp lệ nhưng không phải ảnh | 400 "không đúng định dạng ảnh" | ✅ Frame · ❓ Topic | U | P2 |
| UP-FMT-11 | Frames | Ảnh header hỏng / bị cắt nửa (truncated PNG) | 400, không 500 | ⚠️ chỉ bắt `UnknownImageFormatException`, `InvalidImageContentException` sẽ thành 500 | U | P1 |
| UP-FMT-12 | Frames | Ảnh nén nhỏ nhưng khai báo kích thước pixel cực lớn (vd 50 000×50 000) | 400 nhanh, RAM không tăng đột biến | ⚠️ `Image.Load` giải mã hết trước khi so kích thước. Nên dùng `Image.Identify` để đọc kích thước trước | U/L | P1 |
| UP-FMT-13 | Session/files | Response khi xem file: header `X-Content-Type-Options: nosniff` | Có header, trình duyệt không tự đoán kiểu | ⚠️ chưa thấy set | I | P2 |

## 6. Nghiệp vụ & đồng thời

| ID | Endpoint | Kịch bản | Kỳ vọng | Hiện trạng | Loại | Ưu tiên |
|---|---|---|---|---|---|---|
| UP-BIZ-01 | Video | Upload video lần 2 cho cùng hóa đơn | 400/409 "Đã tồn tại video" | ✅ | I | P1 |
| UP-BIZ-02 | Video | 2 request **song song** cùng hóa đơn | 1 thành công, 1 lỗi 4xx; chỉ còn 1 file trên đĩa | ⚠️ request thua nhận **500** "Lỗi tạo video 002"; file được xóa đúng | I | P2 |
| UP-BIZ-03 | Photo + Video + Session/files | Upload song song cùng hóa đơn chưa có phiên | Chỉ 1 `CaptureSession` được tạo, cả 3 thành công | ✅ (đã xử lý unique InvoiceCode) | I | P1 |
| UP-BIZ-04 | Session/files | Phiên đang có 199 file, gửi 2 file | 400 "tối đa 200 file", không ghi file | ✅ | U | P1 |
| UP-BIZ-05 | Session/files | Phiên có 150 file, gửi **song song** 2 request × 30 file | Tổng ≤ 200 | ⚠️ đếm rồi mới ghi, không khóa → có thể vượt 200 | I | P2 |
| UP-BIZ-06 | Session/files | Request có 3 file, file thứ 3 sai đuôi | 400, **không** file nào được ghi | ✅ (kiểm tra hết trước khi ghi) | U | P1 |
| UP-BIZ-07 | Session/files | Lỗi DB khi `SaveChanges` sau khi đã ghi file | Xóa hết file đã ghi, trả lỗi | ✅ | U | P2 |
| UP-BIZ-08 | Photo | Ghi file thất bại (ổ đầy / không có quyền) sau khi đã lưu bản ghi | Không còn bản ghi `Photo` có `ImageUrl` rỗng | ⚠️ bản ghi đã `SaveChanges` trước khi ghi file → mồ côi | U | P2 |
| UP-BIZ-09 | Video | Client ngắt kết nối giữa chừng | Xóa `.tmp`, không có bản ghi | ❓ | I | P2 |
| UP-BIZ-10 | Mọi endpoint | Lỗi 500 trả về chi tiết exception (`ex.Message`) | Chỉ trả thông báo chung, chi tiết ghi log | ⚠️ đang trả `ex.Message` cho client | U | P2 |

## 7. Tải & tài nguyên (load test trên staging)

| ID | Endpoint | Kịch bản | Kỳ vọng | Hiện trạng | Loại | Ưu tiên |
|---|---|---|---|---|---|---|
| UP-LOAD-01 | Session/files | N booth upload đồng thời, mỗi booth 20 file ảnh 5 MB (N = số booth thực tế × 2) | p95 trong ngưỡng chấp nhận, 0 lỗi 5xx | ❓ | L | P1 |
| UP-LOAD-02 | Video | N booth upload video 80 MB đồng thời | RAM ổn định (stream ra đĩa, không buffer toàn bộ vào RAM) | ❓ cần đo | L | P1 |
| UP-LOAD-03 | Photo | N request `Base64Image` 10 MB đồng thời | RAM tăng tuyến tính rồi trở lại; ghi nhận mức RAM đỉnh | ⚠️ JSON base64 nằm toàn bộ trong RAM (chuỗi + mảng byte ≈ 2,3× kích thước ảnh) | L | P1 |
| UP-LOAD-04 | Frames | Upload liên tục ảnh kích thước lớn | Không tràn RAM, GC thu hồi được | ❓ | L | P2 |
| UP-LOAD-05 | Mọi endpoint | Client gửi body rất chậm | Kestrel cắt kết nối theo `MinRequestBodyDataRate`, không giữ luồng mãi | ✅ mặc định Kestrel; xác nhận reverse proxy không tắt | L | P2 |
| UP-LOAD-06 | Mọi endpoint upload | Một booth gửi request dồn dập | Bị giới hạn (429) | ⚠️ chưa có rate limit cho upload. Đề xuất giới hạn theo `BoothId` | I/L | P2 |
| UP-LOAD-07 | Hệ thống | Ổ đĩa gần đầy (còn < 1 GB) | Upload trả lỗi rõ ràng, không ghi nửa chừng; có cảnh báo | ❓ | L | P2 |
| UP-LOAD-08 | Hệ thống | `MediaCleanupWorker` chạy trong lúc đang upload | Không xóa file của phiên vừa tạo; không lỗi khóa file | ❓ | I | P3 |

## 8. Tổng hợp việc cần sửa (từ các case ⚠️)

Xếp theo mức độ ưu tiên. Mỗi mục nên có test **viết trước** (đỏ) rồi mới sửa code (xanh).

1. **Kiểm tra nội dung file thật** (magic bytes) cho Photo, Session/files, Video: UP-FMT-02, 04, 08.
2. **Giới hạn kích thước rõ ràng**: mỗi file trong Session/files, `Base64Image` của Photo, `RequestSizeLimit` cho Photo/Frames/Topics: UP-SIZE-05, 06, 07, 08.
3. **Frame dùng `Image.Identify` trước `Image.Load`** và bắt thêm `InvalidImageContentException`: UP-FMT-11, 12.
4. **Không trả `ex.Message` ra client**: UP-BIZ-10.
5. **Rate limit upload theo booth**: UP-LOAD-06.
6. Trả 4xx thay vì 500 khi trùng video do upload song song: UP-BIZ-02.
7. Giới hạn 200 file / phiên không bị vượt khi upload song song: UP-BIZ-05.
8. Không để lại bản ghi Photo mồ côi khi ghi file lỗi: UP-BIZ-08.
9. Thêm `X-Content-Type-Options: nosniff` cho endpoint xem file: UP-FMT-13.

## 9. Dữ liệu test cần chuẩn bị

Đặt trong `tests/TestData/upload/` (sinh bằng code trong test fixture, không commit file lớn):

- `valid-1200x1800.png`, `valid-small.jpg`, `valid-short.mp4`
- `wrong-size-800x600.png`
- `truncated.png` (PNG hợp lệ cắt mất nửa sau)
- `huge-dimensions.png` (header khai báo kích thước rất lớn, dung lượng nhỏ)
- `html-as.jpg` (nội dung văn bản, đuôi .jpg)
- File ngẫu nhiên N MB: sinh lúc chạy test bằng stream, không lưu sẵn
