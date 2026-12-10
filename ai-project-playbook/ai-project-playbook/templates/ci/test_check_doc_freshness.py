#!/usr/bin/env python3
"""Test ca biên cho check_doc_freshness.py. Chạy: python3 -m unittest tools/test_check_doc_freshness.py"""
import datetime as dt
import pathlib
import sys
import tempfile
import unicodedata
import unittest

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
import check_doc_freshness as cdf  # noqa: E402

TODAY = dt.date(2026, 12, 6)
DEFAULT = {
    "AGENTS.md": "mỗi milestone",
    "docs/STATE.md": "hằng tuần / cuối mỗi phiên",
    "docs/MODULE_MAP.md": "hằng tháng",
    "docs/DECISIONS.md": "hằng quý (rà EXC)",
    "docs/ENV_INVENTORY.md": "hằng quý + mỗi lần thêm biến",
    "docs/RUNBOOK.md": "hằng quý + sau mỗi sự cố",
    "docs/RISKS_AND_DEBT.md": "hằng tháng",
    "docs/PROFILE.md": "mỗi milestone hoặc khi scope đổi",
    "docs/GATES_EFFECTIVE.md": "khi PROFILE đổi",
    "docs/TAILORING_LESSONS.md": "hằng quý (G3Q)",
}


def header(date, review):
    return f"# t\n\n> Owner: a · Last verified: {date} · Review: {review} · Source of truth: x\n"


class FreshnessTest(unittest.TestCase):
    def make(self, overrides=None, date="2026-12-01", profile_extra=""):
        d = pathlib.Path(tempfile.mkdtemp())
        for rel, review in DEFAULT.items():
            body = header(date, review)
            if overrides and rel in overrides:
                body = overrides[rel]
            if rel == "docs/PROFILE.md":
                body += profile_extra
            (d / rel).parent.mkdir(parents=True, exist_ok=True)
            (d / rel).write_text(body, encoding="utf-8")
        return d

    def run_check(self, root, **kw):
        lines = []
        code = cdf.check(root, TODAY, out=lines.append, **kw)
        return code, "\n".join(lines)

    def test_all_fresh_passes(self):
        code, _ = self.run_check(self.make())
        self.assertEqual(code, 0)

    def test_hang_quy_variant_is_parsed(self):
        root = self.make({"docs/DECISIONS.md": header("2020-01-01", "hàng quý")})
        code, out = self.run_check(root)
        self.assertEqual(code, 1)
        self.assertIn("STALE", out)

    def test_nfd_text_is_normalized(self):
        nfd = unicodedata.normalize("NFD", header("2020-01-01", "hằng quý"))
        root = self.make({"docs/RUNBOOK.md": nfd})
        code, out = self.run_check(root)
        self.assertEqual(code, 1)

    def test_critical_unparseable_cadence_blocks(self):
        root = self.make({"docs/ENV_INVENTORY.md": header("2026-12-01", "thỉnh thoảng")})
        code, out = self.run_check(root)
        self.assertEqual(code, 1)
        self.assertIn("CADENCE", out)

    def test_invalid_date_no_traceback(self):
        root = self.make({"docs/DECISIONS.md": header("2026-13-01", "hằng quý")})
        code, out = self.run_check(root)
        self.assertEqual(code, 1)
        self.assertIn("NGÀY KHÔNG HỢP LỆ", out)

    def test_noncritical_stale_only_blocks_in_strict(self):
        root = self.make({"docs/STATE.md": header("2026-10-01", "hằng tuần")})
        self.assertEqual(self.run_check(root)[0], 0)
        self.assertEqual(self.run_check(root, strict=True)[0], 1)

    def test_two_weeks(self):
        root = self.make({"docs/MODULE_MAP.md": header("2026-11-15", "2 tuần")})
        code, out = self.run_check(root, strict=True)
        self.assertEqual(code, 1)  # 21 ngày > 14
        self.assertIn(" 14 ", out)

    def test_milestone_days_from_profile_level(self):
        extra = ("\n| Key | Giá trị | Ghi chú |\n|---|---|---|\n| level | L2 | |\n\n"
                 "| Tham số | Key | T-nn | Mặc định L1 | Mặc định L2 | Mặc định L3 | Giá trị | Lý do |\n"
                 "|---|---|---|---|---|---|---|---|\n| Số ngày | doc_milestone_days | T-25 | 90 | 60 | 60 | | |\n")
        root = self.make(profile_extra=extra)
        self.assertEqual(cdf.milestone_days_from_profile(root), 60)

    def test_profile_never_suggests_delete(self):
        root = self.make({"docs/PROFILE.md": header("2025-01-01", "mỗi milestone")})
        code, out = self.run_check(root, strict=True)
        line = [l for l in out.splitlines() if l.startswith("docs/PROFILE.md")][0]
        self.assertIn("không xóa", line)
        self.assertNotIn("→ xóa", line)

    def test_event_driven_ok(self):
        code, out = self.run_check(self.make())
        line = [l for l in out.splitlines() if "GATES_EFFECTIVE" in l][0]
        self.assertIn("sự kiện", line)

    def test_missing_critical_file_blocks(self):
        root = self.make()
        (root / "docs/RUNBOOK.md").unlink()
        self.assertEqual(self.run_check(root)[0], 1)

    def test_specs_included_and_template_skipped(self):
        root = self.make()
        (root / "docs/specs").mkdir()
        (root / "docs/specs/_TEMPLATE.md").write_text("# no header", encoding="utf-8")
        (root / "docs/specs/login.md").write_text(header("2026-12-01", "hằng tháng"), encoding="utf-8")
        code, out = self.run_check(root, strict=True)
        self.assertEqual(code, 0)
        self.assertIn("docs/specs/login.md", out)
        self.assertNotIn("_TEMPLATE", out)


if __name__ == "__main__":
    unittest.main()
