# 02 — Quy tắc cấu trúc project & module (Tầng 1 · Ổn định)

> **Mục tiêu:** development-friendly · expandable · sustainable.
> File này chỉ chứa **quy tắc bất biến**. Những gì thay đổi theo project — tên thư mục theo stack, công cụ, **ngưỡng số** — nằm ở `10-project-profile.md` §3–§4.

## 1. Kiến trúc mặc định: Modular Monolith ⚙`T-02, T-03`

Một service, một DB, nhiều module có ranh giới rõ. Chỉ tách service khi thỏa §8.

```
<repo>/
├─ AGENTS.md                 # Chỉ dẫn cho AI
├─ README.md                 # Chạy local một lệnh
├─ .github/                  # CODEOWNERS, PR template, CI
├─ docs/                     # Tài liệu sống, gates/, specs/ (xem 16-install-and-customize.md)
├─ src/
│  ├─ app/                   # Composition root: nối module, DI, routing. KHÔNG nghiệp vụ
│  ├─ shared/                # Kernel kỹ thuật: config, logging, errors, db/UnitOfWork, auth primitives
│  └─ modules/<module>/
│     ├─ README.md           # Contract của module (§3)
│     ├─ api/                # Phần công khai: DTO, interface service, event. Module khác CHỈ import ở đây
│     ├─ domain/             # Entity, state machine, rule nghiệp vụ. Không I/O, không framework
│     ├─ application/        # Use case, điều phối transaction; định nghĩa PORT (interface repo/adapter)
│     ├─ infra/              # Cài đặt port: repository, adapter ngoài, migrations của module
│     ├─ ui/                 # (nếu có frontend)
│     └─ tests/
├─ tests/                    # Cross-module: contract, integration, e2e, load
├─ tools/                    # Script kiểm tra (freshness, kích thước...)
└─ ops/                      # Docker, CI/CD, IaC, proxy
```

Với stack không theo dạng này (mobile, frontend-only, data pipeline...), giữ **các ranh giới ở §2**, đổi tên thư mục và ghi ADR.

## 2. Quy tắc phụ thuộc (bất khả xâm phạm)

- **R-DEP-1** ⚙`T-02, T-03` `[L1]` Chiều phụ thuộc: `ui → application → domain`. `application` và `domain` **định nghĩa port** (interface); `infra` **cài đặt port** và phụ thuộc vào `application/domain`; `app/` nối dây. `application` và `domain` **không import** `infra`. *Tùy chỉnh được:* tên tầng, gộp tầng `application` cho project rất nhỏ (ADR). *Sàn:* logic nghiệp vụ không import trực tiếp I/O, framework, hạ tầng.
- **R-DEP-2** `[L1]` Module A chỉ import `modules/B/api`.
- **R-DEP-3** `[L1]` Module A không đọc/ghi trực tiếp bảng của module B. Cần dữ liệu → gọi `B/api` hoặc nghe event của B.
- **R-DEP-4** `[L1]` Không phụ thuộc vòng giữa module. Cần → tách module mới hoặc dùng event.
- **R-DEP-5** `[L1]` `shared/` chỉ chứa thành phần kỹ thuật, không có nghiệp vụ.
- **R-DEP-6** ⚙`T-07` `[L2]` R-DEP-1..5 được kiểm tra bằng công cụ trong CI (công cụ chọn ở profile §4).
- **R-DEP-7** `[L1]` **Khóa ngoại chỉ trong nội bộ module.** Tham chiếu sang module khác lưu bằng ID, toàn vẹn được đảm bảo ở tầng application/api.
- **R-DEP-8** `[L1]` Migration nằm theo module nhưng chạy qua **một trình chạy migration duy nhất**, sắp thứ tự toàn cục (timestamp). Không migration nào sửa bảng của module khác.

## 3. Contract của mỗi module `[L1]`

`modules/<name>/README.md` bắt buộc có:
1. Mục đích (1–2 câu) và **ngoài phạm vi**
2. Owner
3. Public API (hàm/endpoint/event) + ví dụ
4. Dữ liệu sở hữu (bảng/collection)
5. Phụ thuộc (module khác, dịch vụ ngoài)
6. State machine (nếu có)
7. Bất biến (invariants)
8. Cách chạy test riêng của module

## 4. Nhất quán dữ liệu xuyên module ⚙`T-06`

Một thao tác nghiệp vụ chạm nhiều module (ví dụ: tạo đơn hàng + trừ tồn kho):

| Cách | Khi nào | Mức |
|---|---|---|
| **Unit of Work chung trong cùng DB**: use case của module khởi tạo mở transaction qua `shared/` UoW, gọi `api/` của module khác trong cùng transaction | Cần nhất quán tức thời (tiền, kho) | `[L1]` |
| **Event + Transactional Outbox**: ghi event vào bảng outbox trong cùng transaction với dữ liệu, worker phát đi sau; consumer idempotent | Hiệu ứng phụ (mail, thông báo, audit, đồng bộ) | `[L2]` |
| Saga / bù trừ | Chỉ khi đã tách service hoặc gọi hệ thống ngoài không có transaction | ADR bắt buộc |

**Đọc / báo cáo xuyên module** (vì R-DEP-3 cấm join chéo bảng):
- Màn hình cần dữ liệu từ vài module → module cần đọc gọi `api/` của từng module rồi ghép (đủ cho hầu hết trường hợp).
- Báo cáo nặng → **read model** do một module báo cáo sở hữu, cập nhật qua event; hoặc module sở hữu dữ liệu công bố **DB view chỉ đọc** như một phần contract (`api/`), có version như API.

- Cấm "dual write" — xem S-CON-6 trong `03`.

## 5. Development-friendly

| Rule | Nội dung | Mức |
|---|---|---|
| R-DEV-1 | Một lệnh dựng môi trường local kèm seed data | L1 |
| R-DEV-2 ⚙`T-05` | Người mới (hoặc máy sạch) chạy được project chỉ nhờ README, trong thời gian ở profile §3 | L1 |
| R-DEV-3 | Format + lint tự động (pre-commit + CI) | L1 |
| R-DEV-4 ⚙`T-05` | Unit test nhanh (ngưỡng ở profile §3); test chậm tách riêng | L1 |
| R-DEV-5 | Contract tường minh: kiểu dữ liệu, schema validation, OpenAPI/tương đương | L1 |
| R-DEV-6 | Cấu hình qua biến môi trường; `.env.example` đầy đủ; không commit `.env` | L0 |
| R-DEV-7 | Log có correlation/request id | L2 |
| R-DEV-8 | Commit nhỏ, mỗi PR một ý, mô tả "vì sao" | L1 |
| R-DEV-9 | Seed/fixture có dữ liệu bẩn, rỗng, rất dài, Unicode — không chỉ dữ liệu đẹp | L1 |
| R-DEV-10 | Môi trường local có thể **giả lập độ trễ** (proxy/toxiproxy/throttle) để lộ lỗi N+1 và race | L2 |

## 6. Expandable

- **R-EXP-1** `[L1]` Tích hợp ngoài (payment, email, storage, LLM...) đi qua port/adapter; đổi nhà cung cấp chỉ sửa `infra/`.
- **R-EXP-2** `[L2]` Hiệu ứng phụ giữa module dùng event (qua outbox, §4).
- **R-EXP-3** ⚙`T-11` `[L2]` API cho client bên ngoài có version; thay đổi breaking qua deprecation có thời hạn.
- **R-EXP-4** `[L1]` Schema thay đổi theo **expand → migrate → contract** để code cũ và mới cùng chạy được. Migration **forward-only**; muốn quay lại thì viết migration bù trừ. Rollback **code** an toàn **cho tới khi chạy bước contract**, với điều kiện code mới không ghi dữ liệu theo dạng code cũ không đọc được; vì vậy bước contract chỉ chạy sau khi bản mới đã ổn định.
- **R-EXP-5** ⚙`T-10` `[L2]` Tính năng chưa chắc chắn đặt sau feature flag. Mỗi flag có owner và **ngày gỡ**; flag quá hạn là nợ kỹ thuật (DEBT-n).
- **R-EXP-6** `[L1]` Không tối ưu sớm, không tách service sớm (§8).
- **R-EXP-7** `[L2]` Danh sách luôn phân trang. Truy vấn nóng có index phù hợp. Phát hiện và loại **N+1 query** (công cụ hoặc test đếm số truy vấn). Mọi gọi ra ngoài có timeout + retry giới hạn.

## 7. Sustainable

- **R-SUS-1** ⚙`T-04` `[L1]` Có **giới hạn mềm** cho kích thước file, hàm, module, PR. Giá trị ở profile §3. Vượt → giải thích trong PR. Kiểm tra tự động trong CI ở `[L2]`.
- **R-SUS-2** ⚙`T-09` `[L2]` Mỗi module có owner. Module lõi cần **bus factor ≥ 2** (chế độ solo: thay bằng tài liệu kiến trúc + bản ghi walkthrough, xem profile §5).
- **R-SUS-3** `[L1]` Quyết định kiến trúc, dependency, ngoại lệ → ADR/EXC trong `DECISIONS.md`.
- **R-SUS-4** `[L1]` Nợ kỹ thuật được ghi (DEBT-n) với lý do và "lãi".
- **R-SUS-9** ⚙`T-08` `[L2]` Dành ngân sách trả nợ cố định mỗi chu kỳ (tỉ lệ ở profile §3).
- **R-SUS-5** `[L1]` **Thêm/bỏ dependency trực tiếp** cần ADR + xác minh theo R-AI-8. Bump phiên bản (bot, nhịp cập nhật) không cần ADR nhưng vẫn qua CI + quét lỗ hổng. Khóa phiên bản (lockfile). Cập nhật và quét lỗ hổng định kỳ.
- **R-SUS-6** `[L1]` Xóa code chết; không comment-out code "phòng khi cần".
- **R-SUS-7** `[L1]` Tài liệu nằm trong repo, đổi cùng PR đổi hành vi (chi tiết ở `05`).
- **R-SUS-8** ⚙`T-09` `[L2]` Hằng quý thử onboarding: người mới, hoặc (chế độ solo) dựng lại từ máy/container sạch chỉ theo docs. Chỗ vấp = việc cần sửa.

## 8. Khi nào được tách service ⚙`T-03`

Chỉ khi có số liệu (ghi ADR): cần scale độc lập rõ rệt; nhịp deploy/đội ngũ khác hẳn; yêu cầu cách ly bảo mật/tuân thủ; **và** ranh giới module đã sạch (R-DEP-1..8 pass trong CI) đủ lâu.
