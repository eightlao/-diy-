# StS1 卡面 / 遗物图获取路径（wiki.gg）

## 固定方法

用 `tools/sts1_wiki_art.py`（也可从 `要求文档\sts1_wiki_art.py` 拿）：

```powershell
python tools\sts1_wiki_art.py --titles "Consume,Lesson Learned,Deus Ex Machina,Necronomicurse,Exhume,Heatsinks,Fasting,Damaru" --out ..\..\..\art_src\sts1
```

脚本做 3 步（每步可单独复用）：

1. `https://slaythespire.wiki.gg/api.php?action=parse&page=<English Title>&prop=images&format=json` → 页面图列表
2. 选 `*-Art.png`（跳过 `Beta-*`）；遗物选 `<Title>.png`
3. `api.php?action=query&titles=File:<name>&prop=imageinfo&iiprop=url|size&format=json` → 用 urllib 下载（必须带 User-Agent）

## 已下载（2026-12-19）

- Consume → `assets/images/cards/sts1_consume_art.png`
- Lesson Learned → `sts1_lessonLearned_art.png`
- Deus Ex Machina → `sts1_deusExMachina_art.png`
- Necronomicurse → `sts1_necronomicurse_art.png`
- Exhume（发掘，铁甲战士稀有技能） → `Red-Exhume-Art.png` → 存为 `sts1_exhume_art.png`
- Heatsinks → `sts1_heatsinks_art.png`
- Fasting → `sts1_fasting_art.png`
- Damaru → `assets/images/relics/sts1_damaru_art.png`

原图在 `hextech_task/art_src/sts1`，索引 `_index.json`（名称、文件名、尺寸、来源 URL）。

## 坑

- wiki.gg 必须带 User-Agent；不带会返回 `{"error":{"code":"ratelimited"...}}` 的 236 字节 JSON，看起来像“下载成功”。脚本会校验 PNG 头。
- 返回 429 时等几秒重试；不要把错误 JSON 当图存进 assets。
- 卡图原尺寸约 244×182 / 250×185；卡牌 Portrait 文件可以是原图（或裁到 250×190，参考 deathReaperCard.png）。
- 该路径同样适用于任意 StS1 卡/遗物（换 title 即可），也是路径优化标准中的 $.01/次路线示例。
