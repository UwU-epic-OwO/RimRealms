"""Check bilingual Core descriptions and patch notes and build a copyable preview."""
from html import escape
from pathlib import Path
import os
import re
import sys

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
OUT = ROOT / "Tests/Profile/WorkshopReview/Core-Preview.html"
IMAGE = re.compile(r"\[img\](.*?)\[/img\]")


def local_image(match):
    path = re.fullmatch(
        r"https://raw\.githubusercontent\.com/UwU-epic-OwO/RimRealms/[a-f0-9]{40}/"
        r"(Design/Workshop/[\w/-]+\.(?:gif|png|jpg))", match[1])
    if not path or not (ROOT / path[1]).is_file():
        raise ValueError(f"Missing or unpinned image {match[1]}")
    src = Path(os.path.relpath(ROOT / path[1], OUT.parent)).as_posix()
    return f'<img alt="{Path(src).stem}" src="{src}">'


# Mix field guide spreads with full gameplay frames. Keep the old art for historical versions.
ORDER = [
    "00-Frontier", "08-Fireball", "02-Lineages", "03-Plan-to-level", "09-Feat-browser",
    "05-Spell-priorities", "04-Contracts", "08-Briefing", "07-Mimic", "03-Bestiary",
    "10-Breath", "05-Skywyrms", "07-Wild-Shape", "07b-Interception", "09-Healing",
    "06-Arcane-Gate", "05c-Tools", "09b-Tiny-Hut", "02-Assign-build", "10-Home",
    "01-Party", "06-Feats"
]


def gallery_stills(zh):
    for name in ORDER:
        for base in (HERE.parent / "Frontier", HERE.parent):
            image = base / "Gallery" / (name + ".jpg")
            translated = base / "Gallery-ZH" / image.name
            if image.is_file():
                if base.name == "Frontier" and not translated.is_file():
                    raise ValueError("Missing Chinese picture " + name)
                yield translated if zh and translated.is_file() else image
                break
        else:
            raise ValueError("Missing gallery image " + name)


def gallery_files(zh):
    frontier = HERE.parent / "Frontier"
    bilingual = {"02-Lineages": "Kin", "03-Bestiary": "Creatures"}
    clips = {"08-Fireball", "10-Breath", "07-Wild-Shape", "09-Healing", "06-Arcane-Gate"}
    for still in gallery_stills(zh):
        name = still.stem
        if name in bilingual:
            pic = frontier / (bilingual[name] + ("-ZH.gif" if zh else "-EN.gif"))
        elif name in clips:
            pic = frontier / "Loops" / (name + ".gif")
        else:
            pic = still
        if pic.stat().st_size >= 950000:
            raise ValueError("Oversize gallery item " + str(pic))
        yield pic


def gallery(lang):
    zh = lang == "zh-Hans"
    files = list(gallery_files(zh))
    title = "工坊图库 · 按上传顺序" if zh else "Workshop gallery · upload order"
    links = []
    for index, (name, pic) in enumerate(zip(ORDER, files), 1):
        src = escape(Path(os.path.relpath(pic, OUT.parent)).as_posix())
        links.append(f'<a href="{src}" target="_blank"><img loading="lazy" src="{src}" alt="{pic.stem}">{index:02} · {name.split("-", 1)[1]}</a>')
    return f'<details><summary>{title} · {len(files)}</summary><div>{"".join(links)}</div></details>'


def page(lang, name, kind="Workshop"):
    raw = (HERE / f"{kind}-{name}.txt").read_text(encoding="utf-8")
    size = len(raw.replace("\n", "\r\n").encode())
    print(f"{kind}-{name}   {size} bytes   {len(IMAGE.findall(raw))} images")
    if size >= 8000 or "\ufffd" in raw:
        raise ValueError("Check Steam byte budget and UTF-8 encoding")
    if kind == "PatchNotes":
        md = (HERE / f"PatchNotes-{name}.md").read_text(encoding="utf-8")
        expected = re.sub(r"^(#{1,3}) (.+)$", lambda m: f"[h{len(m[1])}]{m[2]}[/h{len(m[1])}]", md, flags=re.M)
        expected = re.sub(r"\*\*([^*]+)\*\*", r"[b]\1[/b]", expected)
        if re.sub(r"^- ", "• ", expected, flags=re.M).strip() != raw.strip():
            raise ValueError("Steam notes differ from Markdown " + name)
    stack = []
    for close, tag in re.findall(r"\[(/?)(\w+)(?:=[^\]]+)?\]", raw):
        if not close:
            stack.append(tag)
        elif not stack or stack.pop() != tag:
            raise ValueError(f"Mismatched closing tag {tag}")
    if stack:
        raise ValueError(f"Unclosed tags {stack}")
    text = IMAGE.sub(local_image, escape(raw.strip()))
    text = re.sub(r"\[url=(https://[^\]]+)\](.*?)\[/url\]",
                  r'<a href="\1" target="_blank" rel="noopener">\2</a>', text)
    text = re.sub(r"\[(/?)(b|h1|h2|h3)\]", r"<\1\2>", text)
    if "[" in text or "]" in text:
        raise ValueError("Unparsed BBCode")
    artwork = gallery(lang) if kind == "Workshop" else ""
    if kind == "PatchNotes":
        artwork = f'<textarea class="markdown" hidden>{escape(md.strip())}</textarea>'
    return (f'<article lang="{lang}" data-size="{size}" hidden>{artwork}{text}'
            f'<textarea hidden>{escape(raw)}</textarea></article>', IMAGE.findall(raw))


english, en_images = page("en", "English")
chinese, zh_images = page("zh-Hans", "ChineseSimplified")
en_notes, _ = page("en", "English", "PatchNotes")
zh_notes, _ = page("zh-Hans", "ChineseSimplified", "PatchNotes")
expected_zh = [url.replace("/Frontier/Gallery/", "/Frontier/Gallery-ZH/").replace("-EN.gif", "-ZH.gif")
               for url in en_images]
if expected_zh != zh_images or len(en_images) != len(set(en_images)):
    raise ValueError("Check for duplicate images or mismatched language versions")

OUT.parent.mkdir(parents=True, exist_ok=True)
OUT.write_text("""<!doctype html><html lang="en"><meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<title>RimRealms · Core Workshop preview</title>
<style>
*{box-sizing:border-box}body{background:#101923;color:#b9c5d1;margin:0;font:14px/1.5 Arial,"Microsoft YaHei",sans-serif}
nav{position:sticky;top:0;display:flex;gap:8px;padding:10px;justify-content:center;align-items:center;flex-wrap:wrap;background:#0b111bf5}
button{border:1px solid #34536a;border-radius:4px;background:#1c3447;color:#cceaff;padding:7px 12px;cursor:pointer}
button:hover,button.active{background:#76c3ec;color:#071823}small{color:#a2b7c7}
article{margin:auto;background:#1b2838;max-width:678px;padding:18px 20px;white-space:pre-line;overflow-wrap:anywhere}
article.narrow,nav.narrow{max-width:390px;margin:auto}img{width:100%;height:auto;vertical-align:middle}
a,b{color:white}a:hover{color:#70ccff}h1,h2,h3{display:inline;color:#67c1f5;font-size:21px;font-weight:400;line-height:1.4}
h2{font-size:19px}h3{font-size:17px;color:#ebc788}article:lang(zh-Hans){line-height:1.65}
details{margin-bottom:15px}summary{cursor:pointer;color:#ffda97}
details a{display:flex;flex-direction:column;gap:5px;text-decoration:none}details img{aspect-ratio:16/9;object-fit:contain;background:#111923}details div{display:grid;gap:12px;grid-template-columns:1fr 1fr;margin-top:12px;font-size:12px}
</style>
<nav><button onclick="show(0)">Description</button><button onclick="show(1)">简体中文简介</button>
<button onclick="show(2)">Patch notes</button><button onclick="show(3)">简体中文更新日志</button>
<button id="mobile" onclick="widthToggle(this)">Mobile</button><button onclick="copyText()">Copy BBCode</button><button id="markdown" hidden onclick="copyText(true)">Copy Markdown</button>
<small></small></nav>""" + english + chinese + en_notes + zh_notes + """
<script>
const pages=[...document.querySelectorAll('article')], statusLine=document.querySelector('small')
function show(i){
  pages.forEach((p,n)=>{p.hidden=i!==n;document.querySelectorAll('button')[n].classList.toggle('active',i===n)})
  document.getElementById('markdown').hidden=i<2
  document.documentElement.lang=pages[i].lang
  window.scrollTo(0,0)
  statusLine.textContent='Offline preview · '+pages[i].dataset.size+' / 8000 B'
}
function widthToggle(el){el.classList.toggle('active');document.querySelectorAll("nav,article").forEach(p=>p.classList.toggle('narrow'))}
async function copyText(markdown=false){
  const raw=pages.find(p=>!p.hidden).querySelector(markdown?'textarea.markdown':'textarea:not(.markdown)')
  try{await navigator.clipboard.writeText(raw.value);statusLine.textContent='Copied · 已复制'}
  catch{raw.hidden=false;raw.focus();raw.select();statusLine.textContent='Ctrl+C · 手动复制'}
}
show((location.search.includes('notes')?2:0)+(location.search.includes('zh')?1:0))
if(location.search.includes('mobile'))widthToggle(document.getElementById('mobile'))
</script></html>""", encoding="utf-8")
print(OUT)

if __name__ == "__main__" and "--kit" in sys.argv:
    from zipfile import ZipFile, ZIP_DEFLATED
    kit = OUT.parent / "RimRealms-Workshop-0.7.0.zip"
    html = OUT.read_text(encoding="utf-8")
    with ZipFile(kit, "w", ZIP_DEFLATED, compresslevel=2) as package:
        # Each upload directory is usable on its own.
        for zh, code, name in [(False, "EN", "English"), (True, "ZH", "ChineseSimplified")]:
            for n, (still, path) in enumerate(zip(gallery_stills(zh), gallery_files(zh)), 1):
                label = f"{n:02}-{still.stem.split('-', 1)[1]}"
                dest = f"Gallery-{code}/{label}{path.suffix}"
                if path != still:
                    package.write(still, f"Fallback-{code}/{label}.jpg")
                package.write(path, dest)
                html = html.replace(Path(os.path.relpath(path, OUT.parent)).as_posix(), dest)
            for stem in ("Workshop", "PatchNotes"):
                for path in HERE.glob(f"{stem}-{name}.*"):
                    package.write(path, path.name)
        for url in sorted(set(en_images + zh_images)):
            path = HERE.parent / url.split("/Design/Workshop/")[1]
            dest = "Media/" + path.relative_to(HERE.parent).as_posix()
            package.write(path, dest)
            html = html.replace(Path(os.path.relpath(path, OUT.parent)).as_posix(), dest)
        if 'src="../' in html:
            raise ValueError("Unbundled image in preview")
        package.writestr("Preview.html", html)
        package.write(HERE / "Credits.md", "Credits.md")
    print(kit)
