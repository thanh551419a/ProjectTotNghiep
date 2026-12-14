#!/usr/bin/env python3
"""Extract front matter and Chapter 1 from reference PDFs using heading evidence."""

from __future__ import annotations

import hashlib
import json
import os
import re
import sys
import unicodedata
from pathlib import Path
from urllib.parse import quote

for module, package in (("pymupdf", "pymupdf"), ("pymupdf4llm", "pymupdf4llm")):
    try:
        __import__(module)
    except ImportError:
        import subprocess
        subprocess.check_call([sys.executable, "-m", "pip", "install", "--user", package])

import pymupdf
import pymupdf4llm


ROOT = Path(__file__).resolve().parent.parent
REFERENCES = ROOT / "references"
OUT = ROOT / "extracted"
DPI = 200
SECTIONS = [
    ("outer_cover", "Outer cover"),
    ("inner_cover", "Inner cover"),
    ("supervisor_assessment", "Supervisor assessment"),
    ("reviewer_assessment", "Reviewer assessment"),
    ("declaration", "Declaration of originality"),
    ("team_contribution", "Team contribution and task allocation"),
    ("abstract", "Abstract"),
    ("acknowledgements", "Acknowledgements"),
    ("preface", "Preface"),
    ("introduction", "Introduction"),
    ("table_of_contents", "Table of contents"),
    ("abbreviations", "List of abbreviations"),
    ("figures", "List of figures"),
    ("tables", "List of tables"),
    ("chapter_1", "Complete Chapter 1"),
]
LABELS = dict(SECTIONS)


def compact(value: str) -> str:
    value = unicodedata.normalize("NFD", value).replace("Đ", "D").replace("đ", "d")
    return "".join(ch for ch in value.upper() if ch.isalnum() and not unicodedata.combining(ch))


def page_lines(page) -> list[dict]:
    result = []
    for block in page.get_text("dict")["blocks"]:
        if "lines" not in block:
            continue
        for line in block["lines"]:
            text = "".join(span["text"] for span in line["spans"]).strip()
            if text:
                result.append({"text": text, "bbox": line["bbox"]})
    return sorted(result, key=lambda item: (round(item["bbox"][1], 1), item["bbox"][0]))


def classify(line: str) -> str | None:
    if line.count(".") > 4 or len(line) > 110:
        return None
    value = compact(line)
    if value.startswith(("NHANXETCUAGIANGVIENHUONGDAN", "COMMENTSFROMTHEACADEMICSUPERVISOR")):
        return "supervisor_assessment"
    if value.startswith(("NHANXETCUAGIANGVIENPHANBIEN", "NHANXETCUAHOIDONGPHANBIEN", "COMMENTSFROMTHEREVIEWINGLECTURER")):
        return "reviewer_assessment"
    if value.startswith(("LOICAMDOAN", "CAMDOAN", "DECLARATIONOFORIGINALITY")):
        return "declaration"
    if value.startswith(("PHANCONGCONGVIEC", "PHANCHIACONGVIEC", "TASKALLOCATION", "TEAMCONTRIBUTION")):
        return "team_contribution"
    if value.startswith(("TOMTAT", "ABSTRACT")) and len(value) < 45:
        return "abstract"
    if value.startswith(("LOICAMON", "ACKNOWLEDGEMENTS", "ACKNOWLEDGMENTS")):
        return "acknowledgements"
    if value.startswith(("DANHMUC", "LISTOF", "TABLEOF")):
        if "VIETTAT" in value or "ABBREVIATION" in value or "KYHIEU" in value:
            return "abbreviations"
        if "HINH" in value or "FIGURE" in value or "DIAGRAM" in value:
            return "figures"
        if "BANG" in value or "TABLE" in value:
            return "tables"
    if value in {"MUCLUC", "CONTENTS", "TABLEOFCONTENTS"}:
        return "table_of_contents"
    if value.startswith(("LOIMODAU", "PREFACE", "FOREWORD")):
        return "preface"
    if value in {"MODAU", "INTRODUCTION"}:
        return "introduction"
    if re.match(r"^\s*(?:CHƯƠNG|CHUONG|CHAPTER)\s*2(?:[.:]|$)", line, re.I) and len(line) < 85:
        return "chapter_2_boundary"
    if re.match(r"^\s*(?:CHƯƠNG|CHUONG|CHAPTER)\s*1(?:[.:]|$)", line, re.I) and len(line) < 85:
        return "chapter_1"
    return None


def printed_number(page) -> str | None:
    lines = page_lines(page)
    if not lines:
        return None
    height = page.rect.height
    for item in sorted(lines, key=lambda x: min(x["bbox"][1], height - x["bbox"][3])):
        value = item["text"].strip()
        if re.fullmatch(r"(?:\d{1,3}|[ivxlcdm]{1,8})", value, re.I) and (item["bbox"][1] < height * .16 or item["bbox"][3] > height * .84):
            return value
    return None


def find_boundaries(doc) -> tuple[dict, list[str]]:
    starts = {}
    notes = []
    # Covers are the consecutive opening pages that identify the thesis and authors.
    cover_count = 0
    for page in doc[:min(3, len(doc))]:
        lines = page_lines(page)
        heading = compact(" ".join(x["text"] for x in lines[:4]))
        beginning = compact(page.get_text()[:900])
        if ("HOCVIEN" in heading or "POSTSANDTELECOMMUNICATIONS" in heading) and ("DETAI" in beginning or "TOPIC" in beginning):
            cover_count += 1
        else:
            break
    if cover_count:
        starts["outer_cover"] = {"page": 0, "y": 0.0, "heading": "Opening thesis cover"}
    if cover_count > 1:
        starts["inner_cover"] = {"page": 1, "y": 0.0, "heading": "Second thesis cover"}
    # Only front matter and the first chapter matter. TOC entries are excluded by
    # dotted leaders and by the following line when the title is split from dots.
    for index in range(min(len(doc), 65)):
        lines = page_lines(doc[index])
        toc_page = any(classify(x["text"]) == "table_of_contents" for x in lines[:3])
        for position, item in enumerate(lines):
            kind = classify(item["text"])
            if not kind or kind in starts:
                continue
            if toc_page and kind != "table_of_contents":
                continue
            following = lines[position + 1]["text"] if position + 1 < len(lines) else ""
            if kind in {"abbreviations", "figures", "tables", "chapter_1", "chapter_2_boundary", "introduction", "preface"} and following.lstrip().startswith(("...", ". . .")):
                continue
            # A page running header can share a name with the body heading. It
            # gives the correct start page, while the lower body heading is used
            # when available to split a page shared by two sections.
            starts[kind] = {"page": index, "y": float(item["bbox"][1]), "heading": item["text"]}
    if "preface" in starts and "introduction" in starts and starts["preface"]["page"] == starts["introduction"]["page"]:
        starts.pop("introduction")
    if "chapter_1" not in starts:
        notes.append("Chapter 1 heading was not detected.")
    if "chapter_2_boundary" not in starts and "chapter_1" in starts:
        notes.append("Chapter 2 boundary was not detected; Chapter 1 may extend to the end of the PDF.")
    return starts, notes


def sections_with_ranges(doc, starts: dict) -> dict:
    sequence = sorted(((v["page"], v["y"], k) for k, v in starts.items()), key=lambda x: (x[0], x[1]))
    result = {}
    for position, (page, y, kind) in enumerate(sequence):
        if kind == "chapter_2_boundary":
            continue
        next_item = sequence[position + 1] if position + 1 < len(sequence) else None
        if kind == "outer_cover":
            end = 0
        elif kind == "inner_cover":
            end = 1
        elif next_item:
            shared_next = next_item[1] > doc[next_item[0]].rect.height * .25
            end = next_item[0] if next_item[0] == page or shared_next else next_item[0] - 1
        else:
            end = len(doc) - 1
        # A section starts and ends on full source pages; same-page sections
        # overlap in PDF/PNG output and are clipped in Markdown output.
        result[kind] = {"start": page, "end": end, "start_y": y,
                        "end_y": next_item[1] if next_item and next_item[0] == end else None,
                        "heading": starts[kind]["heading"]}
    return result


def section_page_markdown(doc, page_index: int, top: float | None, bottom: float | None) -> str:
    page = doc[page_index]
    if top is not None or bottom is not None:
        clip = pymupdf.Rect(0, max(0, (top or 0) - 1), page.rect.width, min(page.rect.height, bottom or page.rect.height))
        text = page.get_text("text", clip=clip, sort=True).strip()
        return text.replace("\n\n\n", "\n\n")
    markdown = pymupdf4llm.to_markdown(doc, pages=[page_index], use_ocr=not bool(page.get_text().strip()), write_images=False,
                                       header=False, footer=False, table_output="html", show_progress=False).strip()
    if "\ufffd" in markdown:
        # Some decorative PDF fonts map through the Markdown engine as U+FFFD.
        # The raw PDF text layer preserves the original Unicode glyphs.
        return page.get_text("text", sort=True).replace("\x00", "").strip()
    return markdown


def process(source: Path) -> dict:
    code = source.name.split("_", 1)[0]
    target = OUT / code
    target.mkdir(parents=True, exist_ok=True)
    doc = pymupdf.open(source)
    starts, notes = find_boundaries(doc)
    ranges = sections_with_ranges(doc, starts)
    manifest = {"source": str(source.resolve()), "source_sha256": hashlib.sha256(source.read_bytes()).hexdigest(),
                "pdf_page_count": len(doc), "render_dpi": DPI, "sections": {}, "notes": notes}
    for kind, label in SECTIONS:
        if kind not in ranges:
            manifest["sections"][kind] = {"label": label, "status": "absent"}
            continue
        item = ranges[kind]
        first, last = item["start"], item["end"]
        name = f"{kind}_p{first + 1:03d}-{last + 1:03d}"
        pdf_path = target / "sections" / f"{name}.pdf"
        md_path = target / "markdown" / f"{name}.md"
        image_dir = target / "images" / name
        pdf_path.parent.mkdir(exist_ok=True)
        md_path.parent.mkdir(exist_ok=True)
        image_dir.mkdir(parents=True, exist_ok=True)
        extracted = pymupdf.open()
        extracted.insert_pdf(doc, from_page=first, to_page=last)
        extracted.save(pdf_path)
        extracted.close()
        pages = []
        markdown = [f"# {label}", "", f"Source: `{source.name}`; original PDF pages {first + 1}–{last + 1}.", ""]
        for index in range(first, last + 1):
            png = image_dir / f"page_{index + 1:03d}.png"
            doc[index].get_pixmap(dpi=DPI, alpha=False).save(png)
            top = item["start_y"] if index == first and any(v["end"] == first and k != kind for k, v in ranges.items()) else None
            bottom = item["end_y"] if index == last else None
            content = section_page_markdown(doc, index, top, bottom)
            printed = printed_number(doc[index])
            pages.append({"pdf_page": index + 1, "printed_page": printed, "png": str(png.relative_to(target)).replace("\\", "/"), "text_characters": len(content)})
            markdown += [f"<!-- Original PDF page {index + 1}; printed page {printed or 'not detected'} -->", "",
                         f"![Original page {index + 1}]({quote(os.path.relpath(png, md_path.parent).replace(chr(92), '/'))})", "", content, ""]
        md_path.write_text("\n".join(markdown).rstrip() + "\n", encoding="utf-8")
        manifest["sections"][kind] = {"label": label, "status": "extracted", "heading_evidence": item["heading"],
                                       "pdf_page_range": [first + 1, last + 1],
                                       "printed_page_range": [pages[0]["printed_page"], pages[-1]["printed_page"]],
                                       "pdf": str(pdf_path.relative_to(target)).replace("\\", "/"),
                                       "markdown": str(md_path.relative_to(target)).replace("\\", "/"), "pages": pages}
        print(f"  {kind}: {first + 1}-{last + 1}", flush=True)
    (target / "manifest.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    return {"code": code, "source": source.name, "manifest": manifest}


def main() -> int:
    OUT.mkdir(parents=True, exist_ok=True)
    sources = sorted(REFERENCES.glob("*.pdf"))
    reports = []
    for source in sources:
        print(f"Processing {source.name}", flush=True)
        reports.append(process(source))
    lines = ["# Thesis reference extraction", "", f"Source PDFs: {len(sources)}. Extracted sections contain source pages, UTF-8 Markdown, and {DPI} DPI PNGs.", ""]
    for report in reports:
        code = report["code"]
        lines += [f"## {code}: {report['source']}", "", f"[Manifest]({code}/manifest.json)", "", "| Section | Status | Original PDF pages | Printed pages |", "| --- | --- | --- | --- |"]
        for kind, label in SECTIONS:
            section = report["manifest"]["sections"][kind]
            if section["status"] == "absent":
                lines.append(f"| {label} | absent | — | — |")
            else:
                first, last = section["pdf_page_range"]
                printed = "–".join(x or "?" for x in section["printed_page_range"])
                link = f"{code}/{section['markdown']}"
                lines.append(f"| [{label}]({quote(link)}) | extracted | {first}–{last} | {printed} |")
        lines.append("")
    (OUT / "REFERENCE_INDEX.md").write_text("\n".join(lines), encoding="utf-8")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
