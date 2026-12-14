#!/usr/bin/env python3
"""Convert DOC, DOCX, and PDF files in a directory to traceable UTF-8 Markdown.

Run: py -3.13 convert_documents.py [directory]
Dependencies are installed locally on first use. Source documents are read only.
"""

from __future__ import annotations

import hashlib
import importlib
import json
import re
import shutil
import subprocess
import sys
import tempfile
from collections import Counter
from pathlib import Path
from urllib.parse import quote
from xml.sax.saxutils import escape


DEPENDENCIES = {"docx": "python-docx", "pymupdf": "pymupdf", "pymupdf4llm": "pymupdf4llm"}
for module, package in DEPENDENCIES.items():
    try:
        importlib.import_module(module)
    except ImportError:
        subprocess.check_call([sys.executable, "-m", "pip", "install", "--user", package])

import docx
import pymupdf
import pymupdf4llm
from docx.oxml.ns import qn


VERSION = 3
SUPPORTED = {".doc", ".docx", ".pdf"}


def sha256(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for block in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(block)
    return digest.hexdigest()


def clean(text: str) -> str:
    text = text.replace("\r", "").replace("\xa0", " ")
    text = re.sub(r"[ \t]+", " ", text)
    return text.strip()


def md_cell(text: str) -> str:
    return clean(text).replace("|", "\\|").replace("\n", "<br>")


def asset_name(stem: str, number: int, suffix: str) -> str:
    return f"{stem}_image_{number:04d}{suffix.lower()}"


def write_docx_image(part, image_dir: Path, stem: str, number: int) -> str:
    blob = part.blob
    suffix = Path(part.partname).suffix or ".bin"
    name = asset_name(stem, number, suffix)
    (image_dir / name).write_bytes(blob)
    return name


def paragraph_markdown(paragraph, image_dir: Path, stem: str, image_count: list[int], warnings: list[str]) -> str:
    chunks = []
    for run in paragraph.runs:
        if run.text:
            chunks.append(run.text)
        for blip in run._element.iter(qn("a:blip")):
            rid = blip.get(qn("r:embed"))
            if not rid:
                continue
            try:
                image_count[0] += 1
                name = write_docx_image(paragraph.part.related_parts[rid], image_dir, stem, image_count[0])
                chunks.append(f" ![]({quote(f'assets/{stem}/{name}')}) ")
            except Exception as exc:
                warnings.append(f"Could not extract DOCX image: {exc}")
    text = clean("".join(chunks))
    for math in paragraph._element.iter(qn("m:oMath")):
        # The original OMML is retained verbatim when no lossless local converter exists.
        from lxml import etree
        text += "\n\n```xml\n" + etree.tostring(math, encoding="unicode") + "\n```"
        warnings.append("A Word equation is preserved as original OMML XML; Markdown math was unavailable.")
    if not text:
        return ""
    style = (paragraph.style.name or "").lower()
    toc_match = re.search(r"mucluccap([1-6])", style)
    if toc_match:
        return "#" * int(toc_match.group(1)) + " " + text
    match = re.search(r"(?:heading|tiêu đề|title)\s*(\d+)", style)
    if match:
        return "#" * min(int(match.group(1)), 6) + " " + text
    if style in {"title", "subtitle"}:
        return "# " + text if style == "title" else "## " + text
    bold_runs = [run for run in paragraph.runs if run.text.strip()]
    if bold_runs and all(run.bold for run in bold_runs):
        if re.match(r"^CHƯƠNG\s+\d+", text, re.I):
            return "# " + text
        numbered = re.match(r"^(\d+(?:\.\d+)+)\.?\s+", text)
        if numbered:
            return "#" * min(numbered.group(1).count(".") + 1, 6) + " " + text
        if re.match(r"^[a-zđ]\)\s+", text, re.I):
            return "#### " + text
    if "list bullet" in style or "danh sách dấu" in style:
        return "- " + text
    if "list number" in style or "danh sách số" in style:
        return "1. " + text
    if "code" in style:
        return "```\n" + text + "\n```"
    return text


def table_markdown(table, image_dir: Path, stem: str, image_count: list[int], warnings: list[str]) -> str:
    rows = []
    for row in table.rows:
        cells = []
        for cell in row.cells:
            pieces = [paragraph_markdown(p, image_dir, stem, image_count, warnings) for p in cell.paragraphs]
            cells.append(md_cell("\n".join(x for x in pieces if x)))
        rows.append(cells)
    if not rows:
        return ""
    width = max(map(len, rows))
    rows = [row + [""] * (width - len(row)) for row in rows]
    lines = ["| " + " | ".join(rows[0]) + " |", "| " + " | ".join(["---"] * width) + " |"]
    lines.extend("| " + " | ".join(row) + " |" for row in rows[1:])
    return "\n".join(lines)


def convert_docx(source: Path, image_dir: Path, warnings: list[str]) -> str:
    document = docx.Document(source)
    image_count = [0]
    blocks = []
    for item in document.iter_inner_content():
        if isinstance(item, docx.table.Table):
            block = table_markdown(item, image_dir, source.stem, image_count, warnings)
        else:
            block = paragraph_markdown(item, image_dir, source.stem, image_count, warnings)
        if block:
            blocks.append(block)
    if not blocks:
        warnings.append("No DOCX body content was extracted.")
    return "\n\n".join(blocks) + "\n"


def convert_doc(source: Path, image_dir: Path, warnings: list[str]) -> str:
    soffice = shutil.which("soffice") or shutil.which("libreoffice")
    with tempfile.TemporaryDirectory() as temporary:
        temp = Path(temporary)
        converted = temp / (source.stem + ".docx")
        if soffice:
            process = subprocess.run([soffice, "--headless", "--convert-to", "docx", "--outdir", str(temp), str(source)], capture_output=True, text=True)
            if process.returncode or not converted.exists():
                raise RuntimeError(f"LibreOffice conversion failed: {process.stderr.strip()}")
        elif sys.platform == "win32":
            try:
                import win32com.client
            except ImportError:
                subprocess.check_call([sys.executable, "-m", "pip", "install", "--user", "pywin32"])
                import win32com.client
            word = win32com.client.DispatchEx("Word.Application")
            word.Visible = False
            try:
                document = word.Documents.Open(str(source.resolve()), ReadOnly=True)
                try:
                    document.SaveAs2(str(converted.resolve()), FileFormat=16)
                finally:
                    document.Close(False)
            finally:
                word.Quit()
        else:
            raise RuntimeError("Legacy .doc conversion requires LibreOffice or Microsoft Word.")
        return convert_docx(converted, image_dir, warnings)


def convert_pdf(source: Path, image_dir: Path, warnings: list[str]) -> str:
    document = pymupdf.open(source)
    blocks = []
    extracted_images = {}
    for index, page in enumerate(document):
        page_number = index + 1
        has_text = bool(page.get_text("text").strip())
        try:
            markdown = pymupdf4llm.to_markdown(
                document, pages=[index], write_images=False,
                image_format="png", use_ocr=not has_text, force_ocr=False,
                ocr_language="vie+eng", header=False, footer=False,
                show_progress=False, table_output="html",
            )
            if isinstance(markdown, list):
                markdown = "\n".join(chunk.get("text", "") for chunk in markdown)
            markdown = markdown.strip()
            if not has_text:
                warnings.append(f"PDF page {page_number}: OCR fallback used because normal text extraction was empty.")
            if not markdown:
                warnings.append(f"PDF page {page_number}: no content extracted.")
            image_links = []
            for image in page.get_images(full=True):
                xref = image[0]
                if xref not in extracted_images:
                    try:
                        data = document.extract_image(xref)
                        ext = "." + data["ext"]
                        name = asset_name(source.stem, len(extracted_images) + 1, ext)
                        (image_dir / name).write_bytes(data["image"])
                        extracted_images[xref] = name
                    except Exception as exc:
                        warnings.append(f"PDF page {page_number}: image {xref} extraction failed: {exc}")
                        continue
                image_links.append(f"![]({quote(f'assets/{source.stem}/{extracted_images[xref]}')})")
            if image_links:
                markdown += "\n\n" + "\n\n".join(dict.fromkeys(image_links))
            blocks.append(f"<!-- Source PDF page {page_number} -->\n\n{markdown}")
        except Exception as exc:
            warnings.append(f"PDF page {page_number}: extraction failed: {exc}")
            blocks.append(f"<!-- Source PDF page {page_number}: extraction failed -->")
    return "\n\n".join(blocks) + "\n"


def main() -> int:
    directory = Path(sys.argv[1] if len(sys.argv) > 1 else ".").resolve()
    sources = sorted((p for p in directory.iterdir() if p.is_file() and p.suffix.lower() in SUPPORTED), key=lambda p: p.name.casefold())
    cache_file = directory / ".conversion_hashes.json"
    try:
        cache = json.loads(cache_file.read_text(encoding="utf-8"))
    except (FileNotFoundError, ValueError):
        cache = {}
    updated = {}
    report = []
    for source in sources:
        output = source.with_suffix(".md")
        digest = sha256(source)
        key = source.name
        previous = cache.get(key, {})
        if previous.get("sha256") == digest and previous.get("version") == VERSION and output.exists():
            print(f"SKIP {source.name} (unchanged)")
            updated[key] = previous
            report.append((source, output, "skipped", previous.get("warnings", [])))
            continue
        image_dir = directory / "assets" / source.stem
        image_dir.mkdir(parents=True, exist_ok=True)
        warnings = []
        try:
            if source.suffix.lower() == ".pdf":
                markdown = convert_pdf(source, image_dir, warnings)
            elif source.suffix.lower() == ".docx":
                markdown = convert_docx(source, image_dir, warnings)
            else:
                markdown = convert_doc(source, image_dir, warnings)
            if not markdown.strip():
                raise RuntimeError("No Markdown content was produced")
            output.write_text(markdown, encoding="utf-8")
            updated[key] = {"sha256": digest, "version": VERSION, "warnings": warnings}
            report.append((source, output, "converted", warnings))
            print(f"OK   {source.name} -> {output.name} ({len(markdown):,} characters)")
        except Exception as exc:
            warning = f"Conversion error: {exc}"
            report.append((source, output, "error", [warning]))
            print(f"ERROR {source.name}: {exc}", file=sys.stderr)
    lines = ["# Converted documents", "", "| Source | Markdown | Status |", "| --- | --- | --- |"]
    for source, output, status, _ in report:
        link = f"[{escape(source.name)}]({quote(source.name)})"
        target = f"[{escape(output.name)}]({quote(output.name)})" if output.exists() else "—"
        lines.append(f"| {link} | {target} | {status} |")
    limitations = [(source.name, warning) for source, _, _, warnings in report for warning in warnings]
    if limitations:
        lines += ["", "## Extraction limitations", ""]
        lines += [f"- **{name}:** {warning}" for name, warning in limitations]
    (directory / "INDEX.md").write_text("\n".join(lines) + "\n", encoding="utf-8")
    cache_file.write_text(json.dumps(updated, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"INDEX.md: {len(report)} documents, {len(limitations)} warnings")
    return 1 if any(status == "error" for _, _, status, _ in report) else 0


if __name__ == "__main__":
    raise SystemExit(main())
