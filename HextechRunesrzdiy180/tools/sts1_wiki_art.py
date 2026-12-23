#!/usr/bin/env python3
"""从 slaythespire.wiki.gg 下载《杀戮尖塔》的卡面或遗物图。

用法：python3 sts1_wiki_art.py --titles "Consume,Lesson Learned,Damaru" --out <输出目录>

名称写英文页面标题。卡牌取 *-Art.png（跳过 Beta 图），遗物取与标题同名的 PNG。
"""
from __future__ import annotations

import argparse
import json
import re
import sys
import time
import urllib.parse
import urllib.request
from pathlib import Path

API = "https://slaythespire.wiki.gg/api.php"
# 不带 User-Agent 时，站点返回限流提示的 JSON 而不是图片。
HEADERS = {"User-Agent": "HextechRunesrzdiy180-art-fetch/1.0"}
PNG_SIGNATURE = b"\x89PNG\r\n\x1a\n"
ATTEMPTS = 4


def fetch(url: str) -> bytes:
    for attempt in range(ATTEMPTS):
        try:
            with urllib.request.urlopen(urllib.request.Request(url, headers=HEADERS), timeout=60) as response:
                return response.read()
        except OSError:
            if attempt == ATTEMPTS - 1:
                raise
            time.sleep(2 * (attempt + 1))
    raise AssertionError("unreachable")


def query(**parameters: str) -> dict:
    return json.loads(fetch(f"{API}?{urllib.parse.urlencode({**parameters, 'format': 'json'})}"))


def choose_image(title: str, images: list[str]) -> str | None:
    released = [name for name in images if name.lower().endswith(".png") and not name.startswith("Beta-")]
    own_name = title.replace(" ", "").lower() + ".png"
    return (
        next((name for name in released if name.lower().endswith("-art.png")), None)
        or next((name for name in released if name.lower() == own_name), None)
        or next((name for name in released if "art" in name.lower()), None)
    )


def download(title: str, output: Path) -> str:
    page = query(action="parse", page=title, prop="images").get("parse")
    if page is None:
        raise ValueError("没有这个页面")
    image = choose_image(title, page.get("images", []))
    if image is None:
        raise ValueError("页面里没有合适的图片")
    pages = query(action="query", titles=f"File:{image}", prop="imageinfo", iiprop="url")["query"]["pages"]
    data = fetch(next(iter(pages.values()))["imageinfo"][0]["url"])
    if not data.startswith(PNG_SIGNATURE):
        raise ValueError("下载到的不是 PNG，可能被限流")
    path = output / re.sub(r"[^A-Za-z0-9._-]", "_", image)
    path.write_bytes(data)
    return path.name


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--titles", required=True, help="英文页面标题，用逗号分隔")
    parser.add_argument("--out", required=True, type=Path)
    arguments = parser.parse_args()
    arguments.out.mkdir(parents=True, exist_ok=True)

    failures = 0
    for title in filter(None, map(str.strip, arguments.titles.split(","))):
        try:
            print(f"{title} -> {download(title, arguments.out)}")
        except (OSError, ValueError, KeyError) as error:
            failures += 1
            print(f"{title}: {error}", file=sys.stderr)
    return 1 if failures else 0


if __name__ == "__main__":
    sys.exit(main())
