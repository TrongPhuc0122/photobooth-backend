# 17 — Hướng dẫn tùy chỉnh theo project (Tầng 2)

> **Dành cho:** người/AI lập hoặc rà `docs/PROFILE.md`.
> **Phạm vi:** mọi mục có dấu ⚙`T-nn` trong playbook. Mục **không** có ⚙ thì áp dụng nguyên văn theo mức `[Lx]`; muốn khác phải có EXC.
> **Tần suất đổi:** khi bài học lặp lại ở ≥ 2 project (`knowledge/tailoring-lessons.md`); ghi `CHANGELOG.md`.

## 0. Năm nguyên tắc tùy chỉnh

1. **Theo bằng chứng.** Giá trị khác mặc định phải có lý do ở PROFILE (cột "Lý do") hoặc ADR.
2. **Có sàn.** Xuống dưới "Sàn" không còn là tùy chỉnh mà là ngoại lệ → EXC có hạn.
3. **Nâng chặt dễ, nới lỏng khó.** Nâng: chỉ ghi PROFILE. Nới so với mặc định của mức: cần lý do + người duyệt.
4. **Có điểm xem lại.** Mỗi lựa chọn kèm tín hiệu khiến phải xem lại.
5. **Không sửa file quy trình chung** (`11`–`14`, `gates.yaml`) cho một project. Khác biệt đi qua PROFILE hoặc EXC; gate áp dụng được **sinh lại** bằng `generate_gates.py`.

## 1. Bảy trường của mỗi mục

**Rule** (bị ảnh hưởng) · **Mặc định** · **Hỏi** (câu hỏi quyết định) · **Chỉnh** (theo loại project) · **Xem lại khi** · **Ghi ở** · **Sàn**

---

## 2. Danh mục

### T-01 · Mức nghiêm ngặt L0–L3
- **Rule:** mọi nhãn `[Lx]`; `01` §4.
- **Mặc định:** kết quả 6 câu Q-L1..Q-L6 (`10` §2), lấy mức cao nhất.
- **Hỏi:** Ai dùng? Dữ liệu của ai, loại gì? Sai thì thiệt hại gì, có đảo ngược được?
- **Chỉnh:** sản phẩm rủi ro thấp có một module rủi ro cao (ví dụ tool nội bộ có module trả lương) → giữ mức project, khai báo module đó là **lõi** ở PROFILE §6 và áp rule của mức cao hơn cho module đó.
- **Xem lại khi:** thêm loại người dùng/dữ liệu, bắt đầu thu tiền, PoC được chọn lên production (G3Q-5).
- **Ghi ở:** PROFILE §2 (`level`).
- **Sàn:** không thấp hơn kết quả 6 câu; chỉ nâng.

### T-02 · Cấu trúc thư mục theo stack
- **Rule:** `02` §1, R-DEP-1.
- **Mặc định:** `src/app`, `src/shared`, `src/modules/<m>/{api,domain,application,infra,ui,tests}`.
- **Hỏi:** Framework có quy ước thư mục bắt buộc? Frontend/backend chung repo?
- **Chỉnh:**
  | Loại | Gợi ý |
  |---|---|
  | Web backend (Django/Rails/Laravel/Nest/Spring) | Ánh xạ module vào app/package của framework; `api/` = service interface + DTO |
  | Frontend SPA | `features/<m>/{api-client, state, components, pages}`; chỉ import `features/<m>/index` |
  | Mobile | `features/<m>/{data, domain, presentation}`; `core/` cho networking, storage |
  | Data pipeline | `pipelines/<m>/{extract, transform, load, tests}`; schema dữ liệu là contract |
  | Monorepo FE + BE | `apps/`, `packages/`; ranh giới module áp trong từng app |
- **Xem lại khi:** đổi framework, tách repo.
- **Ghi ở:** PROFILE §4 + ADR; cập nhật phần "Cấu trúc" trong `AGENTS.md`.
- **Sàn:** R-DEP-1 phần sàn (nghiệp vụ không import trực tiếp I/O, framework) và R-DEP-2..5.

### T-03 · Phong cách kiến trúc
- **Rule:** `02` §1, §8; R-DEP-1.
- **Mặc định:** modular monolith.
- **Hỏi:** Có số liệu cần scale/deploy/cách ly độc lập (`02` §8)?
- **Chỉnh:** script/automation rất nhỏ → một package module hóa đơn giản, được gộp tầng `application` (ADR). Đã có microservice → mỗi service là một modular monolith nhỏ.
- **Xem lại khi:** một module có tải/đội/nhịp deploy khác hẳn.
- **Ghi ở:** ADR.
- **Sàn:** không tách service khi chưa có số liệu; nghiệp vụ không import trực tiếp hạ tầng.

### T-04 · Giới hạn kích thước file / hàm / module / PR
- **Rule:** R-SUS-1, G1A-10, G1B-15.
- **Mặc định:** PROFILE §3 `size_limits`.
- **Hỏi:** Ngôn ngữ dài dòng (Java, Go) hay ngắn gọn (Python)? File sinh tự động có bị tính?
- **Chỉnh:** ngôn ngữ dài dòng +30–50%. Loại trừ file sinh tự động, migration, fixture. Đội mới với codebase → PR nhỏ hơn mặc định.
- **Xem lại khi:** CI cảnh báo lặp lại ở cùng chỗ (giới hạn sai, hoặc module cần tách).
- **Ghi ở:** PROFILE §3 + cấu hình job `size-limits`.
- **Sàn:** phải có giới hạn và được đo (L1 thủ công, L2 tự động).

### T-05 · Thời gian dựng môi trường và tốc độ test
- **Rule:** R-DEV-2, R-DEV-4, G1A-1.
- **Mặc định:** PROFILE §3 `setup_time`, `unit_test_time`.
- **Hỏi:** Có dịch vụ nặng (Elasticsearch, Kafka)? Test nào chậm tự nhiên (e2e, load)?
- **Chỉnh:** dịch vụ nặng → cho phép dài hơn nhưng vẫn **một lệnh**. Test chậm tách job riêng, không tính vào ngưỡng unit.
- **Xem lại khi:** dev bỏ chạy test local vì chậm; người mới mất quá ngưỡng để dựng.
- **Ghi ở:** PROFILE §3.
- **Sàn:** một lệnh dựng môi trường (L1).

### T-06 · Nhất quán dữ liệu xuyên module
- **Rule:** `02` §4, S-CON-1, S-CON-6.
- **Mặc định:** UoW chung cho nhất quán tức thời (L1); outbox cho hiệu ứng phụ (L2).
- **Hỏi:** Luồng nào phải đúng ngay (tiền, kho)? Luồng nào chấp nhận trễ vài giây (mail, thống kê)?
- **Chỉnh:** L1 ít hiệu ứng phụ → gọi đồng bộ sau commit, chấp nhận mất thông báo (ghi ADR). Có broker sẵn → outbox + broker. Đã tách service → saga + bù trừ (ADR).
- **Xem lại khi:** xuất hiện mất/trùng event, dữ liệu lệch giữa module.
- **Ghi ở:** PROFILE §4 + ADR.
- **Sàn:** L1 thao tác nhiều bước trong transaction; L2 không dual write.

### T-07 · Công cụ kiểm tra ranh giới module
- **Rule:** R-DEP-6, G1A-3.
- **Mặc định:** công cụ phổ biến của ngôn ngữ: JS/TS dependency-cruiser hoặc eslint-plugin-boundaries · Python import-linter · Java/Kotlin ArchUnit hoặc Gradle modules · .NET NetArchTest · Go package `internal` + depguard.
- **Hỏi:** Ngôn ngữ có công cụ chín muồi không? CI chạy được không?
- **Chỉnh:** không có công cụ → script kiểm import bằng regex trong CI; monorepo → ranh giới cấp package của build tool.
- **Xem lại khi:** vi phạm lọt qua review; đổi ngôn ngữ/build tool.
- **Ghi ở:** PROFILE §4.
- **Sàn:** L1 kiểm trong review; L2 chạy trong CI và **chặn** merge.

### T-08 · Ngân sách nợ kỹ thuật
- **Rule:** R-SUS-4, R-SUS-9, G3M-6.
- **Mặc định:** PROFILE §3 `debt_budget` (L1 chỉ ghi nhận).
- **Hỏi:** Đang chạy đua ra mắt? Nợ nào có "lãi" cao (bảo mật, dữ liệu)?
- **Chỉnh:** giai đoạn ra mắt được tạm giảm có thời hạn, sau go-live phải bù. Nợ bảo mật/dữ liệu ưu tiên trước tỉ lệ.
- **Xem lại khi:** tốc độ ra tính năng giảm rõ; bug lặp ở cùng module.
- **Ghi ở:** PROFILE §3 (tỉ lệ); `RISKS_AND_DEBT.md` (danh sách + mức đã dùng).
- **Sàn:** L1 nợ được ghi (DEBT-n); L2 ngân sách > 0.

### T-09 · Chế độ đội ngũ (team / solo)
- **Rule:** R-SUS-2, R-SUS-8, G1A-9, G1B-12, G1C-11, G2-25, G3Q-4.
- **Mặc định:** `team`. `solo` chỉ khi **một người** phát triển.
- **Hỏi:** Có ai khác review được code không, kể cả bán thời gian?
- **Chỉnh:** `solo` → bắt buộc cấu hình tài khoản bot + bypass có log (PROFILE §5) và dùng các thay thế trong bảng PROFILE §5. Đội 2 người → `team`, review chéo.
- **Xem lại khi:** thêm người → chuyển `team`, bỏ các thay thế.
- **Ghi ở:** PROFILE §2 (`team_mode`), §5.
- **Sàn:** không tắt branch protection; L3 vẫn cần reviewer bên ngoài cho thay đổi lõi.

### T-10 · Feature flag
- **Rule:** R-EXP-5.
- **Mặc định:** L2 dùng flag cho tính năng chưa chắc chắn; L1 tùy chọn.
- **Hỏi:** Có cần bật/tắt tính năng không cần deploy? Có thử nghiệm theo nhóm người dùng?
- **Chỉnh:** ít người dùng, deploy hiếm → có thể không dùng flag (ADR). Dùng nhiều flag → công cụ quản lý flag, báo cáo flag quá hạn.
- **Xem lại khi:** số flag > ~10, hoặc có flag quá ngày gỡ.
- **Ghi ở:** PROFILE §4.
- **Sàn:** mỗi flag có owner + ngày gỡ; quá hạn thành DEBT-n.

### T-11 · Version API
- **Rule:** R-EXP-3.
- **Mặc định:** không version nếu chỉ frontend của chính mình gọi và deploy cùng nhau; có client ngoài → version.
- **Hỏi:** Có client nào không cập nhật đồng bộ được (mobile, đối tác, tích hợp)?
- **Chỉnh:** mobile/đối tác → version bắt buộc + thời hạn deprecation công bố. Nội bộ deploy cùng → không version nhưng có contract test.
- **Xem lại khi:** xuất hiện client ngoài đầu tiên.
- **Ghi ở:** PROFILE §4 + ADR.
- **Sàn:** API có client ngoài phải có chính sách breaking change.

### T-12 · Lưu trữ, xóa mềm/cứng, ẩn danh hóa
- **Rule:** S-DATA-5, S-SEC-7.
- **Mặc định:** xóa cứng cho dữ liệu không quan trọng; dữ liệu quan trọng quyết định bằng ADR.
- **Hỏi:** Pháp lý/hợp đồng yêu cầu lưu bao lâu? Người dùng có quyền yêu cầu xóa? Có cần khôi phục do xóa nhầm?
- **Chỉnh:** dữ liệu tài chính thường phải lưu lâu → xóa mềm + ẩn danh hóa PII. Dữ liệu cá nhân hết mục đích → xóa/ẩn danh theo lịch.
- **Xem lại khi:** thêm loại dữ liệu, có yêu cầu xóa đầu tiên, luật thay đổi.
- **Ghi ở:** PROFILE §4 + ADR; `docs/data-model.md`.
- **Sàn:** L2 có chính sách lưu trữ viết ra.

### T-13 · Tài nguyên cần cơ chế đồng thời
- **Rule:** S-CON-2, S-CON-3, S-CON-4, G1B-17.
- **Mặc định:** mọi tài nguyên khan hiếm/dùng chung có cơ chế + test đồng thời (L2).
- **Hỏi:** Có kho, số dư, slot, mã giảm giá, số thứ tự, hạn mức nào hai người có thể tranh nhau?
- **Chỉnh:** liệt kê trong PROFILE §4 và spec; mỗi tài nguyên chọn lock / optimistic / update có điều kiện / unique. Tải thấp, ít tranh chấp → optimistic là đủ.
- **Xem lại khi:** phát hiện dữ liệu âm/trùng/lệch (Q-R7).
- **Ghi ở:** PROFILE §4 (danh sách), spec (chi tiết).
- **Sàn:** L1 thao tác nhiều bước trong transaction; L2 luồng tiền/kho có test đồng thời.

### T-14 · Chiến lược kiểm thử
- **Rule:** S-TEST-1, R-AI-9, R-AI-10, G1C-14.
- **Mặc định:** tháp test; PROFILE §3 `mutation_testing`.
- **Hỏi:** Sản phẩm nặng nghiệp vụ, UI hay dữ liệu? Logic lõi ở đâu?
- **Chỉnh:** nghiệp vụ nặng → unit domain + integration DB thật. UI nặng → component test + vài e2e + kiểm tra hình ảnh. Data pipeline → test dữ liệu (schema, null, trùng, đối chiếu tổng). LLM → eval set (T-22). Mutation testing (Stryker, mutmut, PIT…) chỉ chạy module lõi, theo milestone.
- **Xem lại khi:** bug production lọt qua test ở cùng loại lỗi.
- **Ghi ở:** PROFILE §3/§4 + ADR kế hoạch kiểm chứng.
- **Sàn:** logic lõi có test ca biên/ca lỗi; test phải fail khi đưa lỗi vào (R-AI-9).

### T-15 · Load test & mục tiêu hiệu năng
- **Rule:** S-TEST-6, G1C-3, G2-12.
- **Mặc định:** PROFILE §3 `load_factor`, `p95_target`, `error_rate_max`. **L1 không bắt buộc load test.**
- **Hỏi:** Số người dùng đồng thời giờ cao điểm (Q-B2)? Có sự kiện đột biến (khuyến mãi, mở bán, chốt kỳ)?
- **Chỉnh:** có đột biến → hệ số 10× + kịch bản spike. L1 → không load test, nhưng chạy một kịch bản đơn giản "toàn bộ người dùng thao tác cùng lúc" để kiểm pool/timeout (bài học LES-000).
- **Xem lại khi:** tải thực tế (G3M-1) vượt 50% mức đã test.
- **Ghi ở:** PROFILE §3.
- **Sàn:** L2 ít nhất 2× tải kỳ vọng.

### T-16 · SLO, alert, trực sự cố
- **Rule:** S-OBS-4, S-OBS-5, G2-23, G2-25.
- **Mặc định:** PROFILE §3 `slo`, `alert_thresholds`.
- **Hỏi:** Người dùng chịu được ngừng bao lâu? Ai nhận alert ngoài giờ?
- **Chỉnh:** bắt đầu ít alert, gắn với triệu chứng người dùng thấy (lỗi, độ trễ). Sau 30 ngày (G3M) chỉnh theo dữ liệu thật; alert ồn phải sửa hoặc xóa. Solo → alert về điện thoại + giờ hỗ trợ công bố.
- **Xem lại khi:** alert bị bỏ qua thường xuyên, hoặc sự cố không có alert.
- **Ghi ở:** PROFILE §3; RUNBOOK §5.
- **Sàn:** L2 có alert cho service down, tỉ lệ lỗi, đĩa đầy, backup thất bại.

### T-17 · RPO / RTO / backup
- **Rule:** S-OPS-4, G2-8, G2-9, G3M-2.
- **Mặc định:** PROFILE §3 `rpo`, `rto`, `backup_freq`.
- **Hỏi:** Mất bao nhiêu giờ dữ liệu thì không chấp nhận được? Ngừng bao lâu thì kinh doanh thiệt hại?
- **Chỉnh:** RPO < 24h → backup liên tục (WAL/PITR) hoặc DB quản lý có PITR. RTO ngắn → script restore tự động + diễn tập thường xuyên hơn.
- **Xem lại khi:** restore thử vượt RTO; dữ liệu tăng mạnh.
- **Ghi ở:** PROFILE §3; RUNBOOK §2.
- **Sàn:** **tần suất** tùy chỉnh được; **backup tự động + đã restore thử** thì không (`§3`).

### T-18 · Môi trường & chiến lược deploy
- **Rule:** S-OPS-1, S-OPS-3, R-DEPLOY-5.
- **Mặc định:** PROFILE §3 `staging`, `deploy_strategy`.
- **Hỏi:** Ngân sách hạ tầng? Nền tảng có preview environment? Người dùng chịu được cửa sổ bảo trì?
- **Chỉnh:** ngân sách thấp → staging thu nhỏ nhưng **cùng phiên bản và cùng cách deploy**, bật khi cần. PaaS có preview env → thay staging cố định.
- **Xem lại khi:** lỗi chỉ xuất hiện ở prod; số người dùng tăng.
- **Ghi ở:** PROFILE §3/§4.
- **Sàn:** L2 có môi trường trước prod dùng cùng artifact; staging không dùng DB prod.

### T-19 · Tuân thủ pháp lý / ngành
- **Rule:** S-SEC-7, Q-L3, Q-L5, G2-19.
- **Mặc định:** L1: biết dữ liệu cá nhân nào (kể cả của nhân viên) được lưu và ai truy cập; L2: S-SEC-7 đầy đủ; L3: chuyên gia pháp lý.
- **Hỏi:** Người dùng ở đâu? Ngành có quy định riêng? Hợp đồng khách hàng yêu cầu gì?
- **Chỉnh:** xác định quy định áp dụng **tại thời điểm lập profile**. L3 hỏi chuyên gia pháp lý; playbook không thay tư vấn pháp lý.
- **Xem lại khi:** mở thị trường mới, thêm loại dữ liệu, luật thay đổi.
- **Ghi ở:** PROFILE §4 + ADR.
- **Sàn:** L2 có danh sách dữ liệu cá nhân, mục đích, thời hạn lưu, người truy cập.

### T-20 · Độ sâu kiểm thử bảo mật
- **Rule:** S-SEC-12, G1C-6, G1C-7, G2-20.
- **Mặc định:** PROFILE §3 `security_testing`.
- **Hỏi:** Có thanh toán, API công khai, dữ liệu nhạy cảm? Khách hàng yêu cầu pentest?
- **Chỉnh:** L2 thanh toán qua cổng bên thứ ba (không giữ thẻ) → checklist + quét tự động thường đủ. API công khai lớn → thêm DAST định kỳ.
- **Xem lại khi:** sự cố bảo mật, yêu cầu từ khách hàng, thêm bề mặt tấn công.
- **Ghi ở:** PROFILE §3.
- **Sàn:** L1 tick checklist (các rule mục D áp dụng cho mức); L3 đánh giá độc lập.

### T-21 · Thiết bị, trình duyệt, khả năng truy cập
- **Rule:** S-UX-4, S-UX-6, G1C-4, `15`.
- **Mặc định:** PROFILE §3 `ux_targets`.
- **Hỏi:** Người dùng thật dùng thiết bị/trình duyệt nào (Q-B3, analytics)? Hợp đồng có yêu cầu chuẩn a11y?
- **Chỉnh:** lấy từ dữ liệu thật, không đoán. Khu vực công/doanh nghiệp lớn thường yêu cầu chuẩn a11y cụ thể.
- **Xem lại khi:** analytics cho thấy thiết bị mới chiếm tỉ lệ đáng kể; khiếu nại hiển thị.
- **Ghi ở:** PROFILE §3.
- **Sàn:** 1 desktop + 1 mobile (L1).

### T-22 · Tính năng LLM trong sản phẩm
- **Rule:** `03` mục I; G1B-16, G1B-18, G1C-13, G2-30, G2-31, G3Q-6.
- **Mặc định:** tắt; bật bằng `llm_features: yes`.
- **Hỏi:** Model chỉ sinh văn bản cho người đọc, hay được gọi công cụ/hành động? Dữ liệu nào gửi cho nhà cung cấp?
- **Chỉnh:** chỉ sinh văn bản → trọng tâm S-LLM-2, 5, 6. Có gọi công cụ → S-LLM-3 bắt buộc. Ngưỡng eval đặt theo tác vụ, ghi ADR.
- **Xem lại khi:** đổi model/nhà cung cấp, thêm công cụ cho model, chi phí tăng đột biến.
- **Ghi ở:** PROFILE §2 (`llm_features`) + ADR.
- **Sàn:** L1 có S-LLM-1, 2, 5, 6.

### T-23 · Công cụ AI và quyền của agent
- **Rule:** R-AI-2, R-AI-12, R-AI-14, G1A-9, G1A-12.
- **Mặc định:** agent làm việc trong sandbox/dev, không credential prod, CODEOWNERS bảo vệ `src/shared/`, `src/modules/*/api/`, `**/migrations/`, `ops/`, `.github/`, manifest + lockfile, `docs/PROFILE.md`, `docs/GATES_EFFECTIVE.md`.
- **Hỏi:** AI chỉ gợi ý trong IDE hay là agent chạy lệnh, tạo PR? Có truy cập mạng/DB? Dữ liệu nào không được gửi cho công cụ?
- **Chỉnh:** agent tự tạo PR → chạy bằng **tài khoản bot**, không có quyền merge, CODEOWNERS + required review. Solo → thêm bypass có log + `protected-paths-check` (PROFILE §5). Bí mật kinh doanh → công cụ cam kết không huấn luyện trên dữ liệu, hoặc model nội bộ.
- **Xem lại khi:** đổi công cụ AI, cấp thêm quyền cho agent, sự cố do agent.
- **Ghi ở:** PROFILE §4; `.github/CODEOWNERS`; cấu hình công cụ.
- **Sàn:** agent không có credential production (L1); không tắt branch protection.

### T-24 · Chính sách review
- **Rule:** R-AI-7, G1B-12.
- **Mặc định:** PROFILE §3 `review_policy`.
- **Hỏi:** Ai hiểu từng module lõi? Thay đổi nào rủi ro cao (bảo mật, tiền)?
- **Chỉnh:** module lõi/bảo mật → thêm một reviewer (CODEOWNERS). Thay đổi tài liệu/thuần UI → có thể giảm.
- **Xem lại khi:** lỗi lọt qua review; người hiểu module rời đi.
- **Ghi ở:** PROFILE §3 + `.github/CODEOWNERS`.
- **Sàn:** L1 ít nhất một người hiểu code duyệt (solo: PROFILE §5).

### T-25 · Cadence rà tài liệu sống
- **Rule:** F-1, F-5, `05` bảng nguồn sự thật.
- **Mặc định:** cadence trong bảng `05`; "mỗi milestone" = PROFILE §3 `doc_milestone_days`.
- **Hỏi:** Project thay đổi nhanh hay ổn định? Milestone dài bao lâu?
- **Chỉnh:** thay đổi nhanh → rà STATE/AGENTS thường xuyên hơn. Ổn định → giãn MODULE_MAP/ENV_INVENTORY.
- **Xem lại khi:** script freshness báo STALE thường xuyên (cadence quá dày) hoặc tài liệu sai mà không bị phát hiện (quá thưa).
- **Ghi ở:** header từng file + PROFILE §3.
- **Sàn:** RUNBOOK, DECISIONS, ENV_INVENTORY tối thiểu hằng quý và không bao giờ bị xóa vì STALE.

---

## 3. Không được tùy chỉnh (chỉ bỏ qua bằng EXC có hạn)

| Rule | Lý do |
|---|---|
| S-SEC-1, S-SEC-11, R-AI-14 | Lộ secret là sự cố không đảo ngược được |
| R-AI-3 | Sửa test để qua phá ý nghĩa của mọi gate |
| R-AI-4 | Bằng chứng phải từ CI, không từ lời tự báo |
| R-DEP-2..5 và phần sàn của R-DEP-1 | Ranh giới module là điều kiện để AI làm việc an toàn trong phạm vi hẹp |
| S-OPS-4 — **phần "đã restore thử"** | Backup chưa thử = không có backup (tần suất thì tùy chỉnh ở T-17) |
| S-SEC-2 | Kiểm tra quyền ở frontend không phải bảo mật |
| R-PRE-2 | PoC ≠ production — nguyên tắc cốt lõi của bài viết gốc |
| NT-11 | Không thể ủy thác trách nhiệm cho AI |

## 4. Cấu hình gợi ý theo loại project

Điểm khởi đầu để điền nhanh PROFILE; vẫn phải xác nhận với người dùng. Số mục gate lấy từ `generate_gates.py project --dry-run`.

| Loại project | Mức | Điểm chỉnh chính |
|---|---|---|
| PoC / demo | L0 | `18-quick-start.md`; không dữ liệu thật; không go-live |
| Tool nội bộ (chỉ nhân viên dùng, không dữ liệu người ngoài, không dữ liệu nhạy cảm) | L1 | T-15 không load test nhưng chạy kịch bản "cùng lúc"; T-18 không staging; T-09 thường `solo`; T-17 RPO 24h |
| SaaS B2B | L2 | T-11 version API; T-12 lưu trữ theo hợp đồng; T-16 SLO trong hợp đồng; T-20 + DAST |
| Thương mại điện tử | L2 | T-13 kho, mã giảm giá, thanh toán; T-15 spike 10×; T-17 RPO ngắn cho đơn hàng |
| App mobile + backend | L2 | T-02 cấu trúc mobile; T-11 bắt buộc version; T-21 thiết bị thật; trạng thái offline (`15`) |
| Data pipeline / báo cáo | L1–L2 | T-02 cấu trúc pipeline; T-14 test dữ liệu + đối chiếu; T-16 alert job lỗi/trễ; T-12 thời hạn lưu |
| Có tính năng LLM | + T-22 | eval set; giới hạn chi phí; S-LLM-3 nếu model gọi công cụ; S-LLM-7 dữ liệu gửi nhà cung cấp |
| Thanh toán / y tế / tài chính | L3 | T-19 chuyên gia pháp lý; T-20 đánh giá độc lập; T-24 2 reviewer; T-17 PITR |
