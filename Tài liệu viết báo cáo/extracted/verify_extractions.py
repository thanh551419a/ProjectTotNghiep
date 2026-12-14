#!/usr/bin/env python3
"""Validate reference extraction manifests and write VERIFICATION.md."""

import json
import re
from pathlib import Path
from urllib.parse import unquote

import pymupdf
from PIL import Image

ROOT = Path(__file__).resolve().parent
errors = []
warnings = []
section_count = 0
absent_count = 0
page_count = 0
image_count = 0
printed_missing = set()

for manifest_path in sorted(ROOT.glob("*/manifest.json")):
    base = manifest_path.parent
    manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
    source = Path(manifest["source"])
    original = pymupdf.open(source)
    if len(original) != manifest["pdf_page_count"]:
        errors.append(f"{base.name}: source page count changed")
    if len(manifest["sections"]) != 15:
        errors.append(f"{base.name}: expected 15 requested section statuses")
    for key, section in manifest["sections"].items():
        if section["status"] == "absent":
            absent_count += 1
            continue
        section_count += 1
        first, last = section["pdf_page_range"]
        pages = section["pages"]
        page_count += len(pages)
        pdf_file = base / section["pdf"]
        md_file = base / section["markdown"]
        if not pdf_file.is_file() or not md_file.is_file():
            errors.append(f"{base.name}/{key}: missing section PDF or Markdown")
            continue
        subset = pymupdf.open(pdf_file)
        if len(subset) != last - first + 1 or len(pages) != len(subset):
            errors.append(f"{base.name}/{key}: page count mismatch")
        for offset, page in enumerate(pages):
            source_page = first + offset
            if page["pdf_page"] != source_page:
                errors.append(f"{base.name}/{key}: page mapping mismatch")
            if offset < len(subset) and subset[offset].get_text().strip() != original[source_page - 1].get_text().strip():
                errors.append(f"{base.name}/{key}: extracted PDF page {source_page} differs from source text")
            png = base / page["png"]
            if not png.is_file():
                errors.append(f"{base.name}/{key}: missing PNG for page {source_page}")
            else:
                image_count += 1
                with Image.open(png) as image:
                    if image.width < 1500 or image.height < 1500:
                        errors.append(f"{base.name}/{key}: PNG page {source_page} below expected resolution")
            if not page["text_characters"]:
                errors.append(f"{base.name}/{key}: no text on page {source_page}")
            if page["printed_page"] is None:
                printed_missing.add((base.name, source_page))
        markdown = md_file.read_text(encoding="utf-8")
        if "\ufffd" in markdown:
            errors.append(f"{base.name}/{key}: replacement character in Markdown")
        if markdown.count("<!-- Original PDF page ") != len(pages):
            errors.append(f"{base.name}/{key}: missing Markdown page markers")
        for link in re.findall(r"!\[[^]]*\]\(([^)]+)\)", markdown):
            if not (md_file.parent / unquote(link)).is_file():
                errors.append(f"{base.name}/{key}: broken PNG link {link}")

# C5 contains the end of the TOC and start of the figure list on PDF page 9.
toc = (ROOT / "C5/markdown/table_of_contents_p006-009.md").read_text(encoding="utf-8")
figures = (ROOT / "C5/markdown/figures_p009-010.md").read_text(encoding="utf-8")
if "DANH MỤC HÌNH VẼ" in toc or "DANH MỤC HÌNH VẼ" not in figures:
    errors.append("C5: shared TOC/figure page text was not separated at the heading")

lines = ["# Extraction verification", "", f"Reports: 6. Sections extracted: {section_count}. Sections marked absent: {absent_count}.",
         f"Original pages copied and rendered: {page_count}. PNG files checked: {image_count}.",
         "", "## Results", "", f"- Errors: {len(errors)}", f"- Pages without a detectable printed page number: {len(printed_missing)}", ""]
if printed_missing:
    lines += ["## Printed numbers unavailable", "", "These source pages have no reliably detectable standalone printed number:", ""]
    lines += [f"- {code}: PDF page {page}" for code, page in sorted(printed_missing)]
    lines.append("")
if errors:
    lines += ["## Errors", ""] + [f"- {error}" for error in errors] + [""]
(ROOT / "VERIFICATION.md").write_text("\n".join(lines), encoding="utf-8")
print(f"Verified {section_count} sections and {image_count} PNGs; errors={len(errors)}; printed numbers unavailable={len(printed_missing)}")
for error in errors:
    print("ERROR", error)
raise SystemExit(1 if errors else 0)
