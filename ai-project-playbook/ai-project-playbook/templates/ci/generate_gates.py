#!/usr/bin/env python3
"""Sinh và kiểm tra gate từ gates.yaml (nguồn sự thật duy nhất cho mọi gate).

Ba chế độ:

  check            Kiểm tra gates.yaml: ID trùng, gate không khai báo, rule không tồn tại,
                   mức gate thấp hơn mức rule nó dẫn chiếu (01 §4), placeholder không có trong PROFILE.
      python3 generate_gates.py check --gates gates.yaml --playbook <thư mục playbook>

  render-playbook  (Người bảo trì playbook) Sinh lại bảng gate trong 11–14, giữa các marker
                   <!-- BEGIN GENERATED: <GATE> --> ... <!-- END GENERATED: <GATE> -->
      python3 generate_gates.py render-playbook --gates gates.yaml --playbook <thư mục playbook>

  project          (Mỗi project) Đọc docs/PROFILE.md, lọc gate theo mức / chế độ / LLM, thay ngưỡng, sinh:
                     docs/GATES_EFFECTIVE.md
                     .github/pull_request_template.md
                     docs/gates/_TEMPLATE-<GATE>.md   (khung gate record)
      python3 tools/generate_gates.py project --gates docs/playbook/tier-2-process/gates.yaml --profile docs/PROFILE.md --out .
      Thêm --dry-run để chỉ in tóm tắt.

Cần PyYAML (pip install pyyaml).
"""
import argparse
import pathlib
import re
import sys
import unicodedata

try:
    import yaml
except ImportError:  # pragma: no cover
    sys.exit("Cần PyYAML: pip install pyyaml")

LEVELS = {"L0": 0, "L1": 1, "L2": 2, "L3": 3}
CHECK_LABEL = {"auto": "Tự động", "manual": "Thủ công", "auto+manual": "Tự động + Thủ công"}
GATE_ORDER = ["G0", "G1A", "G1B", "G1C", "G2", "G3H", "G3M", "G3Q"]
PLACEHOLDER = re.compile(r"\{([a-z0-9_]+)\}")


def nfc(s):
    return unicodedata.normalize("NFC", s)


def load_gates(path):
    data = yaml.safe_load(pathlib.Path(path).read_text(encoding="utf-8"))
    return data


# ---------------------------------------------------------------- markdown tables
def md_tables(text):
    """Trả về list các bảng; mỗi bảng = (header_cells, [row_cells...])."""
    tables, cur = [], None
    for line in text.splitlines():
        if line.strip().startswith("|"):
            cells = [c.strip() for c in line.strip().strip("|").split("|")]
            if cur is None:
                cur = [cells, []]
            elif all(re.fullmatch(r":?-{3,}:?", c) for c in cells if c):
                continue
            else:
                cur[1].append(cells)
        else:
            if cur:
                tables.append(tuple(cur))
            cur = None
    if cur:
        tables.append(tuple(cur))
    return tables


def strip_md(s):
    return s.replace("`", "").replace("**", "").strip()


# ---------------------------------------------------------------- profile
def parse_profile(path):
    text = nfc(pathlib.Path(path).read_text(encoding="utf-8"))
    settings, params = {}, {}
    for header, rows in md_tables(text):
        h = [strip_md(x).lower() for x in header]
        if "key" not in h:
            continue
        ki = h.index("key")
        vi = h.index("giá trị") if "giá trị" in h else None
        defaults = {lv: h.index(f"mặc định {lv.lower()}") for lv in ("L1", "L2", "L3") if f"mặc định {lv.lower()}" in h}
        for r in rows:
            if len(r) <= ki:
                continue
            key = strip_md(r[ki])
            if not key:
                continue
            val = strip_md(r[vi]) if vi is not None and vi < len(r) else ""
            if defaults:
                params[key] = {"value": val, **{lv: strip_md(r[i]) for lv, i in defaults.items() if i < len(r)}}
            else:
                settings[key] = val
    level = settings.get("level", "").upper()
    if level not in LEVELS:
        sys.exit(f"PROFILE: khóa 'level' phải là L0..L3 (đang là '{level or 'trống'}') — xem PROFILE §2")
    mode = settings.get("team_mode", "team").lower() or "team"
    if mode not in ("team", "solo"):
        sys.exit(f"PROFILE: 'team_mode' phải là team hoặc solo (đang là '{mode}')")
    llm = settings.get("llm_features", "no").lower() in ("yes", "có", "co", "true", "1")
    lv = re.search(r"Last verified:\s*(\d{4}-\d{2}-\d{2})", text)
    return {"level": level, "mode": mode, "llm": llm, "params": params, "settings": settings,
            "verified": lv.group(1) if lv else "<chưa có Last verified trong PROFILE>"}


def param_value(params, key, level):
    p = params.get(key)
    if not p:
        return None
    if p.get("value"):
        return p["value"]
    lv = level if level in ("L1", "L2", "L3") else "L1"
    v = p.get(lv, "")
    return v if v and v not in ("–", "-") else None


# ---------------------------------------------------------------- rule index (for check)
def rule_index(playbook):
    """Tìm định nghĩa rule và mức của nó trong Tầng 1 và các file quy trình."""
    idx = {}
    files = list((playbook / "tier-1-stable").glob("*.md")) + list((playbook / "tier-2-process").glob("*.md"))
    bold = re.compile(r"\*\*((?:R|S)-[A-Z]+-\d+|F-\d+)\*\*([^\n]*)")
    level_tag = re.compile(r"`\[(L[0-3])\]`")
    for f in files:
        text = nfc(f.read_text(encoding="utf-8"))
        for m in bold.finditer(text):
            lv = level_tag.search(m.group(2))
            idx.setdefault(m.group(1), lv.group(1) if lv else None)
        for header, rows in md_tables(text):
            for r in rows:
                m = re.match(r"(R-DEV-\d+|NT-\d\d)\b", strip_md(r[0]))
                if not m:
                    continue
                rid = m.group(1)
                lv = strip_md(r[-1])
                idx.setdefault(rid, lv if re.fullmatch(r"L[0-3]", lv) else None)
    return idx


def profile_keys(playbook):
    p = playbook / "tier-2-process" / "10-project-profile.md"
    keys = set()
    for header, rows in md_tables(nfc(p.read_text(encoding="utf-8"))):
        h = [strip_md(x).lower() for x in header]
        if "key" in h:
            ki = h.index("key")
            keys |= {strip_md(r[ki]) for r in rows if len(r) > ki and strip_md(r[ki])}
    return keys


def cmd_check(args):
    data = load_gates(args.gates)
    playbook = pathlib.Path(args.playbook)
    idx = rule_index(playbook)
    keys = profile_keys(playbook)
    errors, seen = [], set()
    for it in data["items"]:
        i = it["id"]
        if i in seen:
            errors.append(f"{i}: ID trùng")
        seen.add(i)
        if it["gate"] not in data["gates"] or not i.startswith(it["gate"] + "-"):
            errors.append(f"{i}: gate '{it['gate']}' không khớp/không khai báo")
        if it["level"] not in LEVELS:
            errors.append(f"{i}: mức '{it['level']}' không hợp lệ")
        if it["check"] not in CHECK_LABEL:
            errors.append(f"{i}: check '{it['check']}' không hợp lệ")
        if it["gate"] in ("G2", "G3H", "G3M", "G3Q") and it["level"] == "L0":
            errors.append(f"{i}: L0 không go-live, gate {it['gate']} không được có mục L0")
        max_rule = -1
        for r in it.get("rules", []):
            if r not in idx:
                errors.append(f"{i}: rule '{r}' không được định nghĩa ở Tầng 1/Tầng 2")
            elif idx[r]:
                max_rule = max(max_rule, LEVELS[idx[r]])
        if max_rule > LEVELS.get(it["level"], 9):
            errors.append(f"{i}: mức {it['level']} thấp hơn mức rule dẫn chiếu (L{max_rule}) — tách gate hoặc nâng mức")
        for k in PLACEHOLDER.findall(it["title"]):
            if k not in keys:
                errors.append(f"{i}: placeholder '{{{k}}}' không có trong PROFILE (§3 cột Key)")
    for e in errors:
        print("LỖI", e)
    counts = {g: sum(1 for x in data["items"] if x["gate"] == g) for g in GATE_ORDER}
    print(f"{len(data['items'])} mục gate {counts}; {len(errors)} lỗi")
    return 1 if errors else 0


# ---------------------------------------------------------------- rendering
def fmt_title(it, params=None, level=None):
    t = it["title"]
    if params is None:
        return PLACEHOLDER.sub(lambda m: f"‹{m.group(1)}›", t)

    def sub(m):
        v = param_value(params, m.group(1), level)
        return v if v else f"‹{m.group(1)}: CHƯA ĐIỀN›"
    return PLACEHOLDER.sub(sub, t)


def notes_of(it, solo=None):
    parts = []
    if it.get("when"):
        parts.append(f"Chỉ khi: {it['when']}")
    if it.get("llm_only"):
        parts.append("Chỉ khi có tính năng LLM")
    if it.get("note"):
        parts.append(it["note"])
    if it.get("solo_alt") and solo is not False:
        parts.append(it["solo_alt"])
    return "; ".join(parts)


def esc(s):
    return s.replace("|", "\\|")


def render_playbook_table(items):
    out = ["| ID | Điều kiện | Rule | Mức | Kiểm tra | Bằng chứng | Ghi chú |", "|---|---|---|---|---|---|---|"]
    group = None
    for it in items:
        if it.get("group") and it["group"] != group:
            group = it["group"]
            out.append(f"| **{group}** |||||||")
        out.append("| {} | {} | {} | {} | {} | {} | {} |".format(
            it["id"], esc(fmt_title(it)), ", ".join(it.get("rules", [])) or "—", it["level"],
            CHECK_LABEL[it["check"]], esc(it.get("evidence", "")) or "—", esc(notes_of(it)) or ""))
    return "\n".join(out)


def cmd_render_playbook(args):
    data = load_gates(args.gates)
    playbook = pathlib.Path(args.playbook)
    by_doc = {}
    for g in GATE_ORDER:
        by_doc.setdefault(data["gates"][g]["doc"], []).append(g)
    changed = 0
    for doc, gates in by_doc.items():
        p = playbook / doc
        text = p.read_text(encoding="utf-8")
        for g in gates:
            items = [x for x in data["items"] if x["gate"] == g]
            block = f"<!-- BEGIN GENERATED: {g} — sửa ở gates.yaml, không sửa tay -->\n{render_playbook_table(items)}\n<!-- END GENERATED: {g} -->"
            pat = re.compile(rf"<!-- BEGIN GENERATED: {g}\b.*?<!-- END GENERATED: {g} -->", re.S)
            if not pat.search(text):
                sys.exit(f"{doc}: thiếu marker cho {g}")
            text = pat.sub(lambda _: block, text)
        if text != p.read_text(encoding="utf-8"):
            p.write_text(text, encoding="utf-8")
            changed += 1
    print(f"Đã cập nhật {changed} file")
    return 0


def effective(data, prof):
    lv = LEVELS[prof["level"]]
    out = []
    for it in data["items"]:
        if LEVELS[it["level"]] > lv:
            continue
        if it.get("llm_only") and not prof["llm"]:
            continue
        out.append(it)
    return out


def cmd_project(args):
    data = load_gates(args.gates)
    prof = parse_profile(args.profile)
    items = effective(data, prof)
    solo = prof["mode"] == "solo"
    # Không dùng ngày chạy script: output phải tất định để job CI gates-up-to-date so diff được.
    today = prof["verified"]
    missing = sorted({k for it in items for k in PLACEHOLDER.findall(it["title"]) if not param_value(prof["params"], k, prof["level"])})

    # summary
    summary = []
    for g in GATE_ORDER:
        gi = [x for x in items if x["gate"] == g]
        if gi:
            summary.append((g, len(gi), sum("manual" in x["check"] for x in gi), sum(x["check"] == "auto" for x in gi)))
    print(f"Mức {prof['level']} · {prof['mode']} · LLM: {'có' if prof['llm'] else 'không'} → {len(items)} mục gate")
    for g, n, m, a in summary:
        print(f"  {g:4} {n:3} mục  (thủ công/cả hai: {m}, chỉ tự động: {a})")
    if missing:
        print("CHƯA ĐIỀN ngưỡng:", ", ".join(missing))
    if args.dry_run:
        return 0

    out = pathlib.Path(args.out)
    # GATES_EFFECTIVE.md
    lines = [
        "# GATES_EFFECTIVE.md — Gate áp dụng cho project này",
        "",
        f"> Owner: <tech owner> · Last verified: {today} · Review: khi PROFILE đổi · Source of truth: SINH TỰ ĐỘNG từ `docs/PROFILE.md` + `docs/playbook/tier-2-process/gates.yaml`",
        "> **Không sửa tay.** Muốn khác → sửa PROFILE hoặc tạo EXC trong `docs/DECISIONS.md`, rồi chạy lại `tools/generate_gates.py project`.",
        "",
        f"- Playbook/gates version: `{data.get('version')}` · Mức: `{prof['level']}` · Chế độ: `{prof['mode']}` · Tính năng LLM: `{'có' if prof['llm'] else 'không'}` · Sinh từ PROFILE ngày: {today}",
        "- Ngoại lệ đang hiệu lực: xem `docs/DECISIONS.md` (EXC). Mục bị EXC ghi `EXC-n` vào cột Trạng thái của gate record.",
        "",
        "| Gate | Số mục | Có phần thủ công | Chỉ tự động |",
        "|---|---|---|---|",
        *[f"| {g} | {n} | {m} | {a} |" for g, n, m, a in summary],
    ]
    if missing:
        lines += ["", f"> ⚠ Ngưỡng chưa điền trong PROFILE §3: {', '.join(missing)}"]
    for g in GATE_ORDER:
        gi = [x for x in items if x["gate"] == g]
        if not gi:
            continue
        meta = data["gates"][g]
        lines += ["", f"## {g} — {meta['name']}", f"Bằng chứng lưu ở: `{meta['record']}`", "",
                  "| ID | Điều kiện | Rule | Kiểm tra | Bằng chứng | Ghi chú |", "|---|---|---|---|---|---|"]
        for it in gi:
            note = notes_of(it, solo=solo)
            lines.append("| {} | {} | {} | {} | {} | {} |".format(
                it["id"], esc(fmt_title(it, prof["params"], prof["level"])), ", ".join(it.get("rules", [])) or "—",
                CHECK_LABEL[it["check"]], esc(it.get("evidence", "")) or "—", esc(note)))
    (out / "docs").mkdir(parents=True, exist_ok=True)
    (out / "docs" / "GATES_EFFECTIVE.md").write_text("\n".join(lines) + "\n", encoding="utf-8")

    # PR template
    g1b = [x for x in items if x["gate"] == "G1B"]
    auto = [x["id"] for x in g1b if x["check"] == "auto" and not (solo and x.get("solo_alt"))]
    manual = [x for x in g1b if x.get("pr_template") or (solo and x.get("solo_alt"))]
    pr = [
        f"<!-- SINH TỰ ĐỘNG bởi tools/generate_gates.py (PROFILE {today}, mức {prof['level']}, {prof['mode']}). Không sửa tay. -->",
        f"<!-- Mục chỉ kiểm tự động (CI / CODEOWNERS / branch protection), không cần tick: {', '.join(auto) or 'không có'} -->",
        "## Thay đổi gì & vì sao",
        "Spec: `docs/specs/...` · Module: `...`",
        "",
        "## Bằng chứng",
        "- Link CI:",
        "- Lệnh test đã chạy ở local:",
        "- Test mới/đổi chứng minh được gì (có fail khi chưa có code không?):",
        "",
        "## Checklist",
        "<!-- Mục có '(chỉ khi …)' mà không liên quan tới PR này: xóa dòng hoặc ghi N/A. -->",
    ]
    for it in manual:
        text = fmt_title(it, prof["params"], prof["level"])
        if solo and it.get("solo_alt") and it["check"] == "auto":
            text = it["solo_alt"]
        rules = f" ({', '.join(it['rules'])})" if it.get("rules") else ""
        when = f" _(chỉ khi {it['when']})_" if it.get("when") else ""
        pr.append(f"- [ ] **{it['id']}**{when} {text}{rules}")
    pr += ["", "## Giả định / ca chưa xử lý / rủi ro còn lại", "",
           "## Dependency trực tiếp thêm/bỏ (nếu có): ADR-___ · đã xác minh package có thật, đúng tên, được bảo trì (R-AI-8)"]
    (out / ".github").mkdir(parents=True, exist_ok=True)
    (out / ".github" / "pull_request_template.md").write_text("\n".join(pr) + "\n", encoding="utf-8")

    # gate record skeletons
    (out / "docs" / "gates").mkdir(parents=True, exist_ok=True)
    for g in GATE_ORDER:
        if g == "G1B":
            continue
        gi = [x for x in items if x["gate"] == g]
        if not gi:
            continue
        rec = [f"# Gate record: {g} — <YYYY-MM-DD>", "",
               f"- Project · Mức `{prof['level']}` · Playbook `{data.get('version')}` · Commit/Release: `<sha/tag>`",
               "- Người chạy gate · Người phê duyệt", "",
               "| ID | Điều kiện | Trạng thái (Pass / Fail / N/A / EXC-n) | Bằng chứng (link, file, số đo) | Ghi chú |",
               "|---|---|---|---|---|"]
        for it in gi:
            rec.append(f"| {it['id']} | {esc(fmt_title(it, prof['params'], prof['level']))} |  | {esc(it.get('evidence', ''))} |  |")
        rec += ["", "## Kết luận", "- [ ] **Pass**  - [ ] **Fail** — mục chặn: …", "- Hành động tiếp theo (người, hạn):", "",
                "Phê duyệt: `<tên>` — `<YYYY-MM-DD>`"]
        (out / "docs" / "gates" / f"_TEMPLATE-{g}.md").write_text("\n".join(rec) + "\n", encoding="utf-8")
    print(f"Đã ghi docs/GATES_EFFECTIVE.md, .github/pull_request_template.md, docs/gates/_TEMPLATE-*.md vào {out.resolve()}")
    return 0


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = ap.add_subparsers(dest="cmd", required=True)
    c = sub.add_parser("check"); c.add_argument("--gates", required=True); c.add_argument("--playbook", required=True)
    r = sub.add_parser("render-playbook"); r.add_argument("--gates", required=True); r.add_argument("--playbook", required=True)
    p = sub.add_parser("project"); p.add_argument("--gates", required=True); p.add_argument("--profile", required=True)
    p.add_argument("--out", default="."); p.add_argument("--dry-run", action="store_true")
    a = ap.parse_args()
    sys.exit({"check": cmd_check, "render-playbook": cmd_render_playbook, "project": cmd_project}[a.cmd](a))


if __name__ == "__main__":
    main()
