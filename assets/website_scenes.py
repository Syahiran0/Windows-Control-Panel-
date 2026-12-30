"""Draws the website's device pictures: real app screens inside plain, original device frames. Needs Playwright and Pillow.
Usage: scenes.py <folder of screen captures> <output folder>"""
import base64, io, sys
from pathlib import Path
from PIL import Image
from playwright.sync_api import sync_playwright
SRC, OUT = Path(sys.argv[1]), Path(sys.argv[2])
GLOW = "linear-gradient(200deg,#d6fae8 0%,#ffbe5c 24%,#ff7092 58%,#5476ff 100%)"

def img(name):
    im = Image.open(SRC / (name + ".png")).convert("RGB"); b = io.BytesIO(); im.save(b, "PNG"); return "data:image/png;base64," + base64.b64encode(b.getvalue()).decode()

EDGE = "linear-gradient(115deg,#8d9097,#3a3c42 22%,#1b1c20 50%,#44474e 78%,#9da0a8)"
def shadow(w, k=1): return f"filter:drop-shadow({w*.02*k}px {w*.05*k}px {w*.05*k}px rgba(8,10,18,.34)) drop-shadow({w*.004}px {w*.012}px {w*.012}px rgba(8,10,18,.35))"
def phone(s, w, wide=False, style=""):
    # w is the short side; the cutout and side buttons follow the way it is held
    L = w * 2.11; W, H = (L, w) if wide else (w, L); r = w * .17; e = w * .012; b = w * .03
    cut = f"left:{b*1.9}px;top:50%;margin-top:{-w*.13}px;width:{w*.066}px;height:{w*.26}px" if wide else f"top:{b*1.9}px;left:50%;margin-left:{-w*.13}px;width:{w*.26}px;height:{w*.066}px"
    if wide: keys = f"<i style='left:{L*.2}px;bottom:{-w*.008}px;width:{L*.07}px;height:{w*.02}px'></i><i style='left:{L*.29}px;bottom:{-w*.008}px;width:{L*.07}px;height:{w*.02}px'></i><i style='left:{L*.25}px;top:{-w*.008}px;width:{L*.11}px;height:{w*.02}px'></i>"
    else: keys = f"<i style='top:{L*.2}px;left:{-w*.008}px;height:{L*.07}px;width:{w*.02}px'></i><i style='top:{L*.29}px;left:{-w*.008}px;height:{L*.07}px;width:{w*.02}px'></i><i style='top:{L*.25}px;right:{-w*.008}px;height:{L*.11}px;width:{w*.02}px'></i>"
    return f"<div class=d style='width:{W}px;height:{H}px;{shadow(w*1.5, .7)};{style}'>{keys}<b style='border-radius:{r}px;background:{EDGE}'></b><b style='inset:{e}px;border-radius:{r-e}px;background:#050506'></b><b style='inset:{b}px;border-radius:{r-b}px;background:#000 url({img(s)}) center/cover'></b><u style='{cut};border-radius:{w}px'></u></div>"
def tablet(s, w, style=""):
    H = w * .72; r = w * .045; e = w * .0035; b = w * .024
    return f"<div class=d style='width:{w}px;height:{H}px;{shadow(w)};{style}'><b style='border-radius:{r}px;background:{EDGE}'></b><b style='inset:{e}px;border-radius:{r-e}px;background:#08080a'></b><b style='inset:{b}px;border-radius:{r-b}px;background:#000 url({img(s)}) center/cover'></b></div>"
def laptop(s, w, style=""):
    # The app is a window, so the laptop shows it on a desktop
    W = w * .84; H = W * .645; r = W * .024; b = W * .013; sw = W - 2 * b; win = sw * .8
    bar = f"<div style='height:{win*.03}px;background:#000;border-radius:{win*.01}px {win*.01}px 0 0;color:#cfd2d8;font:500 {win*.0135}px Inter;display:flex;align-items:center;padding:0 {win*.014}px;justify-content:space-between'><span>Kommand</span><span style='letter-spacing:{win*.014}px;font-weight:300'>&#8211; &#10005;</span></div>"
    desk = f"<div style='position:absolute;left:50%;top:47.5%;transform:translate(-50%,-50%);width:{win}px;filter:drop-shadow(0 {win*.012}px {win*.025}px rgba(0,0,0,.5))'>{bar}<img src='{img(s)}' style='display:block;width:100%;border-radius:0 0 {win*.01}px {win*.01}px'></div><div style='position:absolute;left:0;right:0;bottom:0;height:4.4%;background:rgba(14,15,20,.72)'></div>"
    base = f"<div style='position:absolute;left:0;top:{H-1}px;width:{w}px;height:{w*.017}px;background:linear-gradient(#e6e8ec,#a9adb5 45%,#6d717a);border-radius:{w*.002}px {w*.002}px {w*.02}px {w*.02}px/{w*.002}px {w*.002}px {w*.014}px {w*.014}px'><div style='position:absolute;left:43%;width:14%;height:42%;background:linear-gradient(90deg,#7c8089,#b9bcc3 12%,#b9bcc3 88%,#7c8089);border-radius:0 0 {w*.008}px {w*.008}px'></div></div>"
    return f"<div class=d style='width:{w}px;height:{H+w*.017}px;{shadow(w,.8)};{style}'><div style='position:absolute;left:{(w-W)/2}px;width:{W}px;height:{H}px;border-radius:{r}px {r}px 0 0;background:{EDGE}'><b style='inset:{W*.002}px;border-radius:{r}px {r}px 0 0;background:#08080a'></b><b style='inset:{b}px {b}px {b*1.7}px;border-radius:{r*.45}px;overflow:hidden;background:radial-gradient(90% 120% at 12% 100%,#5476ff,transparent 62%),radial-gradient(80% 110% at 92% 0%,#ffbe5c,transparent 60%),radial-gradient(90% 90% at 70% 90%,#ff7092,transparent 65%),#39254f'>{desk}</b></div>{base}</div>"
def at(x, y, rot=0): return f"position:absolute;left:{x}px;top:{y}px;transform:rotate({rot}deg)"

T, P, Y = 1100, "transparent", {}
Y["s-laptop"] = (1500, T, "#bfe9d8", laptop("panel", 1290, at(105, 195)))
Y["s-deck"] = (860, T, GLOW, phone("deck", 455, style=at(202, 70)))
Y["s-sideways"] = (1420, T, "#3a5fd0", phone("deck-land", 570, True, at(108, 262, -7)))
Y["s-tablet"] = (1400, T, "#ffc46b", tablet("tablet-deck", 1180, at(110, 126)))
Y["s-pair"] = (1150, T, "#ff7d6e", phone("mouse", 400, style=at(130, 60, -8)) + phone("pc", 400, style=at(600, 180, 8)))
Y["s-closeup"] = (900, T, "#0b0c0e", phone("pc", 860, style=at(130, 110, -14)))
Y["s-desk"] = (1500, T, "#d9d0ff", laptop("panel", 1330, at(-190, 120)) + phone("deck", 395, style=at(1010, 210)))
Y["s-windows"] = (860, T, "#ffd3c6", phone("windows", 455, style=at(202, 70)))
Y["s-touchpad"] = (1420, T, "#17181b", phone("mouse-land", 570, True, at(108, 262, 6)))
Y["s-stack"] = (1300, T, "#c9d4ff", tablet("tablet-pc", 1080, at(-60, 90, -5)) + phone("deck", 390, style=at(800, 230, 5)))
Y["family"] = (2560, 1420, P, laptop("panel", 1560, at(110, 60)) + tablet("tablet-deck", 1130, at(1260, 372)) + phone("deck", 330, style=at(1055, 520)))
Y["turn"] = (2280, 1110, P, phone("deck", 440, style=at(120, 30)) + phone("deck-land", 640, True, at(735, 185)))
for n in ("deck", "windows", "mouse", "pc"): Y["phone-" + n] = (800, 1540, P, phone(n, 640, style=at(80, 40)))

with sync_playwright() as p:
    g = p.chromium.launch().new_page()
    for n, (w, h, bg, body) in Y.items():
        g.set_viewport_size({"width": w, "height": h})
        g.set_content(f"<style>body{{margin:0;height:{h}px;background:{bg};overflow:hidden;position:relative}}.d{{position:relative}}.d b,.d i,.d u{{position:absolute;display:block}}.d b{{inset:0}}.d i{{background:#5b5e66;border-radius:3px}}.d u{{background:#000;box-shadow:inset 0 0 0 1px #15161a}}</style>{body}")
        g.wait_for_timeout(250); shot = Image.open(io.BytesIO(g.screenshot(omit_background=bg == P)))
        if bg != P: shot = shot.convert("RGB")
        if n.startswith("phone-"): shot = shot.resize((w * 3 // 4, h * 3 // 4), Image.LANCZOS)
        shot.save(OUT / (n + ".webp"), quality=84, method=6)
