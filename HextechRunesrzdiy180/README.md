# HextechRunesrzdiy180 · 海克斯大乱斗 31 海克斯独立拓展包

按作者 `HextechRunesSponsorPack` 的代码格式（manifest / loader / ModEntry / Catalog / assets / 独立程序集）制作，**独立于官方原版本体**。

- 适用游戏：**Slay the Spire 2 0.115.0**。
- 前置：**官方原版 `HextechRunes` 0.11.0（0.115.0 变体）**即可；不再需要改版本体。
- 内容（31 个）：28 个玩家海克斯（永恒之火 + 此前 9 个 + 本轮 18 个）+ 3 个敌方海克斯（稀世珍宝、金币灿灿、炸弹人）。
- 目录：`assets/`（manifest、11 语本地化、29 张海克斯图标、10 张卡图、4 张能力图）、`loader/`（共享 `HextechRunes/loader/*.cs`，只用 Identity 区分）、`src/`（AssemblyName `HextechRunesrzdiy180`）、`.build/dist/`（构建产物）。
- 注册入口：`src/ModEntry.cs` → `src/Content/ExpansionCatalog.cs`，全部经公开 `HextechRunesApi` 注册；随后 `Harmony.PatchAll` 应用本包自己的补丁。

## 独立化重构要点（v2.2）

- 28 个玩家海克斯源码（含永恒之火）、地图改图器、随机/帮助代码、9 张兽药卡 + 死亡收割卡、4 个临时力量 Power 全部迁入 `src/`，不再存在于改版本体。
- 3 个敌方海克斯改用公开 API `HextechRunesApi.RegisterEnemyHex`；展示遗物复用同名玩家海克斯（稀有度 Starter）。
  - 稀世珍宝：`Hook.ShouldGenerateTreasure` postfix，经反射读取 `HextechMayhemModifier.GetActiveMonsterHexes()`，判断“每幕第一个宝箱”。
  - 金币灿灿：`PlayerCmd.GainGold` prefix（按幕 25%/25%/40%）。
  - 炸弹人：`BombardierEnemyPower.AfterCurrentHpChanged`（按幕阈值 75%/50%/25% 召 GasBomb）。
- 自定义卡用游戏公开 `ModHelper.AddModelToPool(TokenCardPool, ...)` 注册；临时力量 Power 图标由本包 Harmony patch 提供。
- 编译仅引用创意工坊官方 `HextechRunes.dll`（`lib/0.115.0`），不引用改版源码：`hextech_task/build/pack_standalone_115.rsp`。

## 安装

1. 启用官方原版 `HextechRunes`（工坊 / mods 均可，必须是 0.115.0 变体，官方 0.11.0）。
2. 把本目录整个复制为 `...\mods\HextechRunesrzdiy180_0.11.0\`。
3. **不要把旧的改版 `HextechRunes` 与本包一起启用**（它含同名但不同程序集的类型，会导致 ModelId 冲突）。
4. 重启游戏；日志应出现 `[HextechRunesrzdiy180][Init] Loaded and registered HextechRunesrzdiy180 content.`。

## 已知边界

- 只构建 0.115.0 变体（loader 只声明一个 variant）。
- 旧改版本体仍在 `要求文档\_历史版本` 可回退；新路径不需要它。

## v2.3（2026-12-19）第三轮优化

- 死亡收割卡图 → 杀戮尖塔 1「Reaper」官方卡图（Red-Reaper-Art.png，250×190 RGBA）。
- 联机专属 4 枚（感染棱柱/同协共振/神圣共鸣/永恒回响）仅联机可见：除 `IsAvailableForPlayer => IsNetworkMultiplayer()` 外，`PackMultiplayerOnlyVisibility` postfix 官方 `HextechCatalog.IsPlayerRuneTypeShownInUi`，非联机时在配置菜单/图鉴/检视列表隐藏。
- 芝士! 阈值 3（见主表 H19）；通过效果得到的天选芝士也计入遗物计数。


## v2.4（2026-12-19）第四轮优化

- 真.九龙之力图标：使用 PubChem CID 25249 Stanozolol 官方 2D 结构图改编（透明底、金色渐变、256×256，九芒环+9 菱形嵌饰）。
- 「瓶装旋风与火焰与闪电」标题单独缩小：`PackBottledStormTitleFitter`（三选一卡标题 28→24、配置菜单格子 13→12）。


## v2.5（2026-12-19）31 海克斯版

- 加回永恒之火 `EternalFlameRune`：Ironclad / Prismatic / order 39 / tag STATUS；图标 `eternalFlameRune.png`，11 语本地化（zhs 文案对齐主表 H2）。
- 现为 28 个玩家海克斯 + 3 个敌方 = 31 海克斯。manifest 显示名已改 31 海克斯。


## v2.6（2026-12-19）永恒之火图标清理

- 永恒之火改用主表 G2 指定的历史「感受燃烧」图标 `feelTheBurnRune.png`（同名覆盖 `eternalFlameRune.png`，256×256）。
- 删除「历史图标库」旧的 EternalFlameRune / eternalFlameRune.png 自绘图标记录行；删除 `_历史版本\20261218_永恒之火` 与旧 `HextechRunes_0.10.6_永恒之火_修改版.zip`。


## v2.7（2026-12-19）稀世珍宝/瓦库契约修复

- 补回 `HextechRuneSelectionCoordinator.CompleteStageAsync` 后置地图刷新：`PackMapRuneRefreshPatch` postfix → `HextechMapAugmentation.RefreshCurrentActMapIfNeededAsync` + `SaveManager.SaveRun`；修复选到稀世珍宝当幕不生效（极速追杀/探索者同路径）。
- `VakuuContractRune.AfterObtained` 立即挂起 pending 标记，修复海克斯选择发生在先古结束后导致当幕没有额外瓦库。


## v2.8（2026-12-19）瓦库先古替换 / 永恒之火角色限定

- VakuuContractRune.AfterObtained：把当前/未来幕仍为 Vakuu 的 Ancient 槽位替换为非瓦库先古（ShouldAllowAncient 不能阻止抽中）。
- EternalFlameRune.IsAvailableForPlayer => IsIroncladPlayer(player)（characterPool 只是权重）。


## v2.9（2026-12-19 19:45）rzdiy180 改名 + 工坊工作区

- 改名：mod id / 源码目录 / 程序集 `HextechRunes30Pack` → `HextechRunesrzdiy180`；交付目录与 zip 用 `HextechRunesrzdiy180_0.10.6`；变体清单 `hextech-runes-rzdiy180-variants.manifest`；`HextechRzdiy180CompatibilityTarget`；显示名带 rzdiy180。
- 工坊：`workshop/` 已含 `workshop.json`（依赖 3747501308，private）、`description.txt`、`image.png`(512, 166,577 B)、`content/`、`上传指南_最后一步.md`、`STEP_LAST_upload.ps1`。最后一步只需用官方 ModUploader 上传（需你的 Steam 登录）。
- 构建：DLL 147,456 B / loader 47,104 B / pck 1,791,948 B / zip 1,651,796 B。


## v3.0（2026-12-19 20:05）149 条新海克斯批量写入（数据层）

- 工作簿实际 149 条：**136 条玩家条目已注册**（`RzdiyHex001Rune`…`RzdiyHex149Rune` 命名中跳过 13 条敌方槽位）；13 条敌方条目本轮未注册（需要各自 Power 机制）。
- 每条玩家条目：`RzdiyHexBatchRune` 基类 + `IsAvailableForPlayer` 角色/联机/层数笼子 + 11 语 title/description/flavor（暂用中文自动描述）+ 编号占位图标 `rzdiyHexNNNRune.png`。
- 已自动补齐 `out/新增海克斯_149自动补齐_20261219.xlsx`（H/I/K + 图标来源）。
- ⚠ 这 136 条目前是**数据档**，效果 hook 未逐条实装（`AfterObtained` 等仍为空）。上轮 31 个重制海克斯的功能不变。
- 构建：PCK 3,669,380 B / 189 图、222 plain files；variant DLL 163,328 B；loader 47,104 B；zip 3,053,902 B；manifest 设为 167 海克斯。


## v3.1（2026-12-19 20:25）136 条海克斯效果实现

- 6 个并行组写完 136 个 `RzdiyHex…Rune` 的实际 hook（6826 行、24 个类内 HarmonyPatch、19 处 TODO/近似说明）。`csc` 全量 exit 0。
- 4 条曾因 0.115.0 无对应卡牌/模型留 TODO：028 机械降神、085 发掘、129 散热片、135 斋戒；现已全部实现。085 发掘已更正为塔一铁甲战士稀有技能 Exhume（不是 Discover/Discovery，卡图 sts1_exhume_art.png）。其余 132 条有 hook（部分为近似，文内逐个 TODO 说明）。
- 主要近似：001 Consume→Defragment、009 手摇鼓模拟真言、010 棱彩额外选择简化、018 死灵诅咒→Writhe、023 Lesson Learned→Machine Learning、062 火堆+3 改节点、068 流派名单近似、094 只覆盖 SavedProperty int 计数、109 药水 50% 仅数值部分、115 补货未改、118 联机表现层、104 读档关键词。
- 构建：DLL 346,112 B / PCK 3,669,380 B / zip 3,124,885 B；`validate_variant_bundle` 通过；manifest 描述改 167 海克斯（含136条实现）。


## v3.2（2026-12-19 20:38）1:1 严格复刻修复 + 卡面获取路径

- 6 组把所有 TODO/近似重新做成 1:1：`TODO/近似` 标记在 batch 文件为 0。新增 8 张自定义 StS1 卡（RzdiyConsumeCard、RzdiyNecronomicurseCard、RzdiyLessonLearnedCard、DeusExMachinaCard、MiracleCard、RzdiyHex085Card、RzdiyHex129Card、RzdiyHex135Card）+ Damaru 遗物 + 真言/神格/散热片/斋戒等 Power；已加入 TokenCardPool 与 Damaru→SharedRelicPool。
- 修掉：010 真棱彩自选、062 真追加3火堆、063 补货、068 全量流派、072 history 去重、094 全部 int 计数、104 虚无持久化、115 补货、118 本地玩家 UI、149 虚拟箭矢槽等。
- 卡面走 `tools/sts1_wiki_art.py`（wiki.gg API parse→images→imageinfo→User-Agent 下载）取到 8 张原图（art_src/sts1，assets/images/cards/sts1_*.png）；另从 wiki 取 Miracle 图。
- 构建：DLL 390,144 B / PCK 4,373,696 B / zip 3,811,755 B；verify 198 图、242 普通文件。13 条敌方仍在收尾。


## v3.3（2026-12-19 20:55）13 条敌方海克斯 + 180 总盘

- 新增 `src/EnemyHexes/RzdiyBatchEnemyHexes.cs`（1114行）：13 条 `RegisterEnemyHex`、13 个效果 Power、3 个 124/125/126 展示遗物、8 个 HarmonyPatch；`RzdiyBatchEnemyCatalog.RegisterAll()` 已接入 ModEntry。
- 11 语补 13 条 `enemyDescription` 与 124/125/126 标题；manifest 改「180海克斯」（31重制 + 136玩家 + 13敌方）。
- 构建：DLL 415,232 B / PCK 4,384,704 B / zip 3,824,147 B；verify 198 图 / 242 普通文件；validate 通过。
- 敌方已知局限：036/120 一次性效果在下一 AfterRoomEntered 触发（读档可能重放）；044 读档计数重置；125 直接掉消耗堆只兜底。


## v3.4（2026-12-19 23:40）三修：强力护盾外观 / 删彩农夫乐事 / 升级：钢笔尖

- 敌方 171 强力护盾改用**专用展示遗物 RzdiyHex140Rune**（原复用玩家金色 RzdiyHex139Rune 导致图标/标题共用黄金外观）；补 RZDIY_HEX140_RUNE.title + rzdiyHex140Rune.enemyDescription（11语）。
- 按用户确认删除彩色重复条目 农夫乐事（seq84 / RzdiyHex053Rune）代码、注册、11语、图标、workbook 行；保留金色 seq83 RzdiyHex052Rune。现总盘 **179 = 31重制 + 135玩家 + 13敌方**；A列保留原序号（84留空）。
- 海克斯 179 改名为「升级：钢笔尖」：11语 title、图标与描述 block、历史图标库 usage、[HextechPatch] label 同步（主表B179已是新名）。
- 构建：PCK 6,904,968 B / DLL 418,304 B / zip 6,115,020 B；verify 201 图 / 245 普通文件；validate 通过。


## v3.5（2026-12-19 23:55）新增 84 号：裂变：棱彩阶

- 把最底栏新行移入空出的 seq84：`RzdiyHex053Rune`，通用·彩；效果：移除该符文，随机获取 8 个白银阶海克斯符文。
- 补全 H/I/图标/11语/描述区块/历史库/K；代码新 helper `GetSelectableRuneTypesForRarity(Silver)`（官方 BuildSelectableRunePool）→ `ObtainRandomRunes(...,8)`。
- 总盘回 180=31重制+136玩家+13敌方；manifest 名称/描述改回 180海克斯。


## v3.6（2026-12-19）角色专属海克斯 CharacterPool 归类修正

- `RzdiyBatchCatalog.CharacterPools` 44 条角色专属映射（Defect12/Silent11/Ironclad8/Necrobinder7/Regent5/Fool1），`RegisterAll` 传 `characterPool`；多角色2条 (`储君/猎人`, `战，猎，煲`) 因单值 enum 暂留通用。
- 门禁 `validate_character_pool_classification.py` PASS。

## v3.7（2026-12-20）稀世珍宝改版

- 随机把本层8个普通非宝箱节点改 Treasure（StableRandom 固定seed）；双宝箱概率40%→65%；双宝箱开启仍给1个 RelicReward，文本改述“获得1个遗物”。
- H3 / 图标与描述B5 / J3 / 11语 `RARE_TREASURE_RUNE.description` 同步（10 语重新按原语种翻译）；门禁 `validate_rare_treasure_v2.py` PASS。


## v3.8（2026-12-20）六条改稿同步 + 弑神者战斗中结束发奖兼容

- 同步：死亡证明、瓦库的收藏、灰电平衡、回溯之火、登神长阶（1/2/3；Boss 4→3）、升级：钢笔尖（拾起时，获得一个）；H/块/11语。
- 弑神者 RzdiyHex093Rune：击杀最后敌人的 IsEnding 时把奖励挂起（SavedPendingKillRewards），到 AfterCombatVictory 再发，避免 AfterObtained 的 CardCmd.Transform/CardSelectCmd 因 IsEnding 早退而没有效果；未剔除 037/038/039。
- 门禁：validate_text_sync_20261220.py PASS。


## v3.9（2026-12-20）死亡证明三页效果 + 手摇鼓检视/真言神格图标

- 死亡证明：移除自身 → 棱彩/黄金/白银三页自选（tab 切页），选 1 个本局解锁海克斯并获得；H/11语/风味同步。
- 手摇鼓遗物展开：PackDamaruInspectFix 补 UnlockState.Relics + IsRelicSeen，避免 locked_model。
- 真言=Icon_Mantra、神格=Icon_DevaForm（StS1 wiki.gg），PackPowerIconHooks 覆盖 Icon+BigIcon。
- 门禁 validate_ui_fix_20261220.py PASS。


## v3.10（2026-12-20）死亡证明选择界面 UI 精简

- 仅该界面隐藏「选择一枚海克斯符文」标题与无限重随 hint，剩余三页 tab/网格/确认自动上移居中；确认空文案改「选择一个海克斯」。


## v3.11（2026-12-20）死亡证明描述去括号 + H 括号白名单

- H42 删「（棱彩一页、黄金一页、白银一页）」；块/11语同步。
- 新增 validate_bracket_visibility_20261220.py。


## v3.12（2026-12-20）死亡证明用词：选择

- E42「挑选」→「选择」，H/块/11语同步；仍无页数括注；三页 UI 不变。


## v3.13（2026-12-20）升级：刀刃陷阱去括号

- H174 删除「（小刀与小刀+皆计入，无论位于何处）」，改为主句「…每当你打出3张小刀，无论何处…」；块/11语同步。


## v3.14（2026-12-20）古地树实 E 原文 + 瓦库的收藏先古遗物红字

- 古地树实 H 改回 E 原文「随机获得三个普通遗物。」；瓦库的收藏 的「先古遗物」加 [red] 红字。


## v3.15（2026-12-20）瓦库的收藏战后卡死修复

- PickAncientRelic 的 EventOption.Relic(mutable clone) 先 ModelDb.GetById 回 canonical 再 Pick/ToMutable；修 MutableModelException→AfterCombatVictory 中断→战后卡死。


## v3.16（2026-12-20）瓦库的收藏红字范围更正

- 红字由「先古遗物」改为「你无法跳过你的遗物选项」：[red]你无法跳过你的遗物选项[/red]；块/11语同步。


## v3.17（2026-12-20）幸运方块＝面包三明治式合成 + 常态不进池

- 古怪的武器匣+古怪的破背包+古怪的旧机箱 → 消耗三件获得幸运方块；注册 SelectionExcluded 常态不进选择池。


## v3.18（2026-12-20）融合之锤+咖啡杯火堆卡死 + 敌方弱击文本

- 113/114 同持 0 选项：begin rest site postfix 完成 completionTaskSource，NRestSiteRoom._Ready 空选项 ShowProceedButton。
- 敌方弱击 H/块/11 语（relics+enemy power）→「给予[gold]虚弱[/gold]时，使其层数翻倍。」


## v3.19（2026-12-20）批次删牌 / 原初回归角色文本 / 单人联机筛选 / 升级文本footer

- 096 批量删牌只弹一次、Cook/融合者修复；075 三职业独立描述；081-083 单人过滤联机海克斯；升级类隐藏补卡句 + 原版选择页 footer；无限文本同步。


## v3.20（2026-12-20）稀世珍宝节点数 8→18

- E3→H3/块/11语 [blue]18[/blue]；ConvertNodes(...,18)；65%/双宝箱/1遗物不变。


## v3.21（2026-12-20）三火海克斯多人 per-local 兼容

- 072/073/074 改为仅本地持有者扩展可走点，非持有者走原版；原版随机票选。


## v3.22（2026-12-20）节点类海克斯多人同步审计 + 瓦库的契约修复

- 审计 map/node 类；VakuuContract ShouldAllowAncient 全队 gate、注入所有 holder 同步、候选稳定排序。


## v3.23（2026-12-20）本机概率/突发加物多人同步审计

- 112 小屋子改稳定药水加权 pick；029 新生之喜 BundleOfJoy 改稳定 PickDistinct；123 再来一杯等已 stable，无需改。


## v3.24（2026-12-20）小屋子文本 + 升级:新生之喜 额外先古卡

- 小屋子 112：H/11语同步为随机药水、随机牌、最大生命5。
- 新生之喜 029：原版 BundleOfJoy 照常生成无色牌，额外再稳定抽同数量先古卡；H 加「额外」。


## v3.25（2026-12-20）升级:新生之喜 改无色+先古混合池

- 029 改回单次 OnPlay 生成：原无色牌池并入可战斗生成先古牌池，按池占比有概率出先古；不再额外追加。
- 小屋子/新生之喜文本保持不变。


## v3.26（2026-12-20）升级:新生之喜 作用域审计

- 确认 029 混合池只挂在 BundleOfJoy.OnPlay，owner 本人持有才生效；无其它卡牌/玩家/无色生成路径泄漏；新增 scope 门禁。


## v3.27（2026-12-20 17:45）改表：注能 / 天灾法师 / 实验体 / 钢笔尖 / 最佳队友 / 寰宇之王

- 删注能首句；天灾法师 70% 回合结束、实验体 25%、钢笔尖 2 次、猎人最佳队友 1 敏 1 荆棘对所有人。
- 重复的 52 巫毒娃娃+ 改为 寰宇之王（储君，彩）：回合结束变化全部手牌（全职业池，仅本效果）→升级→全部打出；换解封王座图标。


## v3.28（2026-12-20 18:00）创造与匕首 术语同步

- 毒流牌→毒体系、辉星流牌→辉星体系：H、图标描述块、11语、类摘要同步；效果名单未改。


## v3.29（2026-12-20 18:10）创造与匕首 毒/辉星体系隔离

- 移除自己的毒/辉星体系（含遗物、锻造器、海克斯）；获得对方体系卡牌与海克斯（tagKey 隔离）。
- H 加「和海克斯」；卡池/商店过滤本体系牌；IsAvailableForPlayer 按 tag 屏蔽/放行。


## v3.30（2026-12-20 18:14）创造与匕首 稀有度改金 + 金色图标

- 068 稀有度 Prismatic→Gold；换金色同形图标 lethalTempoRune.png（致命节奏）；工作簿/图标库/说明同步。


## v3.31（2026-12-20 18:21）创造与匕首 辉星体系补入所有消耗辉星牌

- 23 张星耗牌并入 `RegentStarFlowCards`（与16张并集36），移除与卡池过滤同步；文本不变。


## v3.32（2026-12-20 18:35）068 敌方潘多拉交互 + 升级职业限权修复

- 068 遇敌方 PandorasBox 时让 otherPools 接管遭遇奖励（不叠旧 filter）；否则保持隔离。
- 升级:欺凌→铁甲战士；升级:新生之喜→储君（同题）；CharacterPools 45→47；C 列同步。


## v3.33（2026-12-20 18:43）文本严格对齐新增海克斯 H

- 075 per-character description canonical guard 修复；description_* 加职业前缀=H。
- 16 条 enemyDescription 对齐 H；补 124/125/126 缺失 description；验证全部 149 H。


## v3.34（2026-12-20 18:55）去除额外悬浮提示/页脚文本，严格只显示 H

- 清空全部 58 处 ExtraHoverTips（41 个非空，含 009 的手摇鼓/真言提示）；删除升级 selection footer patch。
- HoverTipFactory 0、selectionFooter 0；新增 round64 no-extra gate。


## v3.35（2026-12-20 19:17）E列文本对齐 + 原初回归隐藏职业前缀

- 修 10 条 E/H 不一致：10 九龙补9兽药；5升级补回「获得一张」；40 摇鼓/55 好奇/59 机械降神/104 飞翔之火按 E 精简；H/块/11语。
- 075 description_ironclad/silent/defect 去掉「铁甲战士：」等职业前缀；round65 gate。


## v3.36（2026-12-20 19:23）真.九龙之力 括号内容不显示文本同步

- E11 将九种兽药效果放括号→H/块/11语删九项明细，恢复摘要+H0费语句。


## v3.37（2026-12-20 19:31）斋戒 buff 图标 + 勤学精进 斩杀升级

- 135 斋戒 Power Icon/BigIcon 指向 StS1 Icon_Fasting → rzdiyFastingPower.png。
- 023 勤学精进 ApplyUpgrade 绕过 IsEnding 时 CardCmd.Upgrade 早退，补 ShouldOwnerDeathTriggerFatal。


## v3.38（2026-12-20 20:08）勤学精进展示、神格原版音效特效、手摇鼓、会员卡

- 023 勤学精进：升级后 EventLayout 原版随机升级展示（IsEnding 补 NCardUpgradeVfx）。
- 009 神格：StS1 原版 Divinity 音效（enter+loop）与 vfx 贴图重建 border/放射/眼/光晕。
- 手摇鼓：NInspectRelicScreen.UpdateRelicDisplay prefix 修未解锁；11 语 flavor 官方中文。
- 会员卡：E147 新文本同步 H/块/11语。


## v3.39（2026-12-20 20:20）尖端发明家跨阈值 + 生不如死/死期将至兼容

- 094：PenNib 跨阈值给 1 层「钢笔尖」next-attack ×2 buff（图标=PenNib 遗物图标）；19 种等值触发计数遗物跨阈值时停在阈值−1。
- 097+098：AsyncLocal conversion guard，单次施加只转换一次，避免 Doom↔Poison 无限嵌套。


## v3.40（2026-12-20 20:30）尖端发明家计数溢出防护 + 其它模组计数兼容

- 094：别名/字段去重、防 int 溢出、硬上限、负 DisplayAmount 回滚。
- 其它模组 ShowCounter 计数走同一反射；DisplayAmount 不变则自动撤销。
- 本包防护：TrueNineDragonPowerRune 的 9-bit mask 不盲加；NinjutsuTrainingRune 只加 SavedNinjutsuCount 并 6/10 阈值 clamp。


## v3.41（2026-12-20 20:38）尖端发明家 × 升级：钢笔尖 交互

- 148 在场：094 跨阈值写 AttacksPlayed=9（就绪位），不再授 PenNib buff。
- RzdiyPenNibPower 同击检测 PenNib 本就会双倍时返回1，防×4。


## v3.42（2026-12-20 20:55）尖端发明家 稀有度 金→彩 + 彩图标

- 094 rarity Prismatic；D126/块头/K列/底色同步 彩。
- 图标换历史 Prismatic「奇点AI」singularityAIRune.png；icon_assignment[125] + 历史库 usage 同步。


## v3.43（2026-12-20 21:10）会员卡/神格/手摇鼓/094 星系尘埃四修

- 会员卡 H147 等 E147 原句；115 商店 Setup prefix + FillSlot exact overload + saved-coord 兜底。
- 神格改 Sprite2D + ToSignal 手动帧循环（csc 无 Godot source gen，原 _Ready/_Draw 不回调）。
- PackDamaruInspectFix.cs 补入 rsp，Damaru 检视补丁首次编入 DLL。
- 094 移除 GalacticDust/TuningFork/JossPaper 的 >= clamp，修星系尘埃卡9。


## v3.44（2026-12-20 21:45）升级数据全审计 + 五条升级文本 E 对齐

- 17 张可升级自定义牌全部 OnUpgrade + 升级后描述：7 张旧牌改 DynamicVar 占位符；9 兽药新增升级（正面+2 / 翻倍类负面−1）。
- 五条升级文本按新 E 对齐并去掉隐藏括号内容。


## v3.45（2026-12-20 22:05）巨型产业/会员卡/异蛇精华三修

- 063 巨型产业：1 个先古位 + 原版普通位混售（非整店先古）。
- 115 会员卡：AfterObtained 直接包当前地图补特殊商店节点（中后期获取也可）。
- 026 异蛇精华：UI 抠丢弃不进 action，修复禁丢后卡死。


## v3.46（2026-12-20 22:15）敌我炸弹人同步 + 压片战争 金/3/金图标

- 玩家炸弹人：奇数回合结束给原版 TheBombPower(3→40)；敌方改用已损失HP%阈值。
- 压片战争：稀有度金、每张最大生命3、历史 Gold 生机迸发图标。


## v3.47（2026-12-20 22:20）压片战争 金/3 真正生效（补重编 DLL）

- 上一轮 catalog Gold/3m 已改但漏 csc，DLL 仍旧；本版重编译并反编译确认 Gold+3m。


## v3.48（2026-12-20 22:30）094 五轮书 / 吃不完的糖修复

- 五轮书：094 +2 跨5 立即补 Heal20 并写余数，不再卡4。
- 吃不完的糖：clamp threshold2 写1就绪 + 新 RzdiyLastingCandyPower 展示 buff，额外能力牌每次战斗触发。


## v3.49（2026-12-20 22:45）094 压制逻辑重写

- 删除其它模组 DisplayAmount 未变就回滚；异常才事务回滚。外部 DynamicVars 阈值通用推断 + VelvetChoker 计数 patch。


## v3.50（2026-12-20 23:05）094 随机4 / 088 风味 / 063+115 商店 NRE

- 094：RelicGrantCount 4。088：flavor 新句。115+063：115 特殊商店优先，115 过滤后补足 3 个 Shop 货位，修 NMerchantInventory NRE 卡死。


## v3.51（2026-12-20 23:25）孤注一掷 效果+文本同步

- 119：不再给 TheGambit 牌，改战斗开始无视人工制品施加 TheGambitPower；H/11语隐藏括号并改「效果」。


## v3.52（2026-12-21 11:55）永恒回响/同协共振 联机同步审计

- 显式 HarmonyPriority.High 固定 Echo postfix 与复视等的顺序；两符文 null-safe + 逐队友 try/catch + 日志。


## v3.53（2026-12-21 12:06）神圣共鸣 & 同类共享海克斯联机审计

- 神圣共鸣 GainMaxHp postfix 明确 Priority.Low（晚于 base），prefix High + Finalizer + 逐队友 try/catch/null-safe。
- 天灾法师/金币灿灿/003/005/047/133 逐队友隔离+null-safe；003/022/天灾重入锁改 AsyncLocal；133 NetId 排序；神圣树皮优先级显式。


## v3.54（2026-12-21 12:22）敌方海克斯悬浮多一栏 NOPE 修复

- 新增顶层 GetEnemyHexHoverTips postfix：扩展包 16 个敌方 hex 悬浮只保留主描述（旧 GetEnemyHexPowerHoverTipTypes 过滤实机未生效）。


## v3.55（2026-12-21 12:32）会员卡 + 极速追杀 进特殊商店死机修复

- 新增 NMerchantInventory.UpdateNavigation 前缀：特殊商店空 Entry 槽节点清理，修复空槽导航 NRE。


## v3.56（2026-12-21 12:44）幸运方块生成牌打出卡空中修复

- 040 bonus 改由 CombatState.CreateCard 生成（登记进 CombatState）；AsyncLocal 生成重入锁；审查同类生成入口。


## v3.57（2026-12-21 13:18）敌120/128 新效果+文本 & hover 过滤程序集修复

- 120 孤注一掷：敌方回合开始全体敌人 +格挡并获 TheGambitPower；11语文本更新。128 撵轧：敌人真获原版 CrueltyPower 50。
- PackEnemyHexPowerHoverFix：typeof(ModEntry) 绑定到官方 ModEntry 的误判修正为 PackEnemyHexPowerHoverFix.Assembly。


## v3.58（2026-12-21 13:26）炸弹人无 slot 不召唤 GasBomb 修复

- 无 slot 遭遇改 null slot 召唤 + NCombatRoom.PositionEnemies 自动重排；multibomb 防重叠；阈值/文案 50/25/15 已同步。


## v3.59（2026-12-21 16:20）幸运方块敌塞状态牌误触发修复

- 040 AfterCardGeneratedForCombat 改 creator==Owner 才生效，敌方塞状态（creator=null）不再升级状态/送 bonus；132 同补 creator 过滤。


## v3.60（2026-12-21 16:35）创意工坊上传材料整理

- 官方 ModUploader v0.4.0 放到 要求文档；新增一键上传助手（菜单 1 上传 / 2 审核 / 3 公开）；重写上传指南；更新 workshop.json/description.txt 到当前 180 海克斯状态。未实际执行上传。


## v3.61（2026-12-21 16:44）祸不单行 E 符号 / 耀变结晶可格挡 / 死灵诅咒永恒置顶

- 124 文案严格照 E 的 生成/获得/抽到；101 改 AfterCombatEnd（Player.AfterCombatEnd 清格挡之前）+ 去 Unblockable；死灵诅咒描述对齐 StS1 原版，加 Eternal 关键词并置顶。


## v3.62（2026-12-21 16:55）上传助手多模组化

- 上传助手改为 上传模组清单.json + 多模组选择菜单；支持 3 个模组、路径自动重新定位、A 添加新模组；需求方只需改清单 workspace。


## v3.63（2026-12-21 16:58）上传助手资料文件菜单

- 助手第二层菜单 8 → workshop.json / description.txt / image.png / mod_id.txt 直达入口，含换封面与生成 description.txt；新增文件位置速查。


## v3.64（2026-12-21 17:08）模组封面换弑神者

- workshop/image.png 中央图标 九龙之力 → 弑神者 rzdiyHex093Rune（512×512，154,097 B）；文字排版未动。


## v3.65（2026-12-21 17:22）上传助手导览图/字段表单

- 上传助手文件菜单新增 previews 导览图增改删、工坊字段中文表单、content 清单和上传日志；补全可查看可改内容。


## v3.66（2026-12-21 17:56）悬停卡图预览恢复

- 42 个引用具体卡牌的海克斯恢复 `HoverTipFactory.FromCard<T>()` 卡图预览（含斋戒、发掘、散热片、机械降神、死亡收割等）；删除 20 个旧空 ExtraHoverTips 覆盖，只保留卡图预览、不再恢复任何文字类额外提示。


## v3.67（2026-12-21 18:55）悬赏令/藏宝图兼容、跨角色守卫、热路径优化

- 悬赏令全幕生效（使用 AfterMapGenerated 传入的 map）；藏宝图 SpoilsActMap 与稀世珍宝/极速追杀/探索者/062/115 兼容（保 central Treasure 顺序）。
- 081/082/083/068/093 跨角色取得的官方专属海克斯效果修正：透明 transpiler 放行 14 类 16 个 effect 方法的 IsXPlayer 角色守卫，不改可用性池。
- 117/118/092 高频 UI getter 与 Power 图标加载做帧缓存/静态缓存。


## v3.68（2026-12-21 19:10）极速翻滚/强力护盾/宝藏发掘/金币灿灿/魔方同步

- 极速翻滚：此后以此法从抽牌堆顶弃掉的奇巧牌会打出（SlyDiscard AutoPlay）。
- 敌方强力护盾风味改为「以父之名」；敌方金币灿灿改 25%/40%/60%；敌方稀世珍宝改为第 1/2/2 个空箱。
- 宝藏发掘改为银稀有度，银图标采用「升级：未掘宝石」；魔方三张牌附带永恒且战后变化不受永恒影响。


## v3.69（2026-12-21 19:42）死灵之书每回合触发 / 宝藏发掘两火堆

- 死灵之书：第一张耗能≥2 的攻击牌连续打出两次，触发由每场战斗一次改为每回合一次（按持有者回合号懒清零，含额外回合）。
- 宝藏发掘：本层额外火堆节点由 3 个改为 2 个。


## v3.70（2026-12-21 19:52）宝藏发掘回金·三层篝火 / 层级兼容

- 宝藏发掘改回金稀有度，图标恢复金牌顾客（GoldCardCustomerRune），描述「本层额外增加 3 层全是篝火的节点」。
- 062 追加三层 RestSite（泛化 layer helper）；极速追杀 2 层 Elite → 3 层 RestSite → 会员卡商店顺序；修复 115 的 RzdiyExtraShopActMap 阻止极速追杀/062 地图刷新的兼容问题。


## v3.71（2026-12-21 20:26）宝藏发掘两层篝火 / 修复加载失败

- 宝藏发掘层数由 3 层改为 2 层全是篝火的节点。
- 修复 variant manifest 与 DLL hash 不同步导致 Loader 拒绝加载的问题（现已四处 manifest 与 DLL sha 一致）。


## v3.72（2026-12-21 20:40）礼炮齐鸣目标改为所有单位

- 礼炮齐鸣（133）：20 伤害/20 格挡不变，目标由所有玩家改为全部存活单位（含敌人/宠物召唤物），联机固定排序执行。


## v3.73（2026-12-21 20:48）礼炮齐鸣数值 15 / 25

- 礼炮齐鸣（133）：对全部存活单位造成 15 点伤害，再给予 25 点格挡（原 20/20），目标集合不变。


## v3.74（2026-12-21 21:05）配置筛选「角色拓展」归类

- 新增池键 CHARACTER_EXTENSION「角色拓展」：54 条角色专属玩家海克斯单独归类（47 条批次 + 7 条初始），其余仍在拓展包。
- 新增 11 语 relic_collection 的 HEXTECH_POOL.CHARACTER_EXTENSION 标签。


## v3.75（2026-12-21 21:13）宝藏发掘 1 层 + 海克斯遗物标签隔离

- 宝藏发掘（062）本层额外篝火层 2→1；挖掘池新增 IsHextechManagedRelic 过滤，彻底隔全部海克斯标签遗物（含外部拓展包事件遗物）。


## v3.76（2026-12-21 21:20）敌方认知偏差改为拿到就触发

- 036 认知偏差不再挂 AfterRoomEntered；改由 SetMonsterHexesForAct postfix 在 035 本次新获得时立即执行。
- 修复重启房间/QuickSL/读档重进同一房间重复变牌（多赛牌）的兼容性问题。


## v3.77（2026-12-21 21:30）日志排查：Power 图标 Missing sprite 修复

- 32 个自定义 Power 的 power_atlas Missing sprite 告警：PowerModel.Icon/BigIcon 改为 HarmonyPrefix 全量映射，不再走原 getter 的缺失告警/占位图。
- 日志中 Rzdiy 无异常栈；412 !is_inside_tree 与 4 InvalidOperationException 为 STS2Mobile 环境资产加载栈，未改官方/手机实现。


## v3.78（2026-12-21 21:37）宝藏发掘商店遗物检查

- 核对：RelicRarity.Shop 31 种本就在 ModelDb.AllRelics / BuildDigPool 候选内；无 Shop 排除。
- 加固：BuildDigPool 显式 Shop 并集去重 + `dig pool built total/shop` 审计日志。


## v3.79（2026-12-21 22:08）重修角色分类：各角色下显示「额外拓展包」区域

- 撤销 v3.74 的 CHARACTER_EXTENSION 新筛选：54 条角色专属回各自角色分类筛选；角色筛选中按来源分「本体 / 额外拓展包」两组。
- 已删除 11 语 HEXTECH_POOL.CHARACTER_EXTENSION 文案；通用/多角色仍为「拓展包」。


## v3.80（2026-12-21 22:31）数值/稀有度/图标/效果同步

- 忍术修炼 3/5 计数；蛇吞象 8%；能量汲取 2 次；瓦皮 50 HP + 新风味。
- 全神贯注→金（超强大脑图标）；西西弗斯→银（升级：永恒铠甲图标）；敌方认知偏差 036 在所有玩家均为故障机器人时不出。


## v3.81（2026-12-21 22:44）图标 ctex 重导入修复

- 修复 round110 西西弗斯白银图标未进 PCK：PNG 已换但 Godot `.ctex` 旧缓存未重导；执行 `--import` 重打 PCK 并逐像素验证。
- 050 全神贯注金图标同因未同步，一并修复。


## v3.82（2026-12-21 22:56）文本对齐 E 列

- 自动防御：若你没有格挡 → 如果没有格挡（141/152 及 11语）。
- 敌方撵轧：删掉自行扩写的残酷效果第二句，只留「所有敌人获得50层残酷」。


## v3.83（2026-12-21 23:17）弑神者 093 毒/灼烧/灾厄击杀兼容

- 毒与 HextechBurnPower 刚好扣到0的击杀按 Applier 归属计入；OverkillDamage>0 仍排除。
- 灾厄 Doom 秒杀由 AfterDiedToDoom 补记（CombatId 去重，不清 pending）；普通 Burn 卡自伤不触发。


## v3.84（2026-12-21 23:28）灾厄秒杀溢出判断收紧

- 弑神者 093 的灾厄秒杀只在 Doom.Amount == CurrentHp 时计入无溢出；DoomKill 入口 prefix 捕精确 CombatId，AfterDiedToDoom 仅 exact 才发奖，超额灾厄不算。


## v3.85（2026-12-21 23:42）弑神者四来源审计 + 100% 持有者归属

- 炸弹/历石/荆棘/充能球 exact kill 已可触发（dealer=持有者）。
- DoT 归属严格化：所有正向 PowerReceivedEntry.Applier 必须全属持有者/宠（NetId）；队友叠加或他人来源不算。


## v3.86（2026-12-21 23:52）敌方孤注一掷 120 数值同步

- 每回合开始敌方格挡 25/40/60 → 25/45/100；H/block154/11语三键同步。


## v3.87（2026-12-22 00:03）弑神者：“给予过”归属 + 精确毒/灼烧来源

- 不再要求 100% 独占：持有者给予过毒/灼烧/灾厄，且该效果刚好击杀 → 生效；从未给过不算。
- 灼烧按 HextechBurnPower.IsResolvingDamage、中毒按 PoisonPower.Trigger depth 精确识别；排除 HextechNextTurnDamagePower 误认。


## v3.88（2026-12-22 10:20）大奖空中 NRE / 弑神者战后发奖 / 小屋子失物盒式同步

- 瓶装风暴 `AfterCardEnteredCombat` 对生成牌 `DeckVersion==null` 判空（修复 升级：大奖 停在半空）。
- 弑神者所有 qualifying 击杀与 Doom 统一 `AfterCombatVictory` 发奖，避免多怪时 mid-combat AfterObtained 的获牌/附魔上下文问题。
- 小屋子 112：改为 LostCoffer 式 CardReward 3选1 + PotionReward；H/块/11语同步。


## v3.89（2026-12-22 10:55）炸弹人多怪 GasBomb 堆屏修复

- 同时最多 1 只气态炸弹；无 slot 遭遇召唤后补调原版 AdjustCreatureScaleForAspectRatio 并刷新导航。
- E/H/块/11语补「场上最多同时存在1个气态炸弹」。


## v3.90（2026-12-22 11:05）炸弹人每场1个 GasBomb + 蛇吞象 5%

- BombardierEnemyPower 用 CWT per-combat Summoned 限制每场战斗最多1个 GasBomb（防反复补召导致越屏）。
- 蛇吞象 065 PoisonPercent 8m→5m；H/块/11语 5%。


## v3.90（2026-12-22 11:05）炸弹人每场1个 GasBomb + 蛇吞象 5%

- BombardierEnemyPower 用 CWT per-combat Summoned 限制每场战斗最多1个 GasBomb（防反复补召导致越屏）。
- 蛇吞象 065 PoisonPercent 8m→5m；H/块/11语 5%。


## v3.91（2026-12-22 11:30）炸弹人撤销每场1只 + GasBomb 死亡右移补偿

- 恢复同时最多1只、死后可再召；新增 CWT 记录本海克斯 GasBomb 召唤左移量，AfterDeath 把 enemyContainer 右移回同距离。
- 炸弹人描述回退 round120；蛇吞象 5% 保留。


## v3.92（2026-12-22 11:55）稀世珍宝 Quest 跨层修复 + 悬赏令/会员卡兼容

- RareTreasureRune 按幕保存双宝箱坐标，AfterMapGenerated 清旧 Quest 标签，IsDoubleTreasureChest 校验 act/coord/Treasure/星标；不碰 SpoilsMap。
- 悬赏令 069 存已领坐标 + 清旧标签；会员卡 115 SavedActMap 复用原 Shop / 归一 holder。


## v3.93（2026-12-22 11:30）好奇 银→金 + 对应黄金图标

- RzdiyHex024Rune 稀有度 Silver→Gold；图标换历史 Gold `colorDiscoveryRune.png`（同构图的色彩发现金色版），reimport 后重打 PCK。


## v3.94（2026-12-22 11:40）回调 好奇：金→银 + 对应白银图标

- RzdiyHex024Rune Gold→Silver；恢复历史 Silver 图标 `collectorRune.png`（收集者，与 colorDiscovery 同构图白银版），重导 ctex 后 PCK 回到 round123 状态。


## v3.95（2026-12-22 11:50）感染棱柱触发加固 + 联机专属 4 枚 UI 可见

- 查证 InfectedPrismRune 已有 AfterCardPlayed；看不到因旧规则把 4 枚联机专属在非联机配置/图鉴/检视隐藏。现取消 UI 隐藏，仍仅联机可选；感染者触发加 NetId/Side 判定、新 Blocking context、cardSource、Info 日志。
- 全 180 审计 164 player 类全存在且注册、16 enemy 全映射，无漏类。


## v3.96（2026-12-22 12:00）功能饮料×纯粹主义者 无限递归保护

- 功能饮料 091 的获得能量→抽牌 × 纯粹主义者（抽牌→能量）无限递归：加 AsyncLocal 嵌套深度（按 NetId 分桶）；depth≥1 停止抽牌并以抑制方式给 99 能量，finally 还原。
- 保留正常 091 流程，不改官方 Purist/HextechDrawRequest。


## v3.97（2026-12-22 12:40）实验体 4→5 房间；亡灵契约师·最佳队友 骸骨军团+

- 实验体 RoomsPerTail 5m，11语/H/块/备注 4→5。
- 最佳队友（RzdiyHex006Rune）低血量条件分支 LegionOfBone 改为 upgraded:true，hover 加 LegionOfBone+，11语/H/块 改 骸骨军团+。


## v3.98（2026-12-22 13:30）真.铁斩波 动态出现条件

- 牌组无打击或没有可附魔打击时，真.铁斩波 071 不进选择池（与 AfterObtained 同判定）；081/082/083 的跨角色解锁不再误放行通用 071。


## v3.99（2026-12-22 13:45）痛苦永存×蓝烛药箱×死灵诅咒 消耗→回手

- 125 不再静默取消消耗/不删 Exhaust 关键词：正常进消耗堆并触发全部消耗时效果，AfterCardExhausted 整链后回手。
- 死灵诅咒自己的回手接受 130 重打等已移堆场景（Pile!=null 且非 Hand 即回手）。
- 蓝烛药箱官方实现不改，所有 CardCmd.Exhaust 来源统一交互。


## v4.00（2026-12-22 15:30）boss 前火堆 + 第二次进入火堆 + 弑神者非爪牙

- NMapScreen 末行快路径 postfix：072/074/062 的 boss 前火堆候选恢复；073 不破坏 Boss。
- 允许重访已访问地图坐标（AddVisitedMapCoord 前缀追加）：第二次进入火堆可重新获得选项/房间效果且地图继续向前/向后。
- 弑神者 093 仅非爪牙敌人且无溢出：Fatal 同款 ShouldOwnerDeathTriggerFatal 判定；Doom 路径预记录 nonMinion；H/块/11语同步。


## v4.01（2026-12-22 15:50）尖端发明家计数门禁 / 苦无手里剑锁镰 / 棱光残块二选一×2

- 094：HextechRelicBase（全部海克斯+锻造器）不再被 +2；候选池补 Kunai/Shuriken/Kusarigama；跨 3 阈值立即触发效果并写余数归零。
- 082 棱光残块：两轮金品级其他角色专属海克斯 2 选 1；H/块/11语同步。


## v4.02（2026-12-22 16:05）尖端发明家 全计数遗物跨阈值触发

- 为 15 类阈值计数遗物补上「+2 跨阈立即触发原版效果 + 余数归零」；threshold−1 兜底仅 PaelsWing；BrilliantScarf 状态位、LastingCandy 奇数臂。


## v4.03（2026-12-22 18:00）敌方孤注一掷 格挡 25/45/120

- 三档格挡 25/45/100→25/45/120；代码注册/11语/H/块/round116/87 gate 同步。


## v4.04（2026-12-22 22:40）联机数值不同步修复：CombatTracking restore 护栏

- 战斗中临时 RunState.FromSerializable 会经共享 `_runContext` 把 live CombatTracking Clear；现已 prefix 跳过战斗内 Restore，修复敌方海克斯 121/042 数值翻倍与 Porcupine 计数丢失导致的 StateDivergence。


## v4.05（2026-12-22 23:02）瓦库收藏可重复 / 愚者跨角色守卫 / 094 计数审计修复

- 025 可从完整先古池重复获取；跨角色补 Fool 守卫扫描与角色池；049 等归类修正+STRIKE_/DEFEND_ 兜底。
- 094 确认 5 个 ShowCounter 海克斯被门禁保护，并修 PollinousCore 余数、LetterOpener 晚补2、PaelsLegion 冷却、DeclaredOnly、JossPaper/SilverCrucible 等计数副作用。


## v4.06（2026-12-22 23:10）尖端发明家 094 × 音叉/金纸 堆层修复

- TuningFork/JossPaper 加入 094 跨阈即时补发并写余数，不再出现 18/33 层；GalacticDust 保持不 clamp。


## v4.07（2026-12-22 23:30）探索者×双Boss 地图卡死修复

- 所有 Boss 前插行改图（探索者/极速追杀/宝藏发掘/115）同步移动 SecondBossMapPoint；修复第二 Boss 坐标与主 Boss 撞车后投已访问坐标导致地图点不动。


## v4.08（2026-12-22 23:42）瓦库的收藏 025 跨幕失效修复

- 记录获得时所在 Act，仅在当前幕发先古遗物与锁遗物跳过；旧档用 FloorAddedToDeck 推断。


## v4.09（2026-12-22 23:50）死亡证明 010 三页自选 309 候选断线修复

- 候选 >64 改两段官方同步（分组代表 ≤64 → 组内 ≤64），修复 ModelId payload count must not exceed 64（309）导致的 AppInternalError 断线。


## v4.10（2026-12-22 00:00）瓶装风暴/敌我认知偏差 固有持久化 + SavedCosplayInnateMarker net-ID 修复

- 新增 SavedCosplayInnateMarker 的 180 自备 [SavedProperty] 占位载体（修 multiplayer save validation failed / 重连丢固有）。
- BottledStorm 补 TrackPersistentInnate + 战斗恢复；035 认知偏差 Transform 结果判空。


## v4.11（2026-12-23 11:45）工坊审核合规：去 Loader 扁平包

- 工坊审核 rule1/rule3 被 loader 的 DllImport dlopen 与 LoadFromAssemblyPath 触发。workshop/content 改 flat（json+dll+pck），manifest 增 dependency HextechRunes 0.10.6 保证加载顺序；模组代码未改。


## v4.12（2026-12-23 11:55）成品归入 mod 分类 & 删除重复旧 zip

- 唯一成品：`要求文档\模组分类\海克斯大乱斗_rzdiy180拓展包\HextechRunesrzdiy180_0.10.6.zip`。旧 loader zip 已删。


## v4.13（2026-12-23 12:00）最新成品 zip 直接放要求文档顶层

- 唯一 zip 已从模组分类目录移到 `要求文档\HextechRunesrzdiy180_0.10.6.zip`。


## v4.14（2026-12-23 12:45）Android 启动卡死修复：批量登记快通道

- 136 条 + 28 条玩家海克斯逐条 public API 的全量 AbstractModel 扫描 → 整批一次 ModelId 校验 + 内部登记链；无法用自动回退。DLL 573,952 B / sha `1aa7f11e…d6d6c`；PC harness batch 2.9s→0.06s。


## v4.15（2026-12-23 13:25）敌方 048 谁选的硫磺！新 E80：效果+文本同步

- 玩家回合起：所有玩家+2力量；实际获得人数 n → 所有敌人+n×(0/1/1)（原为敌方回合全体敌人+2后敌全体n×）。11语3键/H80/块79/PCK 全同步。DLL 574,464 sha ce2e37ff；PCK 7,786,012 sha 78a4584e。


## v4.16（2026-12-23 13:40）强力护盾 139/140 兼容

- 同时在场不再靠隐式顺序：139 让位给 140（≥16→15，<16 保持）；140 加 IsLeadInstance。无无限循环，删了 16→15 双改。DLL 574,976 sha 3d1fab54；PCK 不变。


## v4.17（2026-12-23 18:20）适配官方 HextechRunes 0.11.0

- 对齐 0.11.0：`CompleteStageAsync` 第一参从 RunState 改 StageSelectionSession → 两处地图刷新 postfix（`PackMapRuneRefreshPatch`、115 的 MapRefreshAfterSelectionPatch）改 `__0/__2` 位置接参并反射 `session.Run`（`GetSessionRun`）。
- 官方 0.11.0 的 `HextechMayhemModifier.DeepCloneFields` 已修「战斗内临时 FromSerializable 共享 _runContext → CombatTracking 被 Clear」根因：退役 round135 的 `PackCombatTrackingRestoreGuard`（不再挡住本体新行为）。
- manifest 版本/依赖 min_version 升 0.11.0。


## v4.18（2026-12-23 18:50）登神长阶 × 佩尔之牙 × 随机降级 / 固有 兼容

- 修：092 被潘多拉/质变移除后历史高等级牌遇随机降级（镜中倒影/Wongo/敌方升级）`DowngradeInternal` 会抛 InvalidOperationException。无092时 `MaxUpgradeLevel` 以当前等级为上限 + 降级前缀 `DowngradeGraceDepth` 窗口放行。
- 去掉 092 getter 的 `Godot.Engine.GetProcessFrames` 缓存（直接查遗物）。
- 0.11.0 的 PaelsTooth CosplayInnate hook 已覆盖 035/036；092+PaelsTooth（level5→存→读→升6）、固有 PaelsTooth 往返+升级+降级，实测通过。DLL 574,464 sha 1f30314a；PCK 3bea 不变。


## v4.19（2026-12-23）尖端发明家 094 × 锁镰 Kusarigama 超数复核

- 复核结论：不会出现音叉/金纸式超数。锁镰自 round132/133 已在 `IsCounterRelicCandidate`、`TryGetCounterClamp`（AttacksPlayedThisTurn=3）和即时触发 dispatch 中；触发写余数、显示为 `AttacksPlayedThisTurn % 3`，0..39 全状态枚举触发次数与“原版再打2次攻击”一致。本轮无 DLL/PCK/zip 变更。


## v4.20（2026-12-23）金币灿灿：所有玩家（含自己）额外获得金币

- 修复 `GoldRichesRune` 只给队友、`Where(other => other != Owner)` 排除自己的问题（设计稿 notes 明确“含你”）；单人/事件/升级:我的小钱钱 的“金币不生效”现象一并解决。
- 收款人改为全部存活玩家（含 Owner，按 NetId 排序）；`ShareGoldGuard` 防重复/循环。
- 新增 `GainGold` Harmony prefix 入账前余额兜底（`ModifyGoldGained` 缺席时仍可记账）。
- 6/6 探针测试 PASS；77/77 Harmony 类；DLL 574,976 sha 15dd7015；PCK 3bea 不变；108 validators PASS。


## v4.21（2026-12-23 19:15）创意工坊上传

- 已用官方 ModUploader v0.4.0 上传更新到工坊物品 3860293757（public）。
- uploaded_content 新哈希 `908c34aad554f607e830fce8164ef4d42e216f8c0f38f45f70035aa797b03413`；content DLL `15dd7015…`。
- 首次/3 次 status 查询均 Not seen yet（等待审核），未改 visibility。

## v4.22（2026-12-23 21:20）数值/文案同步 + 老效果补奥斯提

- 炸弹人（玩家）：E28 去掉「奇数回合」→ 每回合结束给 1 层 TheBombPower；改 `PlayerCombatState.TurnNumber` 防同回合重入（额外回合同 RoundNumber 不再被吞）。
- 有形幸运：名称「有型幸运」→「有形幸运」，金币底线 300→400；分裂金币：每层收益 8%→12%；撵轧（联机）：「所有人」→「所有玩家」；冠军腰带 H/zhs 按 E32 截图改为「每当你给予[blue]1[/blue]层[gold]易伤[/gold]时，会再附带[blue]1[/blue]层[gold]虚弱[/gold]。」。
- 奥斯提：RzdiyHex003 的临时敏捷/荆棘、RzdiyHex047/048 的力量改由 `combatState.Allies` 遍历（含 Osty 等玩家侧宠物，IsAlive + NetId→CombatId 排序）；003 临时敏捷补宠物到期清理（跟随主人参与的回合末），避免 Osty 永久敏捷；127 的 `dealer.Side==Player` 与 133 的 `Creatures` 原本已覆盖。
- 你强化不过我（055）：E87 改为「回合开始时所有玩家获得两点敏捷」→ AfterPlayerTurnStart 给 combatState.Players（存活、按 NetId，含 Owner）各 +2 敏捷；敌人 +1 力量不变；H87/块86/11语同步。归类改为联机专属（C87 通用（联机专属）→ IsRoleAllowed=>IsNetworkMultiplayer，RzdiyHexCrossCharacterSupport.MultiplayerOnlyTypes 加 055）。
- 清仓大甩卖（089）：E121 普通货物折扣 70%→80%：`DiscountMultiplier` 0.3m→0.2m；H121/块120/11语同步。
- 11 语本地化、H/块/图标与描述/历史图标库/改动记录/填写规范同步；PCK 7,786,108 `977b4123…`；DLL 577,024 `240b670b…`；zip 6,979,481 `688fdc47…` / flat 6,960,480 `d5a77bb5…`。
- 验证：全 110 validators PASS（round156）；官方 ModUploader 上传成功（item 3860293757，最终 uploaded_content `9a2b90ad…`，状态待审核）。

## v4.23（2026-12-23 22:05）多人 025 state divergence 修复 / 055 联机专属 / 089 80%

- 多人 desync 根因：`RzdiyHex025Rune.SavedActiveActIndex` 用 `[SavedProperty(SaveIfNotTypeDefault)]` 且属性初值 -1；第 1 幕获得时 AfterObtained 写入 0，但 0 是 int 类型默认值被省略序列化，对方收到后字段回落为 -1 → 回合开始 checksum 不一致。日志 state dump 唯一 diff 正是 `RELIC.RZDIY_HEX025_RUNE Props: SavedActiveActIndex=-1` vs 空。
- 修：025 改 `SaveIfNotPropertyDefault`（与属性默认 -1 比较，0 会序列化）；旧存档推断分支不再回写字段（只读计算，避免新的跨端写入差）；同型 `RareTreasureRune.SavedDoubleTreasureActIndex`、`RzdiyHex069Rune.SavedBountyActIndex` 一并改。092 登神长阶与本差异无关（dump 其余全同）。
- 055 你强化不过我：E87 所有玩家 +2 敏捷；归类 C87 改「通用（联机专属，括号文本不显示）」→ `IsRoleAllowed => IsNetworkMultiplayer()`、`RzdiyHexCrossCharacterSupport.MultiplayerOnlyTypes` 加 055、块86头同步。
- 089 清仓大甩卖：E121 最终 80%，`DiscountMultiplier` 0.3m→0.2m；H121/块120/11语同步。
- `PCK 7,786,108 977b4123…`；`DLL 577,024 240b670b…`；zip 6,979,481 `688fdc47…` / flat 6,960,480 `d5a77bb5…`。全 110 validators PASS；ModUploader 上传成功，uploaded_content `9a2b90ad…`。
