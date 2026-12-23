#!/usr/bin/env python3
"""sts1_wiki_art.py — 从 slaythespire.wiki.gg 取杀戮尖塔1卡面/遗物图的可复用路径。
用法: python sts1_wiki_art.py --titles "Consume,Lesson Learned,Damaru" --out ../../art_src/sts1
流程: api.php action=parse (prop=images) -> 选 *-Art.png (跳过 Beta) 或 <title>.png -> 
      api.php action=query (prop=imageinfo,iiprop=url|size) -> 带 User-Agent 下载 -> 校验 PNG 头 -> 写 _index.json。
要点: 必须带 User-Agent，否则 wiki.gg 会返回 429 ratelimited 的 JSON（看似 236 字节 '下载成功'）。
"""
import argparse, json, os, pathlib, re, sys, urllib.parse, urllib.request, time

API = "https://slaythespire.wiki.gg/api.php"
UA = "HextechRunesrzdiy180/1.0 (local mod art fetch; contact: natsuki)"

def get_json(params):
    url = API + "?" + urllib.parse.urlencode(params)
    req = urllib.request.Request(url, headers={"User-Agent": UA, "Accept": "application/json"})
    for i in range(4):
        try:
            with urllib.request.urlopen(req, timeout=40) as r:
                return json.loads(r.read().decode("utf-8-sig"))
        except Exception as e:
            if i == 3: raise
            time.sleep(2 * (i + 1))

def choose_images(title, images):
    out = [x for x in images if x.lower().endswith("-art.png") and not x.startswith("Beta-")]
    if not out:
        cand = title.replace(" ", "") + ".png"
        out = [x for x in images if x.lower() == cand.lower()]
    if not out:
        out = [x for x in images if x.lower().endswith(".png") and "art" in x.lower() and not x.startswith("Beta-")]
    return out[:1]

def fetch_art(title, outdir):
    j = get_json({"action": "parse", "page": title, "prop": "images", "format": "json"})
    if "parse" not in j:
        print("MISSING PAGE", title, file=sys.stderr); return None
    picks = choose_images(title, j["parse"].get("images", []))
    if not picks:
        print("NO IMAGE", title, file=sys.stderr); return None
    im = picks[0]
    q = get_json({"action": "query", "titles": "File:" + im, "prop": "imageinfo", "iiprop": "url|size", "format": "json"})
    pg = next(iter(q.get("query", {}).get("pages", {}).values()), {})
    info = (pg.get("imageinfo") or [None])[0]
    if not info:
        print("NO IMAGEINFO", im, file=sys.stderr); return None
    req = urllib.request.Request(info["url"], headers={"User-Agent": UA})
    with urllib.request.urlopen(req, timeout=60) as r: data = r.read()
    if not data.startswith(b"\x89PNG\r\n\x1a\n"):
        raise RuntimeError("not PNG (likely ratelimited JSON): " + data[:120].decode("utf-8", "ignore"))
    fname = re.sub(r"[^A-Za-z0-9._-]", "_", im)
    path = pathlib.Path(outdir) / fname
    path.write_bytes(data)
    print("OK", title, "->", path, len(data), f"{info.get('width')}x{info.get('height')}")
    return {"title": title, "image": im, "file": fname, "bytes": len(data), "width": info.get("width"), "height": info.get("height"), "url": info["url"]}

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--titles", default="Consume,Lesson Learned,Deus Ex Machina,Necronomicurse,Discovery,Heatsinks,Fasting,Damaru")
    ap.add_argument("--out", default=str(pathlib.Path(__file__).resolve().parents[2] / "art_src" / "sts1"))
    a = ap.parse_args()
    out = pathlib.Path(a.out); out.mkdir(parents=True, exist_ok=True)
    idxp = out / "_index.json"; idx = json.loads(idxp.read_text(encoding="utf-8")) if idxp.exists() else {}
    for t in [x.strip() for x in a.titles.split(",") if x.strip()]:
        try:
            v = fetch_art(t, out)
            if v: idx[t] = v
        except Exception as e:
            print("FAIL", t, repr(e), file=sys.stderr)
    idxp.write_text(json.dumps(idx, ensure_ascii=False, indent=2), encoding="utf-8")

if __name__ == "__main__":
    main()
