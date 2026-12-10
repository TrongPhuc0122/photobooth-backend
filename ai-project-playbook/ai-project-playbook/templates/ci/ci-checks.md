# Job CI nên có (theo mức)

| Job | Mục đích | Gate / Rule | Mức | Gợi ý cách làm |
|---|---|---|---|---|
| secret-scan (pre-commit) | Không lộ secret từ máy dev | S-SEC-1, G1A-5 | L0 | gitleaks / trufflehog trong pre-commit |
| lint-format | Style thống nhất | R-DEV-3 | L1 | ruff/black, eslint/prettier, gofmt… |
| unit-test | Logic | S-TEST-1 | L1 | framework của stack |
| integration-test | DB thật trong container | S-TEST-1, G1C-1 | L1 | testcontainers, docker compose |
| secret-scan (CI) | Không lộ secret | S-SEC-1, G1A-2 | L1 | gitleaks / trufflehog |
| dependency-scan | Lỗ hổng | S-SEC-9, G1A-2 | L1 | osv-scanner, npm audit, pip-audit, Dependabot |
| migration-check | Migration chạy tiến trên DB trống | R-DEP-8, G1A-8 | L1 | runner của ORM |
| manifest-change-requires-adr | PR **thêm/bỏ dependency trực tiếp** (diff manifest: package.json, pyproject, go.mod…) phải có `ADR-` trong mô tả. Bump phiên bản bởi bot / chỉ đổi lockfile: miễn | R-AI-8, R-SUS-5, G1A-11 | L1 | script so sánh danh sách dependency trực tiếp trước/sau; danger.js |
| test-deletion-guard | Cảnh báo khi file test bị xóa, số test giảm, hoặc thêm `skip`/`xfail`/`.only`; cần nhãn `test-change-approved` | R-AI-3, G1A-13 | L1 | script diff + grep marker |
| docs-touched | Cảnh báo khi `src/` đổi mà docs/README module không đổi | F-4, G1B-13 | L1 | script / danger.js |
| gates-up-to-date | Chạy `generate_gates.py project` rồi `git diff --exit-code` trên GATES_EFFECTIVE + PR template | `16` bước 6 | L1 | script |
| doc-freshness | Tài liệu sống quá hạn: chạy thường (chặn RUNBOOK/DECISIONS/ENV) hằng tuần; `--strict` trong pipeline release | F-5, G1C-9, G2-24, G3M-5 | L1 | `tools/check_doc_freshness.py` |
| protected-paths-check | **Chỉ chế độ solo**: PR chạm đường dẫn bảo vệ (CODEOWNERS) mà không phải PR của bot thì phải có nhãn `reviewed-self` + ghi chú self-review | G1A-9, G1B-12 | L1 (solo) | script đọc CODEOWNERS + nhãn PR |
| module-boundaries | Chặn import sai | R-DEP-6, G1A-3 | L2 | xem T-07 |
| size-limits | File/PR quá giới hạn (bỏ qua file sinh tự động) | R-SUS-1, G1A-10 | L2 | script / danger.js |
| contract-test | API giữa module/client | S-TEST-4 | L2 | Pact, schemathesis |
| concurrency-test | Luồng tiền/kho | S-CON-4, G1C-2 | L2 | test song song tự viết |
| load-test | Ngưỡng profile | S-TEST-6, G1C-3 | L2 (theo milestone) | k6, Locust |
| mutation-test | Sức mạnh test lõi | R-AI-10, G1C-14 | L2 (theo milestone) | Stryker, mutmut, PIT |
| llm-eval | Chất lượng tính năng LLM | S-LLM-4, G1C-13 | L2 (khi đổi prompt/model) | bộ eval riêng |
