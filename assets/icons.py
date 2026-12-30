"""Turns the icon set in src/phone.html into icons.png, a white sheet the PC app tints. Needs Playwright."""
from pathlib import Path
import re
from playwright.sync_api import sync_playwright
HERE = Path(__file__).resolve().parent
page = (HERE.parent / "src/phone.html").read_text(encoding="utf-8")
icons = re.findall(r"(\w+):'(<(?:path|rect|circle)[^']*)'", page[page.index("var ICON={"):page.index("var PICK=")])
html = "<body style='margin:0;background:transparent;width:960px;display:flex;flex-wrap:wrap'>" + "".join(
    f"<svg viewBox='0 0 24 24' width=96 height=96 style='fill:none;stroke:#fff;color:#fff;stroke-width:1.7;stroke-linecap:round;stroke-linejoin:round'>{s}</svg>" for _, s in icons)
with sync_playwright() as p:
    b = p.chromium.launch(); g = b.new_page(viewport={"width": 960, "height": 96 * ((len(icons) + 9) // 10)}); g.set_content(html)
    g.screenshot(path=str(HERE / "icons.png"), omit_background=True)
(HERE / "icons.txt").write_text(" ".join(n for n, _ in icons))
