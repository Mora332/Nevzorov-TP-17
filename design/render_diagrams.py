"""Render PlantUML sources to PNG through the Kroki service.

Kroki is used because the repository must stay reproducible without a local
Java/PlantUML installation. The theme include is inlined before sending.
"""
from pathlib import Path
import urllib.request

ROOT = Path(__file__).resolve().parent
DIAGRAMS = ROOT / "diagrams"
OUTPUT = DIAGRAMS / "rendered"
THEME = (DIAGRAMS / "theme.iuml").read_text(encoding="utf-8").strip()


def render(source: Path, dpi: int) -> bytes:
    text = source.read_text(encoding="utf-8")
    text = text.replace("!include theme.iuml", THEME)
    text = text.replace("@startuml", f"@startuml\nskinparam dpi {dpi}", 1)
    request = urllib.request.Request(
        "https://kroki.io/plantuml/png",
        data=text.encode("utf-8"),
        headers={
            "Content-Type": "text/plain; charset=utf-8",
            "Accept": "image/png",
            "User-Agent": "Nevzorov-TP-17 diagram renderer",
        },
    )
    with urllib.request.urlopen(request, timeout=120) as response:
        return response.read()


def main() -> None:
    OUTPUT.mkdir(exist_ok=True)
    sources = sorted(path for path in DIAGRAMS.glob("*.puml") if path.name != "theme.iuml")
    for source in sources:
        data = None
        for dpi in (200, 180, 150, 120):
            try:
                data = render(source, dpi)
                break
            except Exception as error:  # noqa: BLE001 - the service reports size limits as HTTP errors
                print(f"{source.name}: dpi {dpi} failed ({error})")
        if data is None:
            raise SystemExit(f"Cannot render {source.name}")
        destination = OUTPUT / (source.stem + ".png")
        destination.write_bytes(data)
        print(f"{destination.relative_to(ROOT)}: {len(data)} bytes")


if __name__ == "__main__":
    main()
