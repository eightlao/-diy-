# 海克斯大乱斗：弱智 diy 拓展包

《杀戮尖塔 2》模组《海克斯大乱斗》（HextechRunes）的拓展包，模组 ID 为 `HextechRunesrzdiy180`。

- 游戏版本：0.115.0
- 前置：HextechRunes 0.11.0（0.115.0 变体），见 [`../HextechRunes`](../HextechRunes/)
- 内容：165 个玩家海克斯、16 个敌方海克斯、18 张卡牌、1 个遗物
- 创意工坊：[3860293757](https://steamcommunity.com/sharedfiles/filedetails/?id=3860293757)

每次发布改了什么见 [CHANGELOG.md](CHANGELOG.md)。2026-12-24 以前的逐轮开发记录在 Git 历史里：`git show d786022:HextechRunesrzdiy180/README.md`。

## 目录

| 目录 | 内容 |
| --- | --- |
| `src/ModEntry.cs` | 入口：等待本体加载 → 登记内容 → 应用补丁 → 启动摘要 |
| `src/Content/` | 登记表。稀有度、角色池、标签、敌方强度都在这里 |
| `src/Runes/` | 玩家海克斯，一个海克斯一个文件，专属补丁嵌套在类里 |
| `src/EnemyHexes/` | 敌方海克斯，一个海克斯一个文件 |
| `src/Cards/`、`src/Powers/`、`src/Relics/` | 海克斯给出的卡牌、能力和遗物 |
| `src/Map/` | 改地图的海克斯共用的地图改写与移动规则 |
| `src/Patching/` | 补丁元数据、统一应用器、私有成员查找 |
| `src/Shared/` | 多个海克斯共用的帮助方法 |
| `src/UI/` | 只影响显示的内容 |
| `src/Upstream/` | 本体没有公开的成员，集中在一处访问 |
| `assets/` | 清单、十一种语言的文案、图片和音效；打包后位于 `res://HextechRunesrzdiy180/` |
| `tests/` | 离线装载测试与身份、补丁清单 |
| `tools/` | 内容校验、塔 1 卡图下载 |
| `workshop/` | 创意工坊的说明、封面与发布配置 |

## 构建与检查

编译步骤见 [BUILD_WINDOWS.md](../BUILD_WINDOWS.md)。改动后至少跑下面两项，都不需要启动游戏：

```bash
python3 HextechRunesrzdiy180/tools/validate_content.py
```

检查登记表、文案、图标、补丁编号和版本号是否一致，以及译文是否漏翻、占位符是否写错。

```bash
dotnet run --project HextechRunesrzdiy180/tests/HextechRunesrzdiy180.Tests -c Release -p:GameDataDir="<游戏的 data_sts2_… 目录>"
```

在普通进程里执行模组入口，应用全部补丁，再与 `snapshots/` 里的三份清单比较：

| 清单 | 内容 | 变化意味着 |
| --- | --- | --- |
| `models.txt` | 全部模型 ID 与存档字段 | 旧存档可能读不出，也不能与旧版联机，必须写进更新日志 |
| `patches.txt` | 每个补丁的目标、种类与先后 | 与其他模组的兼容性可能改变 |
| `vanilla_methods.txt` | 被跳过或照抄的原版方法的指纹 | 游戏更新改了这些方法，要逐条对照原版 |

确认差异符合预期后，在命令末尾加 `-- --update` 改写清单。这两项检查不能代替实机、联机和读档验证。

## 新增或修改海克斯

1. 在 `src/Runes/` 或 `src/EnemyHexes/` 新建一个文件，类注释用一句话写清效果。
2. 在 `PackCatalog.PlayerHexes.cs` 或 `PackCatalog.EnemyHexes.cs` 登记一行。
3. 图标放在 `assets/images/relics/`，文件名是类名的小驼峰写法，例如 `RzdiyHex001Rune` 对应 `rzdiyHex001Rune.png`。
4. 十一种语言的 `relics.json` 都要加文案。先写简体中文和英文，其余语言按英文翻译；英文是游戏的回退语言，不能留中文。
5. 跑上面两项检查。

几条容易踩错的约定：

- **类名、配置 ID、`[SavedProperty]` 属性名是存档与联机身份**，发布后不能改名或删除。
- **先用模型自带的 Hook，不够再打补丁。** 补丁先考虑后缀，再考虑不跳过原方法的前缀。跳过型前缀只在没有等价做法时使用，只在满足条件时跳过，优先级用 `Low`，并在注释里写明原因。现有的列在 [docs/patches.md](docs/patches.md)。
- **补丁类必须有 `[PackPatch]`**，否则不会应用，并计为失败。编号写成 `rune.<海克斯>.<作用>`。
- **原版和本体的私有成员只在 `VanillaMembers`、`HextechInternals` 里取**，取不到时会列进启动摘要。
- **随机结果用 `HextechStableRandom` 或游戏自己的随机流**，已有的盐字符串不能改，否则同一种子会得到不同结果。
- **`Modify…`、`Should…` 这类查询 Hook 不写状态**，界面预览也会调用它们。
- **异步操作之后重新确认目标还在**；播放特效的代码放在修改状态之后，失败时不能影响结算。

## 素材

下面这些卡牌和遗物移植自《杀戮尖塔》（塔 1），图片来自 [slaythespire.wiki.gg](https://slaythespire.wiki.gg)，可用 `tools/sts1_wiki_art.py` 重新下载；神格的图片和音效（`images/divinity/`、`audio/divinity/`）也来自塔 1。移植时按英文 ID 核对原卡，不按中文名直译（“发掘”是 Exhume，不是 Discovery）。

| 类 | 中文名 | 英文 ID | 塔 1 耗能 | 本包耗能 |
| --- | --- | --- | --- | --- |
| `RzdiyConsumeCard` | 耗尽 | Consume | 2 | 1 |
| `RzdiyNecronomicurseCard` | 死灵诅咒 | Necronomicurse | 不能打出 | 不能打出 |
| `RzdiyLessonLearnedCard` | 勤学精进 | Lesson Learned | 2 | 2 |
| `DeusExMachinaCard` | 机械降神 | Deus Ex Machina | 不能打出 | 不能打出 |
| `MiracleCard` | 奇迹 | Miracle | 0 | 0 |
| `RzdiyHex085Card` | 发掘 | Exhume | 1（升级后 0） | 1（升级后 0） |
| `RzdiyHex129Card` | 散热片 | Heatsinks | 1 | 0 |
| `RzdiyHex135Card` | 斋戒 | Fasting | 2 | 1 |
| `DeathReaperCard` | 死亡收割 | Reaper | 2 | 2 |
| `RzdiyDamaruRelic` | 手摇鼓 | Damaru | — | — |
