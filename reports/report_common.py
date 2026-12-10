"""Shared helpers for building the laboratory reports."""
import re
from pathlib import Path

from docx import Document
from docx.enum.table import WD_TABLE_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Cm, Pt, RGBColor

FONT = "Times New Roman"
MONO = "Courier New"

_STATE: dict[int, dict] = {}


def _state(document: Document) -> dict:
    return _STATE.setdefault(id(document), {"section": "", "table": 0, "figure": 0})


def _number(document: Document, kind: str) -> str:
    state = _state(document)
    state[kind] += 1
    prefix = state["section"]
    return f"{prefix}.{state[kind]}" if prefix else str(state[kind])


def new_document() -> Document:
    document = Document()
    section = document.sections[0]
    section.page_width = Cm(21)
    section.page_height = Cm(29.7)
    section.top_margin = Cm(2)
    section.bottom_margin = Cm(2)
    section.left_margin = Cm(3)
    section.right_margin = Cm(1.5)
    section.different_first_page_header_footer = True

    normal = document.styles["Normal"]
    normal.font.name = FONT
    normal.font.size = Pt(14)
    normal.font.color.rgb = RGBColor(0, 0, 0)
    normal.element.rPr.rFonts.set(qn("w:eastAsia"), FONT)
    normal.paragraph_format.line_spacing = 1.5
    normal.paragraph_format.first_line_indent = Cm(1.25)
    normal.paragraph_format.space_after = Pt(0)
    normal.paragraph_format.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY

    for name in ("Heading 1", "Heading 2", "Heading 3"):
        style = document.styles[name]
        style.font.name = FONT
        style.font.size = Pt(14)
        style.font.bold = True
        style.font.color.rgb = RGBColor(0, 0, 0)
        style.element.rPr.rFonts.set(qn("w:eastAsia"), FONT)
        style.paragraph_format.first_line_indent = Cm(0)
        style.paragraph_format.line_spacing = 1.5
        style.paragraph_format.keep_with_next = True
        style.paragraph_format.space_before = Pt(0)
        style.paragraph_format.space_after = Pt(0)

    footer = section.footer
    footer_paragraph = footer.paragraphs[0]
    footer_paragraph.alignment = WD_ALIGN_PARAGRAPH.CENTER
    footer_paragraph.paragraph_format.first_line_indent = Cm(0)
    add_page_number(footer_paragraph)
    _STATE[id(document)] = {"section": "", "table": 0, "figure": 0}
    return document


def add_page_number(paragraph) -> None:
    run = paragraph.add_run()
    run.font.name = FONT
    run.font.size = Pt(14)
    begin = OxmlElement("w:fldChar")
    begin.set(qn("w:fldCharType"), "begin")
    instruction = OxmlElement("w:instrText")
    instruction.set(qn("xml:space"), "preserve")
    instruction.text = "PAGE"
    end = OxmlElement("w:fldChar")
    end.set(qn("w:fldCharType"), "end")
    run._r.append(begin)
    run._r.append(instruction)
    run._r.append(end)


def title_page(document: Document, work_number: str, work_title: str, variant: str) -> None:
    def centered(text: str, size: int = 14, bold: bool = False, space_after: int = 0,
                 space_before: int = 0) -> None:
        paragraph = document.add_paragraph()
        paragraph.alignment = WD_ALIGN_PARAGRAPH.CENTER
        paragraph.paragraph_format.first_line_indent = Cm(0)
        paragraph.paragraph_format.line_spacing = 1.0
        paragraph.paragraph_format.space_before = Pt(space_before)
        paragraph.paragraph_format.space_after = Pt(space_after)
        run = paragraph.add_run(text)
        run.font.name = FONT
        run.font.size = Pt(size)
        run.bold = bold

    def right_block(text: str, size: int = 14) -> None:
        paragraph = document.add_paragraph()
        paragraph.alignment = WD_ALIGN_PARAGRAPH.LEFT
        paragraph.paragraph_format.first_line_indent = Cm(0)
        paragraph.paragraph_format.left_indent = Cm(8.7)
        paragraph.paragraph_format.line_spacing = 1.0
        paragraph.paragraph_format.space_after = Pt(0)
        run = paragraph.add_run(text)
        run.font.name = FONT
        run.font.size = Pt(size)

    centered("Министерство науки и высшего образования Российской Федерации")
    centered("Федеральное государственное автономное образовательное учреждение высшего образования")
    centered("ТОМСКИЙ ГОСУДАРСТВЕННЫЙ УНИВЕРСИТЕТ СИСТЕМ УПРАВЛЕНИЯ И РАДИОЭЛЕКТРОНИКИ (ТУСУР)")
    centered("Кафедра экономической математики, информатики и статистики (ЭМИС)", space_after=42)
    centered(work_title.upper(), bold=True, space_after=24)
    centered(f"Отчет по лабораторной работе № {work_number}", bold=True, space_after=2)
    centered("по дисциплине «Технология программирования»", space_after=2)
    centered(variant, space_after=48)
    right_block("Студент гр. з-33-1")
    right_block("И. В. Невзоров")
    right_block("")
    right_block("Руководитель")
    right_block("Я. В. Костелей")
    right_block("")
    right_block("оценка ______________")
    right_block("дата ______________")
    centered("Томск 2026", space_before=190)

    document.add_page_break()


def heading(document: Document, text: str, level: int = 1, *, new_page: bool = True) -> None:
    paragraph = document.add_heading("", level=level)
    paragraph.paragraph_format.first_line_indent = Cm(0)
    paragraph.paragraph_format.keep_with_next = True
    paragraph.alignment = WD_ALIGN_PARAGRAPH.CENTER

    raw = text.strip()
    if level == 1:
        paragraph.paragraph_format.page_break_before = new_page
        paragraph.paragraph_format.space_before = Pt(0)
        paragraph.paragraph_format.space_after = Pt(21)
        display = raw if raw.lower().startswith("приложение") else raw.upper()
        match = re.match(r"^(\d+)", raw)
        if match:
            state = _state(document)
            state["section"] = match.group(1)
            state["table"] = 0
            state["figure"] = 0
        elif raw.lower().startswith("приложение"):
            state = _state(document)
            state["section"] = raw.split()[-1].upper()
            state["table"] = 0
            state["figure"] = 0
    else:
        paragraph.paragraph_format.space_before = Pt(21)
        paragraph.paragraph_format.space_after = Pt(21)
        display = raw

    run = paragraph.add_run(display)
    run.font.name = FONT
    run.font.size = Pt(14)
    run.bold = True
    run.font.color.rgb = RGBColor(0, 0, 0)


def appendix_heading(document: Document, letter: str, title: str, *,
                     status: str = "справочное") -> None:
    heading(document, f"Приложение {letter}", 1)
    paragraph(document, f"({status})", align=WD_ALIGN_PARAGRAPH.CENTER,
              first_indent=0, size=14, space_after=0)
    paragraph(document, title, align=WD_ALIGN_PARAGRAPH.CENTER,
              first_indent=0, size=14, bold=True, space_after=21)


def paragraph(document: Document, text: str = "", *, bold_lead: str | None = None,
               align=WD_ALIGN_PARAGRAPH.JUSTIFY, first_indent: float = 1.25,
               size: int = 14, space_after: int = 0, bold: bool = False) -> None:
    p = document.add_paragraph()
    p.alignment = align
    p.paragraph_format.first_line_indent = Cm(first_indent)
    p.paragraph_format.line_spacing = 1.5
    p.paragraph_format.space_after = Pt(space_after)
    text = text.replace(" — ", " – ")
    if bold_lead:
        run = p.add_run(bold_lead.replace(" — ", " – "))
        run.bold = True
        run.font.name = FONT
        run.font.size = Pt(size)
    run = p.add_run(text)
    run.bold = bold
    run.font.name = FONT
    run.font.size = Pt(size)


def bullet(document: Document, text: str, *, marker: str = "–") -> None:
    paragraph(document, f"{marker} {text}", first_indent=1.25)


def numbered(document: Document, number: int, text: str) -> None:
    paragraph(document, f"{number}. {text}", first_indent=1.25)


def code(document: Document, text: str, *, size: float = 9.0) -> None:
    p = document.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.LEFT
    p.paragraph_format.first_line_indent = Cm(0)
    p.paragraph_format.left_indent = Cm(0)
    p.paragraph_format.line_spacing = 1.0
    p.paragraph_format.space_before = Pt(3)
    p.paragraph_format.space_after = Pt(9)
    p.paragraph_format.keep_together = False

    p_pr = p._p.get_or_add_pPr()
    shading = OxmlElement("w:shd")
    shading.set(qn("w:val"), "clear")
    shading.set(qn("w:color"), "auto")
    shading.set(qn("w:fill"), "F2F2F2")
    p_pr.append(shading)
    borders = OxmlElement("w:pBdr")
    for edge in ("top", "left", "bottom", "right"):
        border = OxmlElement(f"w:{edge}")
        border.set(qn("w:val"), "single")
        border.set(qn("w:sz"), "4")
        border.set(qn("w:space"), "4")
        border.set(qn("w:color"), "BFBFBF")
        borders.append(border)
    p_pr.append(borders)

    lines = text.rstrip("\n").splitlines() or [""]
    for index, line in enumerate(lines):
        run = p.add_run(line)
        run.font.name = MONO
        run.font.size = Pt(size)
        if index < len(lines) - 1:
            run.add_break()


def figure(document: Document, image: Path, caption: str, *, width_cm: float = 16.0) -> None:
    if not image.is_file():
        raise FileNotFoundError(image)
    p = document.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.first_line_indent = Cm(0)
    p.paragraph_format.line_spacing = 1.0
    p.paragraph_format.space_before = Pt(6)
    p.paragraph_format.space_after = Pt(3)
    p.paragraph_format.keep_with_next = True
    p.add_run().add_picture(str(image), width=Cm(width_cm))

    caption_paragraph = document.add_paragraph()
    caption_paragraph.alignment = WD_ALIGN_PARAGRAPH.CENTER
    caption_paragraph.paragraph_format.first_line_indent = Cm(0)
    caption_paragraph.paragraph_format.line_spacing = 1.0
    caption_paragraph.paragraph_format.space_after = Pt(12)
    run = caption_paragraph.add_run(
        f"Рисунок {_number(document, 'figure')} – {caption.replace(' — ', ' – ')}"
    )
    run.font.name = FONT
    run.font.size = Pt(14)


def table(document: Document, headers: list[str], rows: list[list[str]], *,
          widths: list[float] | None = None, font_size: float = 12,
          caption: str | None = None) -> None:
    if caption:
        caption_paragraph = document.add_paragraph()
        caption_paragraph.alignment = WD_ALIGN_PARAGRAPH.LEFT
        caption_paragraph.paragraph_format.first_line_indent = Cm(0)
        caption_paragraph.paragraph_format.line_spacing = 1.0
        caption_paragraph.paragraph_format.space_before = Pt(6)
        caption_paragraph.paragraph_format.space_after = Pt(3)
        caption_paragraph.paragraph_format.keep_with_next = True
        run = caption_paragraph.add_run(
            f"Таблица {_number(document, 'table')} – {caption.replace(' — ', ' – ')}"
        )
        run.font.name = FONT
        run.font.size = Pt(12)

    table_object = document.add_table(rows=1, cols=len(headers))
    table_object.style = "Table Grid"
    table_object.alignment = WD_TABLE_ALIGNMENT.CENTER
    table_object.autofit = False
    table_object.allow_autofit = False
    _set_fixed_layout(table_object)

    header_cells = table_object.rows[0].cells
    for index, header in enumerate(headers):
        _set_cell(header_cells[index], header, font_size, bold=True, center=True)
    tr_pr = table_object.rows[0]._tr.get_or_add_trPr()
    header_flag = OxmlElement("w:tblHeader")
    header_flag.set(qn("w:val"), "true")
    tr_pr.append(header_flag)
    _set_cant_split(table_object.rows[0])

    for row in rows:
        cells = table_object.add_row().cells
        for index, value in enumerate(row):
            _set_cell(cells[index], str(value), font_size)
        _set_cant_split(table_object.rows[-1])

    if widths:
        for index, width in enumerate(widths):
            table_object.columns[index].width = Cm(width)
        for row in table_object.rows:
            for index, width in enumerate(widths):
                row.cells[index].width = Cm(width)

    for row in table_object.rows[:-1]:
        for cell in row.cells:
            for cell_paragraph in cell.paragraphs:
                cell_paragraph.paragraph_format.keep_with_next = True


def _set_fixed_layout(table_object) -> None:
    tbl_pr = table_object._tbl.tblPr
    layout = OxmlElement("w:tblLayout")
    layout.set(qn("w:type"), "fixed")
    tbl_pr.append(layout)
    margins = OxmlElement("w:tblCellMar")
    for edge in ("top", "left", "bottom", "right"):
        item = OxmlElement(f"w:{edge}")
        item.set(qn("w:w"), "57")
        item.set(qn("w:type"), "dxa")
        margins.append(item)
    tbl_pr.append(margins)


def _set_cant_split(row) -> None:
    tr_pr = row._tr.get_or_add_trPr()
    cant_split = OxmlElement("w:cantSplit")
    tr_pr.append(cant_split)


def _set_cell(cell, text: str, font_size: float, *, bold: bool = False, center: bool = False) -> None:
    cell.text = ""
    p = cell.paragraphs[0]
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER if center else WD_ALIGN_PARAGRAPH.LEFT
    p.paragraph_format.first_line_indent = Cm(0)
    p.paragraph_format.line_spacing = 1.0
    p.paragraph_format.space_after = Pt(0)
    run = p.add_run(text.replace(" — ", " – "))
    run.font.name = FONT
    run.font.size = Pt(font_size)
    run.bold = bold


def page_break(document: Document) -> None:
    document.add_page_break()
