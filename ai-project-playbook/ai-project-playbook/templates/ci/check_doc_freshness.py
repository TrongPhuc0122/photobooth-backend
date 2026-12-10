#!/usr/bin/env python3
"""Kiểm tra tài liệu sống quá hạn rà soát (F-1, F-5 trong 05-doc-freshness-policy.md).

Đọc header:  "Last verified: YYYY-MM-DD"  và  "Review: <cadence>"
Cadence nhận diện (không phân biệt hằng/hàng/mỗi): tuần, tháng, quý, năm, "<n> ngày", "<n> tuần", "<n> tháng",
"milestone" (= doc_milestone_days trong docs/PROFILE.md §3, hoặc --milestone-days, mặc định 90).
Không nhận diện được cadence (ví dụ "khi PROFILE đổi") → rà theo sự kiện, không kiểm hạn — trừ file CRITICAL (→ lỗi).

Mã thoát:
  0  không có lỗi chặn
  1  có lỗi chặn: file CRITICAL (RUNBOOK, DECISIONS, ENV_INVENTORY) thiếu / header sai / quá hạn;
     hoặc với --strict: bất kỳ file nào thiếu / header sai / quá hạn.

Dùng:  python3 tools/check_doc_freshness.py [--root .] [--strict] [--today YYYY-MM-DD]
                                            [--milestone-days N] [--include-modules]
"""
import argparse
import datetime as dt
import pathlib
import re
import sys
import unicodedata

REQUIRED = ["AGENTS.md", "docs/STATE.md", "docs/MODULE_MAP.md", "docs/DECISIONS.md",
            "docs/ENV_INVENTORY.md", "docs/RUNBOOK.md", "docs/RISKS_AND_DEBT.md",
            "docs/PROFILE.md", "docs/GATES_EFFECTIVE.md", "docs/TAILORING_LESSONS.md"]
OPTIONAL_GLOBS = ["docs/data-model.md", "docs/authz-matrix.md", "docs/specs/*.md"]
CRITICAL = {"docs/RUNBOOK.md", "docs/DECISIONS.md", "docs/ENV_INVENTORY.md"}
NEVER_DELETE = CRITICAL | {"docs/PROFILE.md", "docs/RISKS_AND_DEBT.md", "AGENTS.md", "docs/TAILORING_LESSONS.md"}

H = r"(?:h[aàằ]ng|m[oỗ]i|every)\s*"
UNITS = [  # (regex, ngày)
    (rf"{H}tu[aầ]n|weekly", 7),
    (rf"{H}th[aá]ng|monthly", 31),
    (rf"{H}qu[yý]|quarterly", 92),
    (rf"{H}n[aă]m|yearly|annual", 366),
]


def nfc(s):
    return unicodedata.normalize("NFC", s)


def milestone_days_from_profile(root):
    p = root / "docs" / "PROFILE.md"
    if not p.exists():
        return None
    text = nfc(p.read_text(encoding="utf-8"))
    level = re.search(r"^\|\s*level\s*\|\s*`?(L[0-3])`?\s*\|", text, re.M)
    row = re.search(r"^\|[^\n]*\|\s*doc_milestone_days\s*\|([^\n]*)$", text, re.M)
    if not row:
        return None
    cells = [c.strip() for c in row.group(1).strip().strip("|").split("|")]
    # cells: T-nn, L1, L2, L3, Giá trị, Lý do
    if len(cells) >= 5 and cells[4].isdigit():
        return int(cells[4])
    lv = level.group(1) if level else "L1"
    col = {"L0": 1, "L1": 1, "L2": 2, "L3": 3}[lv]
    return int(cells[col]) if len(cells) > col and cells[col].isdigit() else None


def cadence_days(text, milestone_days):
    """Trả về số ngày (cadence ngắn nhất được nhắc tới) hoặc None nếu rà theo sự kiện."""
    m = re.search(r"Review:\s*([^·\n]+)", text)
    if not m:
        return None, False
    review = m.group(1).lower()
    found = []
    for n, unit in re.findall(r"(\d+)\s*(ngày|tuần|tháng|days?|weeks?|months?)", review):
        mult = {"ngày": 1, "day": 1, "days": 1, "tuần": 7, "week": 7, "weeks": 7}.get(unit, 31)
        found.append(int(n) * mult)
    for pat, d in UNITS:
        if re.search(pat, review):
            found.append(d)
    if "milestone" in review:
        found.append(milestone_days)
    return (min(found) if found else None), True


def check(root, today, strict=False, milestone_days=None, include_modules=False, out=print):
    root = pathlib.Path(root)
    milestone_days = milestone_days or milestone_days_from_profile(root) or 90
    files = list(REQUIRED)
    for g in OPTIONAL_GLOBS + (["src/modules/*/README.md"] if include_modules else []):
        for p in sorted(root.glob(g)):
            rel = p.relative_to(root).as_posix()
            if not p.name.startswith("_") and rel not in files:
                files.append(rel)
    fail = False
    out(f"{'File':34} {'Last verified':13} {'Cadence':8} Trạng thái   (milestone = {milestone_days} ngày)")

    def report(rel, lv, cd, status, blocking):
        nonlocal fail
        fail = fail or blocking
        out(f"{rel:34} {lv:13} {cd:8} {status}{'  [CHẶN]' if blocking else ''}")

    for rel in files:
        crit = rel in CRITICAL
        p = root / rel
        if not p.exists():
            report(rel, "-", "-", "THIẾU FILE", crit or strict)
            continue
        text = nfc(p.read_text(encoding="utf-8"))[:3000]
        lv_m = re.search(r"Last verified:\s*(\S+)", text)
        cd, has_review = cadence_days(text, milestone_days)
        if not lv_m or not re.fullmatch(r"\d{4}-\d{2}-\d{2}", lv_m.group(1).strip("`·")):
            report(rel, "?", str(cd or "?"), "HEADER THIẾU/SAI 'Last verified: YYYY-MM-DD' (F-1)", crit or strict)
            continue
        try:
            last = dt.date.fromisoformat(lv_m.group(1).strip("`·"))
        except ValueError:
            report(rel, lv_m.group(1), str(cd or "?"), "NGÀY KHÔNG HỢP LỆ", crit or strict)
            continue
        if last > today:
            report(rel, last.isoformat(), str(cd or "?"), "NGÀY Ở TƯƠNG LAI", crit or strict)
            continue
        if cd is None:
            if crit or not has_review:
                report(rel, last.isoformat(), "?", "KHÔNG ĐỌC ĐƯỢC CADENCE 'Review:'", crit or strict)
            else:
                report(rel, last.isoformat(), "sự kiện", "OK (rà theo sự kiện)", False)
            continue
        age = (today - last).days
        if age <= cd:
            report(rel, last.isoformat(), str(cd), "OK", False)
            continue
        if rel in NEVER_DELETE:
            action = "→ leo thang tech owner (không xóa)"
        elif age > 2 * cd:
            action = "→ xóa hoặc giao owner mới"
        else:
            action = ""
        status = ("STALE > 2 chu kỳ " if age > 2 * cd else "STALE ") + action
        report(rel, last.isoformat(), str(cd), status.strip(), crit or strict)
    return 1 if fail else 0


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--root", default=".")
    ap.add_argument("--strict", action="store_true", help="mọi file thiếu/sai/quá hạn đều chặn (dùng cho release)")
    ap.add_argument("--today")
    ap.add_argument("--milestone-days", type=int)
    ap.add_argument("--include-modules", action="store_true", help="kiểm cả src/modules/*/README.md")
    a = ap.parse_args()
    try:
        today = dt.date.fromisoformat(a.today) if a.today else dt.date.today()
    except ValueError:
        sys.exit("--today phải có dạng YYYY-MM-DD")
    sys.exit(check(a.root, today, a.strict, a.milestone_days, a.include_modules))


if __name__ == "__main__":
    main()
