# 更新日志
## 0.1.67

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【天灾法师：召唤血量池与回合结束扣血扩展到所有玩家（每人独立池，各自的奥斯提按同一逻辑结算）】
- **需求/改动**：按用户要求「天灾法师的扣血效果对队友的也生效，逻辑与自己的相同」，将上一轮仅持有者自己的奥斯提入池并扣血的实现，扩展为每名玩家独立血量池：每位玩家用自己的奥斯提通过本海克斯实际获得的整数召唤值入池；玩家回合结束时，每位结束本回合的玩家按与持有者完全相同的公式（池保留 floor(池×20%)，从自己的奥斯提当前生命扣除池减少值）结算。
- **实现**：`CalamityMageRune` 将单个 `_summonHpPool` 替换为 `Dictionary<ulong, decimal> _summonHpPools`（key=玩家 NetId）；`AfterCurrentHpChanged` 仍令所有存活玩家（按 NetId 排序）获得等量召唤并捕获 `SummonResult`，任一玩家自己的奥斯提实际获得召唤（`summon.Creature != null`）时按 `PoolGainFromSummon`（实际召唤值向下取整）累加到该玩家自己的池（新增 `PoolAfterSummon`）。`BeforeTurnEnd` 不再只处理持有者：按原版玩家侧回合结束口径，正常回合结算全体玩家，额外回合只结算 `CombatManager.Instance.PlayersTakingExtraTurn` 中实际结束该回合的玩家（持有者优先，其余按 NetId）；每位玩家用自己的池与自己的奥斯提结算，无池跳过。`BeforeCombatStart` 清空全部池；`AfterDeath` 在持有者实际死亡时清空全部池、玩家/其奥斯提实际死亡时清空对应玩家池（免死保护不提前清）；日志带 `player=<NetId>`。
- **规则边界**：仅持有者符文授予的召唤进入各自池；每人池跨回合保留剩余 20% 并继续按每次结算衰减；入池 floor 与 80%/20% 公式不变；未获得召唤的玩家池为 0 不扣血；若扣血导致某玩家奥斯提死亡，该玩家池立即清空。额外回合中仅队友结束额外回合时，因 `HextechRelicBase` 的参与者守卫，持有者符文不触发，不结算任何池，待下一正常回合结束统一结算；持有者自己的额外回合只结算实际结束该额外回合的玩家。
- **文本与工作簿**：11 语 `CALAMITY_MAGE_RUNE.description` 更新为「所有玩家的奥斯提各自失去通过该海克斯获得的召唤值 80% 的生命；每次结算后各自的召唤值剩余 20%（向下取整）」口径；工作簿 H20、图标与描述块 B22 同步；E20 保持用户改动；J20 追加 round259；改动记录新增第 356 行。
- **验证**：build 0 警告 0 错误；tests 通过（更新 `CheckRound258Rules`；新增 `CheckRound259Rules`：每玩家池字典/非 owner-only 接线、`PoolAfterSummon` 矩阵与双玩家池模拟、正常/额外回合结算集合与顺序、逐玩家死亡/奥斯提死亡/持有者死亡重置、11 语新文案与 80%/20%；旧回归通过）；validator 通过；PCK 重打包/verify 46 plain / 262 image，嵌入清单 0.1.67 仅 1 处、旧 0.1.66 0 处；`models/patches/vanilla` 快照保持 309/251/174。**未实机、未 2P 实测 0.1.67**。
## 0.1.66

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【天灾法师：新增专属召唤血量池；回合结束保留 20%（向下取整），并从奥斯提当前生命扣除池减少值】
- **需求**：按工作簿 E20 最新改动，天灾法师仍为「每当敌人失去生命时，所有玩家获得等量召唤」；回合结束不再按奥斯提最大生命 70% 扣血，而是为天灾法师获得的召唤值建立专属血量池：回合结束时池生命 ×0.2（向下取整），并从奥斯提血量扣除等同于池减少值的生命。
- **实现**：`CalamityMageRune` 新增 `_summonHpPool` 血量池与 `OstyHpLossPercent = 80` 数值；敌人失去生命时仍令所有存活玩家（按 NetId 排序）获得等量召唤，并保留 `Summoning` 重入守卫与「仅持有者自己的奥斯提承担代价」的旧语义。仅当持有者自己的奥斯提实际获得召唤（`SummonResult.Creature != null`）时，按 `floor(SummonResult.Amount)` 计入持有者血量池（与 Osty 最大生命/治疗的整数截断一致，非正值不入池）。回合结束时：池为空则跳过；无存活奥斯提则清池跳过；否则池保留 `floor(池×20%)`（即损失 80% 的向下取整余数），通过不可格挡/无来源 `CreatureCmd.Damage` 从持有者奥斯提当前生命扣除 `池−保留`，并把剩余 20% 写回池中跨回合保留、继续与新召唤累加并按每次结算继续衰减（例：10→2 扣 8；下回合无新增时 2→0 扣 2；连续无新召唤总损失等于总获得）。战斗开始、实际持有者或奥斯提死亡（非免死）、回合结束无存活奥斯提时重置池；新增 `[CalamityMage]` 日志记录入池结算与重置。
- **文本与同步**：11 语 `CALAMITY_MAGE_RUNE.description` 更新为「失去通过该海克斯获得的召唤值 80% 的生命；每次结算后该召唤值剩余 20%（向下取整）」口径；工作簿 H20 与图标与描述块 22 同步同一文案；工作簿 E20 保持用户本轮改动不变；J20 追加 round258 备注；改动记录追加第 355 行。
- **验证**：build 0 警告 0 错误；tests 通过（新增 `CheckRound258Rules`：80% 常量与旧 70% 清理、入池 floor 矩阵、结算 retained/loss 矩阵与守恒、跨回合 10→2→2→0 衰减、源码接线/顺序/重置时机、11 语均含 80%/20% 且无 70%）；validator 通过；PCK 重新导入/打包/verify；`models/patches/vanilla` 快照保持 309/251/174。**未实机、未 2P 实测 0.1.66**。
- **边界说明**：仅持有者自己的奥斯提进入血量池并承担扣血；队友仍获得召唤，但不进入持有者血量池、也不扣队友的奥斯提。池跨回合保留 20%，非一次性只扣 80% 后清空。入池按实际召唤结果的整数向下取整；若后续要求按原始召唤值或清空池，可再调整。
## 0.1.65

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【一代卡图：修复多次刷新后卡图空白、标题被丝带遮挡；机械降神：先消耗自身再生成奇迹，避免手牌近满时误入弃牌堆】
- **一代卡图（是否启用一代卡图）**：根因是 `Gen1CardArtOverlay.MoveBefore` 每次 `UpdatePortrait` 都把三层 `MoveChild` 到锚点当前索引；Godot 的 `MoveChild` 按「先移除、再插入」解释索引，层已紧邻锚点前时会被翻到锚点后，下一次刷新又翻回。`UpdatePortrait` 会在 `_Ready`、Model 赋值、`UpdateVisuals` 等路径多次调用，偶数次刷新后背景层盖住 `PortraitCanvasGroup`（卡图空白）、丝带盖住 `TitleLabel`（标题不可见），与用户截图一致。修复：新增 `MoveBeforeTargetIndex`（层在锚点前用 `anchorIndex - 1`、在锚点后用 `anchorIndex`，紧邻时原地不动），保证任意次刷新后背景始终在 `PortraitCanvasGroup` 前、边框在 `OverlayContainer` 前、丝带在 `TitleLabel` 前。0.1.50 的一代分层素材/映射、隐藏原版外框/肖像框/标题丝带、保留类型文字与标题下移 12px 均不变；19 张卡与 18 张素材未改。
- **机械降神（Deus Ex Machina）**：现象为抽到机械降神时奇迹有时进入弃牌堆。根因是原版 `CardPileCmd.Add` 在目标手牌已达上限 10 张时会把生成牌改投弃牌堆；旧实现先加 2 张奇迹、后消耗自身，机械降神自己仍占一个手牌位，手牌已有 8～9 张（抽到后 9～10 张）时就会溢出。修复：`AfterCardDrawn` 先确认确实抽入手牌（`Pile?.Type == PileType.Hand`），先 `CardCmd.Exhaust` 成功后再生成并加入奇迹；消耗失败或战斗结束则不再生成。抽到后手牌 ≤9 且消耗没有触发其它补牌/抽牌占位时，两张奇迹都能进手牌；抽到后已满 10 张时仍按原版上限溢出 1 张；燃烧木棍/黑暗之拥等消耗触发效果可能重新占位。新增 `DeusExMachina` 日志记录实际被原版手牌上限转入弃牌堆的奇迹数量。
- **快速 SL / 皮皮倒带核查**：反编译 QuickSL 1.9.2 与 Rewind 0.26.21：QuickSL 仅保存/重载 `SerializableRun`（当前局存档不序列化战斗牌堆），Rewind 通过 `NGame.LoadRun` + 动作回放，二者均没有直接把奇迹移入弃牌堆的代码；QuickSL 的 `DrawCardPatch` 仅记录公平模式。最新 0.1.64 日志的 4 次 QuickSL 重载未见牌堆异常；问题由上述本包生成顺序 + 原版手牌上限造成，与两模组无直接因果。修复后的手牌判定也避免外部重载/回放时在非手牌状态重复触发。
- **验证**：build 0 警告 0 错误；tests 通过（新增 `CheckRound257Rules`：MoveChild 索引语义、按真实 CardContainer 层序模拟 6 次刷新稳定、截图卡幻影杀手映射/素材、Deus 执行顺序与手牌上限矩阵；更新 Round256/旧回归均通过）；MegaDot 4.5.1 离线 harness：旧直接 `MoveChild` 在第 2/4 次刷新翻转层序，修复算法 1～4 次均稳定，`HARNESS PASS`；validator 通过；PCK 重新导入/打包/verify；`models/patches/vanilla` 快照保持 309/251/174。**未实机、未 2P 实测 0.1.65**。
## 0.1.64

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【同步敌方「超前消费」3/4/5 与敌方「蛇吞象」生命上限 5%；「冥想」默认禁用】
- **敌方「超前消费」（044）**：按工作簿 E76 最新数值，每幕价格翻倍的属性锻造器数量由前 2/3/4 个改为前 **3/4/5** 个。`RzdiyHex044EnemyPower` 的实际判定与敌方海克斯注册档位同步改为 3/4/5；11 语 `rzdiyHex043Rune.enemyDescription`、工作簿 H76 与图标与描述块 78 同步更新。玩家「超前消费」（043）的每店最多 5 个与 0 费不变。
- **敌方「蛇吞象」（165）**：按工作簿 E198 最新数值，实际结算由玩家最大生命值 4% 改为 **5%** 的中毒（`PoisonMaxHpPercent = 5m`，仍按 `floor(最大生命 × 5%)`、至少 1 层）；11 语 `RZDIY_HEX165_ENEMY_RUNE.description` 与 `rzdiyHex165EnemyRune.enemyDescription`、工作簿 H198 与图标与描述块 200 同步。触发条件（每场战斗敌方首次造成伤害）与给予对象不变。
- **「冥想」（147）默认禁用**：注册改为 `PlayerRuneFlags.Disabled`，新配置默认不启用；已有 `rune_config.json` 的玩家启动时由 `HextechMeditationDefaultDisable` 一次性把 `RZDIY_HEX147_RUNE` 加入 `disabled_player_rune_ids` 并保存，写完 `rzdiy_meditation_default_disabled_v1.marker` 后不再覆盖；之后仍可在配置菜单手动开启。冥想的实际效果、H179、图标与描述块 181 与 11 语描述均未改动。
- **验证**：build 0 警告 0 错误；tests 通过（更新 `CheckRound231Rules` 为 5% 结算与 11 语；新增 `CheckRound256Rules`：044 的 3/4/5 常量/实际调用/注册档位/11 语，165 的 5% 常量/取整矩阵/11 语，147 的 Disabled 注册、可配置性、配置 ID、一次性迁移接线与幂等）；validator 通过；PCK 重新导入/打包/verify；`models/patches/vanilla` 快照不变（309/251/174）。**未实机、未 2P 实测**。
## 0.1.63

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【巨型产业：逐格独立 1/3 + 三格全空强制保底（允许 2～3 个先古）；115 会员卡特殊商店优先；原版会员卡/信使折扣顺序修复】
- **巨型产业（063）新概率规则**：初始进货时 3 个遗物货位各自独立按 1/3 判定是否替换为先古遗物；若三格全部未中，再在 3 格中等概率强制 1 格保底。因此每店至少 1 个先古、0 个的概率为 0，同时保留 2～3 个的可能：理论上 1 个 20/27≈74.07%、2 个 6/27≈22.22%、3 个 1/27≈3.70%；计入保底分摊后每格总概率为 35/81≈43.21%（基础 1/3 + 全空 8/27 × 保底 1/3）。多格先古仍同店不重复；先古池不足时后续命中格退回原版；先古池为空整店回退原版。补货时该格基础 1/3 判定先古；若货架其余格已无先古，则强制补 1 个保底；否则未命中照原版补普通。普通购买且无补货效果时买走唯一先古仍按原版清空（保底指进货/补货后的货架）。逐格判定、保底选位与先古挑选均用稳定随机，不消耗共享 RNG，并保持原版稀有度/定价 RNG 次数。
- **115 会员卡优先**：063 的初始进货与补货先判断 `RzdiyHex115Rune.IsInSpecialShop()`，并用显式优先级规则 `ShouldApplyGiantIndustryStock` / `ShouldApplyGiantIndustryRestock` 保证：在 115 特殊商店内，063 不选先古货位、不补先古，115 只卖商店遗物的规则优先；普通商店的 063 保底不变。115 的 `MerchantEntered` 进店二次清理后补充 `FillRelicSlots`，即使 063 先古或本体随机锻造器等晚段条目被移除，也会补齐 3 个商店遗物货位，避免只剩两格导致导航/界面异常。
- **原版会员卡/信使折扣顺序**：063 仍按幕次与遗物生成 500～888（涅奥 100～250）的先古基准价；新增 `ApplyPriorMerchantModifiers`，在 063 之前已生效的会员卡（-50%）/信使（-20%）等乘法折扣会按 `cost / MerchantEntry._cost` 比例保留，063 之后的折扣仍由原版继续叠加，解决先获得会员卡/信使时固定价吞掉折扣的问题。`docs/patches.md` 同步 115 优先与逐格 1/3/保底说明。
- **验证**：build 0 警告 0 错误；tests 通过（`CheckRound254Rules` 更新为独立 1/3 + 全空保底分布、2～3 个先古可能、补货 1/3 与保底；新增 `CheckRound255Rules`：115 优先真值表、源码判定顺序、115 进店补槽、会员卡/信使折扣比例、价格区间与 115 价格让位）；validator；PCK 重新打包/verify；`models/patches/vanilla` 快照不变（309/251/174）。**未实机、未 2P 实测**。
## 0.1.62

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【巨型产业（063）：三遗物货位等概率 1/3 出先古，且每店必有一个先古遗物；补货保持保底】
- **需求**：用户要求优化「巨型产业」逻辑——商店每一个遗物栏都有均等的 1/3 概率出先古遗物，同时每个商店至少有一个先古遗物。
- **规则与实现**：原版商店固定 3 个遗物货位。对 3 个货位而言，若每格边际概率都为 1/3 且硬性保证至少 1 个，则只能恰好 1 个（期望 3×1/3=1）；因此在初始进货时用稳定随机在 3 格中等概率选出 1 个先古货位（0/1/2 各 1/3），该格上架随机先古遗物，其余 2 格照原版稀有度与遗物池生成。`PickAncientSlotIndex` 基于 `HextechStableRandom.IndexFromRawParts`（种子/玩家/幕/楼层），不消耗共享 RNG，重开商店结果不变；`BuildAncientSlotMask` 恒有且仅有 1 个先古位。
- **保底与例外**：每店固定 1 个先古遗物，不再出现 0 个或 2～3 个；先古池为空（已持有/不允许/不可用，如无可用变牌目标的树叶药膏）时整店退回原版普通货位。先古价格不变：普通先古 500～888，涅奥遗物 100～250；同店/已持有不重复。随机锻造器条目（本体额外货位）与「会员卡」115 特殊商店（只卖 Shop 稀有度）沿用既有例外，不替换。
- **补货**：仅当买走的是先古货位（`ShouldRestockAncient(__instance.Model?.Rarity)`，如持有送货员/信使触发补货）时继续从先古池补先古；普通货位照原版补普通；先古池无可用时退回原版补货。这样补货后商店仍至少保有 1 个先古，且不会补出第二个先古或把唯一先古补丢。先古补货仍先调用一次 `RollRarity` 再经 `SetMerchantRelic` 写入（消耗定价随机数），保持原版/旧实现随机次数口径。
- **兼容与文档**：`docs/patches.md` 的 `rune.rzdiy-063.stock` / `restock` 条件同步为“三格等概率选 1 个先古货位”与“买走非 hextech 先古遗物”；工作簿 J95 追加 round254；E95/H95/图标描述块/11 语均不含概率描述，无需改文案。
- **验证**：build 0 警告 0 错误；tests 通过（新增 `CheckRound254Rules`：3 格掩码恒恰好 1 个、固定参数下 9000 个种子三格各约 1/3、补货仅先古格补先古、源码/文档接线与价格区间保留）；validator 通过；PCK 重新打包/verify；`models/patches/vanilla` 快照不变（309/251/174）。**未实机、未 2P 实测**。
## 0.1.61

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【进入房间后黑屏：Godot 节点清理阶段原生堆损坏排查；地图刷新/卡图/意图状态机兼容加固】
- **用户反馈与日志**：最新 `godot.log`（1,007,575 B，23:35:02）显示加载的仍是 0.1.59（`Version=0.1.59.0`，160/160 补丁生效）。卡死前最后几行为：`Preloading 'Combat Room' assets... count=4` → `Creating NCombatRoom with mode=ActiveCombat encounter=CHOMPERS_NORMAL.` → `Asset not cached: insatiable_dominion_power.png` → `Asset not cached: relic_basic_holder.tscn`；此后没有 `IntentGraph` 生成行、没有托管异常栈，也没有正常退出日志。当前局为静默猎手、第二幕 HIVE，已持有悬赏令/剐鳞/压片战争与攻防一体，敌方海克斯为 BigStrength、BrokenGoldenCrown、Judicator、StatsOnStats 与诅咒项链（169）。
- **根因证据（非海克斯逻辑卡死）**：Windows 事件日志 23:35:06 记录 `SlayTheSpire2.exe`（PID 13048，0x32F8）异常 `0xc0000374`（堆损坏），故障模块 `ntdll.dll`；WER 报告 `AppCrash_SlayTheSpire2.ex_871c...` 与 56 MB 崩溃转储 `SlayTheSpire2.exe.13048.dmp` 可复核。转储异常线程（main）原生调用栈为：ntdll 堆损坏报告 ← `ucrtbase!free` ← `Object::~Object`（`core/object/object.cpp`）← `Node::_notification`（`scene/main/node.cpp`，递归释放子节点）← `SceneTree::_flush_delete_queue` ← `SceneTree::process` ← 引擎主循环。损坏发生在引擎删除已入队节点时，而不是本包的 Chomper/人工制品/意图状态机/补丁业务逻辑中被托管异常卡住；日志也未到达啃咬机 `AfterAddedToRoom` 的 `artifact_power.png` 与意图图生成，说明崩溃发生在房间切换/旧节点清理期间。
- **本包修复与兼容性加固**：
  - 火堆诅咒地图打开刷新增加状态签名（种子/幕/敌我诅咒项链/火堆开关，`FireCurseMap.BuildMapOpenRefreshKey`、`IsNewMapOpenRefreshKey`、`TryMarkMapOpenRefreshed`）：相同状态下重复开图不再调用 `NMapScreen.RefreshAllPointVisuals()`，仅首次/状态变化时全图刷新一次，避免每次开图都触发全图节点/聚焦/提示链；`RefreshLocalMapPointVisuals` 额外跳过无效、已入删除队列或已离开场景树的地图界面。
  - 敌方 169 地图图标后缀补丁在节点无效或已入删除队列时直接返回，不再改写正在销毁的节点贴图。
  - 意图状态机（Intent Graph）兼容 `IsSuppressing()` 在兼容开关关闭（默认）时立刻返回 false，不再在每次创建/悬停时读取对局与遗物状态；开启后的原有抑制行为不变。
  - 一代卡图覆盖层在卡牌、卡体或目标子节点已入删除队列时跳过刷新/隐藏/恢复/移序，避免在节点销毁阶段继续改层级与可见性；正常卡面显示逻辑不变。
- **边界说明**：崩溃转储定位到 Godot 原生节点删除阶段的堆损坏；该类原生堆损坏的触发源可能来自引擎或其它同时加载的模组，本包无法仅凭现有转储证明已彻底根治。本版已把本包在房间切换/开图/卡面/意图状态机路径上的节点生命周期风险降到最低，并保留日志与转储作为后续定位依据；**未实机、未联机实测**。若仍复现，请保留最新 `godot.log` 与 `%LOCALAPPDATA%\CrashDumps\SlayTheSpire2.exe.*.dmp`，并可临时关闭本体“折叠敌方海克斯”或本包“一代卡图”做隔离对比。
- **验证**：build 0 警告 0 错误；tests 通过（新增 `CheckRound253Rules`：地图打开签名/节流/销毁守卫、Intent Graph 关闭快速路径、一代卡图与 169 图标销毁守卫、0.1.60/0.1.59 既有修复保留）；validator 通过；PCK 重新导入/打包/verify；`models/patches/vanilla` 快照不变（309/251/174）。
## 0.1.60

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【升级：痛殴 文本回退修复；升级类海克斯同题全量排查】
- **问题**：`升级：痛殴`（`ThrashUpgradeRune`）的游戏内描述、工作簿 H30、图标描述块 B32 与 11 语 `THRASH_UPGRADE_RUNE.description` 仍保留「拾起时，将1张痛殴加入你的牌组」句。按既定规则（与升级：欺凌/新生之喜/启动流程/刀刃陷阱及后续升级类一致），牌库升级类海克斯的补牌说明由原版升级选择界面 footer 小字承担，H 不写补牌句；E30 也写明「（获得一张痛殴，括号内容不显示）」。
- **根因**：0.1.0 重构时 `ThrashUpgradeRune` 没有像其他升级类那样接入 `CardUpgradeRuneBase<T>` / 选择 footer（早期 `RzdiyUpgradeSelectionFooterPatch` 已不存在），仍手写 `AfterObtained` 建牌/预览；同时 11 语、H30、B32 保留了旧的补牌句。
- **修复**：`ThrashUpgradeRune : CardUpgradeRuneBase<Thrash>`，覆写 `IsAvailableForCharacter` 复用 `PackHexRune.IsCharacterAllowed`；`AfterObtained` 改为 `await base.AfterObtained(); Flash();`，删除手写建牌/预览/`CanonicalVars`/`ExtraHoverTips`；保留 `AfterCardPlayedLate` 的「痛殴打出后回到抽牌堆顶」。11 语 `THRASH_UPGRADE_RUNE.description` 删除补牌句；H30、B32 同步为「你的痛殴打出后，会放到你的抽牌堆顶部。」；J30 追加 round252 备注。
- **同类排查**：逐一核对全部 10 个牌库升级类海克斯（29痛殴、53欺凌、60新生之喜、121启动流程、174刀刃陷阱、186彼岸咆哮、187轰击、193完美打击、194肉盾、196幽魂形态）的源码、H、图标描述块、11 语与 footer：其余 9 个均无补牌句、均已接 footer（完美打击为 3 张自定义 footer）；仅痛殴回退。全表 208 个有对应简中描述的玩家符文对照中，排除敌方/玩家同名条目的标题误配后，唯一真实不一致也是 H30。升级：瓦皮、升级：钢笔尖按用户前令保留拾起句（非牌库升级 footer 类）。
- **验证**：build 0 警告 0 错误；tests 通过（新增 `CheckRound252Rules`：痛殴继承 `CardUpgradeRuneBase<Thrash>`/footer/源码接线、11 语升级类无补牌句、痛殴 11 语逐字）；validator 通过；PCK 重新打包/verify；`models/patches/vanilla` 快照不变。**未实机、未 2P 实测**；本轮未上传 GitHub/工坊（用户未要求发布），本地交付 0.1.60 包。
## 0.1.59

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【多人「队友没有海克斯 → 重进才有 → 进战斗报错」：修复火堆诅咒同步复用 choiceId】
- **问题与日志**：`BugReport-2027_01_01_20_01_19`（房主 A2179338927，0.1.57，海斗 0.11.0，Loadout 0.6.5）显示：第一幕涅奥之后选海克斯时，房主反复等待远端选择（`WaitForRemoteHextechChoice ... context=rune-choice act=0`），部分玩家没有出现选择界面；房主回主菜单重进后五人都拿到符文，但退出涅奥进入首场战斗前，RitsuLib 对 A594022962 报 `StateDivergence`，房主随即断开该玩家。对比 LOCAL/REMOTE STATE DUMP，唯一实质差异是 A692328383 的 `BURNING_BLOOD` 在远端多出 Loadout 的 `RelicModel_loadout_relic_modification_state_v1` 属性。
- **根因（本包）**：`FireCurseEnemySync`（0.1.57 引入的敌方 169 火堆开关同步）在房主发完幕掷骰后，复用同一个 `choiceId` 追加第二条 `PlayerChoiceResult.Index`。原版 `PlayerChoiceSynchronizer` 约定一个 `choiceId` 只对应一条结果；当客户端尚未开始等待时，两条同 ID 消息会先缓冲第一条，第二条在已完成的 TCS 上再次 `SetResult` 抛异常并移除缓冲项，客户端之后便永远等不到 ActRoll，海克斯选择界面不会出现。日志实证：`godot.log` 中房主在 `choiceId 0` 上连续发出两条结果（第二条为本包专用标记 `1381642802`）；19:46 日志多次在涅奥后中止也符合同一模式。
- **修复**：把开关（`[标记=0x525A3232, 版本=1, 幕号, 0/1]`）追加到 `HextechChoiceCodec.CreateActRoll` 返回的幕掷骰载荷尾部，随同一条选择消息发送；客户端在 `TryDecodeActRoll` 解码后读取。旧版解码器只读已知字段、忽略尾部追加（`TryDecodeRunConfigurationSnapshot` 不校验 payload 耗尽），旧客户端回退本机开关；旧房主（0.1.58 及以前）仍会发同 ID 独立载荷，新增 `PlayerChoiceSynchronizer.OnReceivePlayerChoice` 低优先级前缀拦截该专用载荷（识别后记下开关并跳过原版缓冲处理），避免破坏先到的幕掷骰。旧的 `shared.fire-curse.enemy-sync-send` / `enemy-sync-receive` 两条补丁删除，新增 `shared.fire-curse.act-roll-encode` / `act-roll-decode` / `legacy-choice-guard`；`patches.txt` 250→251，`vanilla_methods.txt` 173→174（`OnReceivePlayerChoice`）。
- **兼容性审计（外部，非本包）**：
  - **Loadout 状态分歧**：同一份 BugReport 中，19:55 会话**完全没有加载本包**，却在退出涅奥时出现完全相同的 `BURNING_BLOOD` Loadout 属性差异（LOCAL 无、REMOTE 有）；19:46/19:55 会话的启动日志在无本包时也有 `GetPlayerRuneRaritySortOrder` 互操作错误。因此该 `StateDivergence` 来自 Loadout 2 的遗物修改状态未随房主读档同步（房主存档没有该属性、远端有），不是本包的补丁造成。本包启动时若检测到 Loadout 会记一条 `[Compat]` 日志提示；读档前请统一各端 Loadout 数据/版本，或暂时关闭 Loadout 的遗物修改。
  - **Loadout ↔ 海斗 0.11.0**：`[BaseLib] Method GetPlayerRuneRaritySortOrder with matching parameters not found in type HextechRunes.HextechCatalog` 是无本包会话也出现的旧互操作引用（Loadout 0.6.5 仍调用海斗 0.11.0 已不存在的目录方法）；本包只做提示，不修改对方程序集。
  - **旧版资源损坏**：18:21（0.1.56）日志中大量 `Compressed texture file is corrupt` / `Failed loading resource: rzdiy*.png` 是玩家侧旧版安装包资源损坏/未完整更新；0.1.57/0.1.58 日志与本次重新 import/pack/verify 的 PCK 资产校验均正常。
  - **残留在海斗一侧的等待**：19:55 无本包会话里 A692 也未提交海克斯选择，说明海斗的“所有玩家完成开幕事件后才弹选择、等待无超时”仍有慢端/未操作风险；本修复消除了本包复用 choiceId 导致丢失 ActRoll 的路径，但仍建议所有玩家在涅奥后尽快完成选择，联机使用相同版本。
- **验证**：build 0 警告 0 错误；tests 通过（新增 `CheckRound251Rules`：嵌入尾部编解码/幂等/边界、旧载荷解析、补丁目标与安装、Loadout 提示接线；更新 `CheckRound249Rules` 与快照）；validator 通过；PCK 重新导入/打包/verify；`models.txt` 309 不变、`patches.txt` 250→251、`vanilla_methods.txt` 173→174。**未实机、未 2P 实测**；结论来自日志、原版/本体源码与离线测试。
## 0.1.58

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【创造与匕首（068）：新体系权重、特殊金色刷新、尘封魔典兼容与对应药水】
- **需求与文本**：E100 追加「新体系的高稀有度物品会更容易出现」；同步 H100、图标与描述区块、11 语 `RZDIY_HEX068_RUNE.description`。同步补齐新体系占比/高稀有度权重核对、非彩色海克斯的特殊金色刷新、储君持 068 时排除达弗的尘封魔典、对应药水替换；最后上传 GitHub 与创意工坊。
- **新体系占比核对**：按 068 交换后的默认可选池（第 2 幕、默认禁用与仅联机项按模式排除）统计：猎人（无色）海克斯 Silver 3 枚、Gold 0 枚（单人；唯一无色 Gold「最佳队友」005 为仅联机）、Prismatic 2 枚；储君（小刀）Silver 3 枚、Gold 5 枚、Prismatic 3 枚。交换前各档权重占比约 2.2%–4.5%，与旧体系同档量级；因此按需求将新体系海克斯权重整体 ×2（见下）。猎人 Gold 的缺失是现有内容结构（无色 Gold 仅 005 且仅联机）导致的例外，单人该档仍无新体系海克斯，特殊金色刷新也不会在无候选时触发。
- **海克斯权重（遗物类）**：在 `HextechRunePoolBuilder.BuildSelectionWeights` 加后缀，仅对持有 068 的猎人的无色/储君的小刀海克斯权重 ×2；用上下文补丁覆盖单机首抽 `BuildSelectableRunesForRarity`、联机稳定首抽 `BuildStableSelectableRunesForRarity` 与重随 `RerollSingleOption`，不改原版权重公式、角色权重与随机流。权重占比（换后/单人）：猎人 Silver 2.18%→4.21%、Prismatic 2.15%→4.21%、Gold 0%（005 仅联机）；储君 Silver 2.23%→4.33%、Gold 4.48%→8.58%、Prismatic 3.19%→6.19%。联机猎人 Gold 由 0.87%→1.72%。
- **卡牌权重**：`CardFactory` 卡牌奖励（`CreateForReward` 私有抽选）与商店两种 `CreateForMerchant` 在持有 068 时改用加权抽选：新体系**罕见（Uncommon）/稀有（Rare）卡牌权重 ×2**，Common 不变，稀有度掷骰与其余流程保持原版。猎人 无色（6 张）：Uncommon 4/35→8/39（11.43%→20.51%）、Rare 2/26→4/28（7.69%→14.29%）；储君 小刀（13 张）：Uncommon 6/28→12/34（21.43%→35.29%）、Rare 4/22→8/26（18.18%→30.77%），Common 保持 3/15（20.00%）。
- **遗物权重核对**：普通遗物稀有度掷骰为 Common 50% / Uncommon 33% / Rare 17%，先古与事件遗物走独立池；068 换来的无色、小刀体系目前**没有专属普通遗物**（`Relics` 为空），旧体系毒/辉星遗物继续通过 `IsAvailableForPlayer` 屏蔽并在拾取 068 时移除；新体系的高稀有度遗物类内容实际是海克斯（Silver/Gold/Prismatic），已按上条整体 ×2。
- **特殊金色刷新**：保留原版金色刷新概率 G 及其判定（相同 salt、相同结果），仅在普通金色未触发时额外检测一次。特殊概率 `S = min(2G, 100-G)`；条件概率用稳定随机 `Index(runState, 100-G, "rdiy-068-special-golden-reroll", …) < S`，从而精确得到 P(普通)=G、P(特殊)=S、两者互斥且合计不超过 100%（例如 G=5% 时 5%+10%；G=60% 时 60%+40%；G=100% 时特殊 0）。仅非彩色选择（Silver/Gold）、持有 068、升级品级确有新体系候选时触发；用本体金色重随会话显示与消耗，重随候选经 `BuildRerollCandidates` 后缀过滤为仅新体系海克斯；不改初始候选、不新增同步字段与 RNG 消耗。
- **尘封魔典**：确认根因——储君先古牌中流星雨属 `ArchaicTooth.TranscendenceCards` 被排除，尘封魔典实际 100% 选到封印王座，且绕过 068 的卡牌奖励/商店过滤；达弗事件直接给出该牌。修复：`DustyTome.SetupForPlayer` 与 `AfterObtained` 在储君持有 068 时跳过；`Darv.GenerateInitialOptions` 后缀移除尘封魔典选项；`AncientRelicSetup.IsAvailableForGrant` 统一排除，覆盖 025 瓦库的收藏、062 宝藏发掘、063 巨型产业（150 涅奥的遗产共用该判定，但涅奥池本身不含尘封魔典）；另在 029「升级：新生之喜」的战斗内先古牌候选过滤掉 068 已移除的体系牌，堵住封印王座的旁路。达弗命中尘封魔典分支时会被移除，该次可能只剩 2 个选项；普通角色/无 068 不受影响；图鉴与 `AllRelics` 不删。
- **药水**：猎人：移除毒药水`PoisonPotion`（Common，6 层中毒），加入储君无色体系药水`CosmicConcoction`（Rare，3 张升级无色牌）；储君：移除辉星药水`StarPotion`（Common，+3 辉星），加入猎人小刀体系药水`CunningPotion`（Uncommon，3 张升级小刀）。共享的`ColorlessPotion`、角色原有的`CunningPotion`/`CosmicConcoction`、`GhostInAJar`、`KingsCourage` 保留不动。角色池后缀（`SilentPotionPool`/`RegentPotionPool.GetUnlockedPotions`，按 `UnlockState` 反查玩家）一次覆盖 6 个直接拼池事件（含「药水信使」Ransack 只有 Uncommon 的池）；`PotionFactory.GetPotionOptions` 再兜底；随机药水按原版 10%/25%/65% 稀有度分布，同稀有度内新体系药水权重 ×2（CosmicConcoction 0.59%→1.11%，CunningPotion 1.47%→2.78%）；事件/固定奖励里的旧药水由 `PotionReward` 构造后缀换为新药水；拾取 068 时丢弃已持有的旧体系药水。
- **验证**：build 0 警告 0 错误；tests 通过（新增 `CheckRound250Rules`：特殊金色概率边界/互斥/100% 上限/整数结果分布、新体系集合与权重倍率、DustyTome 条件、各补丁目标与绑定、11 语追加行逐字）；validator 通过；PCK 重新导入/打包并 verify（46 plain / 262 image，嵌入清单 0.1.58）；`models.txt` 309 不变，`patches.txt` 225→250（+25），`vanilla_methods.txt` 165→173（+8）。**未实机、未 2P 实测**。
- **边界**：特殊金色复用本体金色重随视觉/流程，未额外做专属外观与文字提示；猎人 Silver 在单人无新体系 Gold 候选（005 仅联机），故该情形不触发特殊金色；猎人 Gold（→Prismatic）与储君 Silver/Gold 正常；直接拼池事件（6 个）按调整后的角色池均匀抽取，不再额外 ×2；`PotionReward` 随机路径与商店/工厂路径享受同稀有度 ×2；新体系药水按 068 持有直接加入，不额外检查对应角色第 4 时代解锁；达弗选项被移除时可能只剩 2 个；已有尘封魔典在拾取 068 后其封印王座会被清掉，但遗物本身不主动移除。

【版本与发布】
- 版本 0.1.58；同步 GitHub 与创意工坊；0.1.57 交付与压缩包归档。

## 0.1.57

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【悲伤手风琴：改为战斗开始时选择你的两张手牌变化为悲伤】
- **需求与问题**：描述写的是战斗开始时选择牌变化为悲伤；旧实现却在首个回合从牌库选牌变化，玩家在中途获得时也会在下一回合从牌库变牌，观感像“拾起时变化牌库”。本轮改为战斗开始时（第一回合起手牌抽完后）从手牌选择至多 [blue]2[/blue] 张可变化牌变化为悲伤。
- **实现**：`RzdiyHex174Rune.AfterPlayerTurnStart` 增加每场一次与首回合门禁（`PlayerCombatState.TurnNumber == 1`，中途获得时本场不再补结算）；候选改为 `PileType.Hand`，选择改走 `CardSelectCmd.FromHand(choiceContext, Owner, ...)`（沿用多人本地/远端选择同步）；仍用 `CreateFixedReplacementTransformation(..., Sadness)` 与 `CardCmd.Transform` 变化手牌；每回合额外 1 点能量不变。
- **文本**：H207、图标与描述区块、11 语 `RZDIY_HEX174_RUNE.description` 同步改为「战斗开始时，选择你手牌中的 2 张牌，将其变化为悲伤。在你的回合开始时，额外获得 1 点能量。」（其余语言同步）。

【嘹亮号：获得全部旋律后移除你的所有旋律（效果与文本同步）】
- **需求**：工作簿 E209 增加「移除你的所有旋律」；同步实际效果与游戏内描述/11 语。
- **实现**：`RzdiyHex176Rune` 在触发全部旋律时，除消耗你的所有状态牌（改为遍历全部战斗牌堆：手牌/抽牌堆/弃牌堆/打出堆，排除已消耗堆；同原版 FlakCannon 口径）、移除身上所有负面效果外，新增 `MelodyCmd.LoseAll(Owner)`。移除放在 `AfterCardPlayedLate`：弦外之音、不灭之歌等“获得旋律时”的遗物在常规 `AfterCardPlayed` 仍能看到本次获得的全部旋律，随后再统一清空；本次出牌的完成判定仍按原 `CardPlay`，不受之后记录的重置影响。`_paid` 仍按每回合每次完成只结算一次，旋律清空后可重新集齐再次触发。
- **文本**：H209、图标与描述区块、11 语 `RZDIY_HEX176_RUNE.description` 同步为「每当你获得全部旋律时，移除你的所有旋律，消耗你的所有状态牌，并移除你身上的所有负面效果。」（对应 E209 的「消耗你的所有状态牌」，不再限定手牌）。

【诅咒项链：多人时敌方 169 的火堆调整改为房主开关对全体生效】
- **根因**：火堆诅咒是各端本机设置；敌方 169 的图标隐藏在客户端读取本机开关。房主开启火堆诅咒、其他玩家未开启或值不同时，敌方 169 的火堆版只对房主生效，其他玩家仍按旧的 3/2/1 层距离显示。
- **实现**：新增 `FireCurseEnemySync`。房主在每幕 act-roll 完成后复用本次已发送的同一个 `choiceId`，追加一条带专用标记、版本与幕号的 Index 载荷 `PlayerChoiceResult.FromIndexes([标记, 版本, 幕号, 0/1])`；客户端在接收 act-roll 前登记期望的房主/`choiceId`/幕号并监听 `PlayerChoiceReceived`，按专用标记校验后才采用。**海斗 act-roll 本身也是 Index 载荷**，客户端绝不把 act-roll 的首个索引当作开关。不新增 choiceId、不改既有载荷格式与运行配置；旧版客户端会忽略这条多余消息，旧版房主不发时客户端回退本机开关。敌方 169 的图标隐藏、描述、图例高亮屏蔽与新激活清字迹改用同步后的值；我方 117 全程按各端本机开关。新增 Optional 补丁 `shared.fire-curse.enemy-sync-send` / `shared.fire-curse.enemy-sync-receive`（目标为本体 `SendHostActRoll` / `ReceiveHostActRoll`）。
- **兼容边界**：多人 2P 双方都更新到 0.1.57 后客户端采用房主开关；对端仍为 0.1.56 时回退本机开关（不影响对方正常运行）。读档/中途加入未经过 act-roll 时回退本机开关。未实机、未 2P 实测。

【验证】
- build 0 警告 0 错误；tests 通过（新增 `CheckRound249Rules`：手牌变牌/首回合门禁/源码与 11 语检查、嘹亮号 `AfterCardPlayedLate` + `MelodyCmd.LoseAll`、火堆诅咒房主同步补丁安装与规则）；validator 通过；PCK 重新导入/打包并 verify；`models.txt` 不变，`patches.txt` 新增 2 条火堆同步补丁，`vanilla_methods.txt` 不变；本轮未实机、未 2P 实测。

【版本与发布】
- 版本 0.1.57；同步 GitHub 与创意工坊；0.1.56 交付与压缩包归档。

## 0.1.56

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【黄金罗盘：第一/二/三幕任意时点获得均生效；中途按原楼层定位；A10 双首领保留】
- **玩家反馈与根因**：通过「瓦库的收藏」等方式在第二幕中途获得黄金罗盘时不会正确生效。原版 `GoldenCompass.AfterObtained` 会设置 `GoldenPathAct` 并调用 `RunManager.GenerateMap()`；新生成的 `GoldenPathActMap` 只有第 3 列一条路径，`RunState.RemoveStaleVisitedMapCoords` 会把旧地图上不在第 3 列的访问坐标全部删掉，导致当前节点/标记与可走路径丢失。
- **任意时点与楼层映射（`shared.golden-compass.midact-map`）**：用前缀在获得前记录旧位置（起点/普通节点/首领/第二首领、旧 `ActFloor`），后缀包住原版 `AfterObtained` 返回的 `Task`：等原版 `GenerateMap()` 完成后，按新图重建 `VisitedMapCoords`。普通节点严格保留原行高（`ActFloor = row + 1`），起点仍在起点；旧首领映射到新图首领，A10 旧第二首领映射到新图第二首领，避免已击败首领后又被留在普通节点或漏掉第二首领。随后设置 `ActFloor` 并立即调用 `MapSelectionSynchronizer.OnLocationChanged` 更新选点来源（否则选点仍按旧坐标接受、节点可亮但点不动）；**不**提前推进 `RunLocationTargetedMessageBuffer`（所有发送方都用该缓冲自己的当前房间位置，真正进房时由原版统一更新；提前推进会单端提前前进/重入）。若当时原版正在换房，访问记录/楼层/当前类型仍立即写回，地图界面刷新、marker 与暂存票回放延后到本帧末；仅当原 run 已结束/被替换或已换幕时才放弃旧幕计划。重放访问记录时保留 `NextRoomId`，避免同一地图节点内「事件→战斗→回到事件」等子房间 ID 被重置而冲突。旧地图行号超过新图普通节点范围时夹到最后普通节点；幕开始尚未进入起点时保持起点前状态。
- **当前节点类型保留**：获得时玩家所在的当前节点保留旧房间类型（如休息处），只覆盖这一个已访问节点；后续未走节点仍全部是黄金路径节点。这样顶栏房间图标与当前房间一致，休息处上的 072/073/074 火堆飞行也不会因新图同行类型不同而失效。
- **第一幕/第三幕适配**：原版 `GoldenCompass.ModifyGeneratedMap` 只判断 `GoldenPathAct == actIndex`，不区分幕次，原本就会返回同一张 `GoldenPathActMap`（第二幕配置：7 列、单列 3 的 16 个普通节点，多人 15 个）。本版对三幕统一执行上述旧位置快照与楼层映射；因此第一、三幕拿到黄金罗盘同样变为第二幕使用的黄金路径图配置，普通节点保留原楼层高度，起点/首领按新图对应。地图背景仍跟随当前幕，原版地图样式不变。
- **A10 双首领（`shared.golden-compass.double-boss`）**：原版 `GoldenPathActMap` 没有 `SecondBossMapPoint`。A10 下 `ModifyGeneratedMap` 返回原版黄金图时替换为 `GoldenCompassActMap`：先复制原版黄金图（点位、类型、连线逐项一致），再在首领后追加第二首领（单/多人首领行 17/16，第二首领行 18/17）并连边。这样在黄金图里打完第一首领后仍会进入第二首领，不会提前结算下一幕。
- **多人**：普通节点数、首领行号跟随原版黄金图（单人 16 个普通节点、首领行 17；多人 15 个、首领行 16），A10 第二首领行 18/17；楼层映射使用目标图实际行号，不写死单人布局。
- **多人同步复核与加固（同版本修订 round248，版本号仍 0.1.56）**：
  - **迟到保护不再单端跳过**：删除“换房/房间引用变化就跳过收尾”的本地判断。远端奖励重放是 fire-and-forget；慢端若在进入房间过程中才收到重放，旧判断会让它跳过而获得者已应用，导致 visited/楼层/来源永久分叉。现在换房期间仍立即写回状态，仅把地图界面重建、marker 与暂存票回放延后到帧末；只在 run 已结束/被替换或已换幕时放弃旧幕计划。
  - **不提前推进位置消息缓冲**：移除 remap 里的 `RunLocationTargetedBuffer.OnLocationChanged`。消息目标使用缓冲自己的 `CurrentLocation`，提前更新会让一端在真正进房前“前进”，造成消息重入/不对称；真实进房时仍由原版 `AfterMapLocationChanged` 统一更新。保留 `MapSelectionSynchronizer.OnLocationChanged` 以更新投票来源。
  - **新图票暂存/回放（`shared.golden-compass.vote-relay`）**：本端收尾期间或收到更晚 `mapGenerationCount` 的票时先暂存；本端 remap 完成并更新来源后回放。撤票会同时撤销暂存票；带 bypass 的回放不会再次被暂存。解决“主机尚未处理远端重放时丢掉客户端新图票、客户端因 predicted vote 又无法重投同一节点”的选点卡死。
  - **本地动作等待收尾（`shared.golden-compass.vote-wait` / `ready-wait` / `act-wait`）**：本端还有黄金罗盘收尾未完成时，本地点击的选点、首领奖励 ready 与全员 ready 后的换幕都等到收尾完成再执行；15 秒超时会记日志并按原动作继续（带一次性 bypass），避免界面永久卡住。利用原版“全票才移动/全员 ready 才换幕”和可靠消息顺序，不需要新增网络协议或改奖励流程。
  - **幂等与资源边界**：`NextRoomId` 通过属性直接恢复（保留无属性时的回退循环）；重复收尾若访问记录/楼层/当前类型已一致则跳过清空重建；地图刷新/回放前确认该计划仍是当前状态，避免多次重建时旧计划覆盖新票。票缓冲最多每玩家一项、待完成收尾任务数量受限，不改变历史/金币/奖励数据。
  - 仍**未实机、未联机实测**；依赖原版可靠消息保序与全票/全员 ready 屏障；极端网络延迟、断线重连与 062+黄金罗盘同批处理仍需 2P 实机验证。
- **兼容与边界**：保留原版 `GoldenPathAct` 赋值与 `GenerateMap()` 流程，仅在原 Task 完成后追加位置恢复与地图刷新；不改 `ModifyGeneratedMap` 的原版逻辑与奖励协议。黄金图仍跳过 062/稀世珍宝/极速追杀/探索者等只作用于 `StandardActMap`/`SpoilsActMap` 的加层，`会员卡` 也不在黄金图上加特殊商店（与原版一致）。Boss 映射到新图首领后行号可能高于旧历史行数，地图历史/统计仍按旧记录（不插入空行，以免改变 `TotalFloor`）；072/074 的回溯/同排多访问会被压缩为黄金单列路径；旧版已丢失访问坐标或已生成无第二首领黄金图的旧存档不自动迁移；多人未实机验证，断线/极端延迟等情况仍可能需重试或重连。
- **验证**：build 0 警告 0 错误；tests 通过（`CheckRound247Rules` + 新增 `CheckRound248Rules`：多人收尾任务注册/完成后移除/快照、四个多人同步补丁安装、选点/ready/换幕等待与票暂存/回放源码检查、换房期间不跳过且不提前推进位置缓冲、当前节点类型保留、`NextRoomId` 直接恢复、A10 双首领、三幕地图、位置写回等）；validator 通过；PCK 因清单版本已在 0.1.56 打包并 verify exit 0（46 plain / 262 image），本轮代码改动未改变 PCK，已复核哈希；`models.txt` 309 不变，`vanilla_methods.txt` 161→165（四个新增返回 bool 的原版前缀），`patches.txt` 219→223（新增 vote-relay / vote-wait / ready-wait / act-wait）；未实机、未联机实测。
- **版本与发布**：版本号仍为 0.1.56（同版本修订，不升版本号）；0.1.55 归档不变；D/仓库/GitHub release 以同版本新包替换，重新同步 GitHub 与创意工坊。

## 0.1.55

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【升级：完美打击：拾起补牌 1→3（选牌 footer 同步 3 张；描述不显示括号内容）】
- **需求同步**：工作簿 E194 已改为「你的完美打击现在会将你的所有卡判定为打击（拾起时，获得三张完美打击，括号内容不显示）」。
- **实现**：`RzdiyHex161Rune` 覆写 `AfterObtained`，直接 `AddCardCopiesToDeckOrHand<PerfectedStrike>(3)`，不再调用基类固定补 1 张；`HasUponPickupEffect` 仍为 true。选牌界面底部补卡小字由基类默认“1 张”改为新 key `rzdiyHex161Rune.selectionFooter` 的“3 张”（11 语同步），保证界面显示与实际发放一致。
- **文本（括号内容不显示）**：H194、「图标与描述」B196、11 语 `RZDIY_HEX161_RUNE.description` 保持原文，不把“拾起时获得三张完美打击”写进游戏内描述；仅在选牌 footer 小字中显示 3 张。
- **兼容**：完美打击“你的所有牌视为打击”的标签补丁不变；其他升级类海克斯仍走基类补 1 张；无模型/补丁/原版方法清单变化。
- **验证**：build 0 警告 0 错误；tests 通过（新增 `CheckRound246Rules`：补牌常量 3、`AfterObtained` IL 调用 `AddCardCopiesToDeckOrHand<PerfectedStrike>` 且不调用基类、footer 覆写、11 语 footer 与描述检查）；validator 通过；PCK 因新增 11 语 footer 重打包并 verify 通过；补丁/模型/原版方法快照不变。未实机。
- **版本与发布**：版本号 0.1.55；0.1.54 归档到旧版本；本轮同步 GitHub 与创意工坊。

## 0.1.54

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【敌炸弹人：实机复现连续补召；GitHub 修订为“任何情况下均可多段欠账 + 爪牙掉血不入账”；11 语文本同步】
- **玩家反馈与实机复现（0.1.53）**：①过了可出炸弹的判定血线后，掉 1 血都出炸弹；②一回合内打掉炸弹，用打击打主怪一下又出一个。在 0.1.53 实机复刻：The Insatiable（321 血，Bombardier 25% 阈值 80.25），玩家携带「任务：钢化你心」与「吞噬灵魂」。100 点伤害后主怪 221/321，召第 1 只气态炸弹（余 19.75）；炸弹存活时再掉 141 点至 80/321，进度涨到 160.75/80.25（可兑现 2 次）；击杀炸弹后对主怪打 6 点，进度 166.75 补召第 2 只；再击杀后再打 6 点，再补召第 3 只；第三只清掉后再打 6 点才不再召。截图证实玩家两条提示。
- **根因**：0.1.53 在存活气态炸弹占位时仍继续累计掉血，并保留“已记满未兑现”的多段欠账；炸弹被清掉后，每次小伤害就消费一段欠账并补召。不是读档/状态重置，也不是「吞噬灵魂」/「钢化你心」直接导致：两个海克斯只提高玩家最大生命、延长战斗，让炸弹在场期间累计更多伤害；该问题只用 Bombardier 25% 与连续伤害即可复现。
- **0.1.54 修订逻辑（GitHub 同步版，版本号不变；创意工坊暂未重传）**：
  - **任何情况下都可多段欠账**：按用户确认的语义，不再因存活/死亡气态炸弹占位而暂停累计，也不再丢弃跨多段的溢出整段；恢复“每满一段扣一段、其余整段继续保留”的状态机（`Observe` 恢复 3 参、删除 4 参累计开关、`CapBelowThreshold` 与 modulo 丢弃）。占位时仍按 Wait/BuffDyingBombs 等待，多段欠账留到后续掉血逐段兑现（不设每场硬上限）。
  - **爪牙掉血不入账**：新增例外——带 `MinionPower`（中文能力名“爪牙”）的敌人掉血不计入累计，并在其掉血时清空进度；其他敌人（含普通/首领）正常累计。因此爪牙不会因自身掉血召出气态炸弹；气态炸弹本身仍被排除。
  - **保留要求与兼容**：累计触发、可反复填满、非固定 25%/50%/75 档位一次性、同时最多 1 只、无每场上限；回血/上限缩小仍按净缺口回退；幻像/同生共死的待复活炸弹占位仍按旧兼容继续累计，满段改为给它加一只气态炸弹的生命上限（只加上限、不复活、不召新炸弹）。
  - **文本同步**：11 语 `bombardierRune.enemyDescription` 末尾追加“爪牙敌人的掉血不计入累计”（各语言使用游戏内 Minion 对应译名）；工作簿 H29/J29 同步更新。
- **版本与发布状态**：版本号仍为 **0.1.54**。0.1.54 初版（占位暂停 + 丢弃溢出整段）已于 17:37 上传创意工坊、18:10:25 审核通过（Approved）；本次为同版本 GitHub 修订，**未重传创意工坊**，工坊当前仍是初版 0.1.54；0.1.53 已归档。
- **验证（本修订离线）**：build 0 警告 0 错误；tests 通过（round242 恢复 0.1.53 原测试；`CheckRound244Rules` 验证任意占位/跨多段均保留多段欠账；`CheckRound245Rules` 验证 `MinionPower` 过滤源码/IL 与 11 语文本）；validator 通过；PCK 因 11 语文本重打包，`verify_pack.gd` exit 0（plain 46 / raw+imported image 262），新文案各语种均已入包且旧 PCK 0 命中；补丁/模型/原版方法快照不变；文案/站位/右移补偿/模型清单未改（PCK 因文案更新而变）。本修订未实机复测：实机验证是 0.1.53 复现与初版 0.1.54 同场景复测。

## 0.1.53

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【敌炸弹人：修正 0.1.52 评审问题——严格净缺口、SoulEater 上限+回血、整数阈值、完整日志】
- **0.1.52 评审修正 1（回血回退）**：0.1.52 把「已记满未兑现」独立成 pending，回血只回退零头；可能出现 100→50 召 1 只后回血到 80，再掉 1 点到 79 就召第 2 只（净掉血仅 21%）。0.1.53 改为**单一进度**，按实际缺口变化更新；回血会连同已记满未兑现的部分一起回退。修正后 100→50 召 1 只、回血 50→80，再掉 1 点到 79 **不再二召**；回满血后再掉 25% 仍可再次触发（不是固定档位一次性）。
- **评审修正 2（GainMaxHp+Heal / SoulEater）**：0.1.52 用「回血把旧上限进度减掉」的算法，遇到上限与当前同增时会把这次回血重复扣减。0.1.53 记录上次观测的当前/最大生命，按实际缺口变化记账：76/100 →（上限 +20、回血 +20）→ 96/120，实际缺口仍 24，进度保持 24 HP（不是 8.8 或 4），随后再掉 6 点到 90/120（缺口 30=25%×120）才触发；80/100 → 100/120 进度保持 20 HP，再掉 10 点触发。纯回血 76→80 仍按净缺口回退 24→20。
- **评审修正 3（decimal 阈值误差）**：0.1.52 逐次累加分数，120 血每次 1 点在第 31 次才触发（应第 30 次），300 血 76 次（应 75）、84 血 22 次（应 21）。0.1.53 改为**整数实际 HP 点数**进度，阈值用 `MaxHp × Amount / 100` 精确比较；120/30、300/75、84/21、121/31 均精确当次触发。
- **评审修正 4（日志完整性）**：每次实际掉血/回血都记录当前 HP、实际掉血/实际回血（回血另记治疗请求）、未兑现进度、可兑现次数；召唤、占位保留、待复活炸弹加生命上限、异常回退另记。0.1.52 只在跨段时记掉血，不能重建完整时间线；0.1.53 起可核对完整血量/进度。
- **行为边界（诚实说明）**：读档/重连/重新施加后新实例从 0 重新累计，不保留旧进度（安全重置，不追溯、不补召）；多人中途重连或 Boss 重新施加会延迟下一段，不会二召。一次大伤害跨多段仍会保留余量并在后续掉血兑现；存活/死亡炸弹占位、幻像/同生共死待复活炸弹、异常回退兼容保留；死亡时清空进度。
- **日志口径修正**：Hunter Killer 日志为 **1 次首次进入 + 3 次重载（共 4 次房间创建）**；`gas_bomb.tscn` 首次加载不能用来数同局召唤次数（同局第二次召唤使用缓存，不再打印 Asset not cached）。
- **版本**：0.1.52 已被本版取代；0.1.51 固定档位方案继续不发布。炸弹人文案与 11 语、站位/右移补偿、补丁/模型/原版方法清单均未变；PCK 未变。验证：build 0 警告 0 错误；tests 通过（CheckRound242Rules）；harness HARNESS PASS；validator 通过；PCK verify 310 plain/262 image；未实机。


## 0.1.52

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【敌炸弹人：修复同一掉血段内重复召唤；改为滚动累计净掉血】
- **根因（0.1.50）**：`BombardierEnemyPower.AfterCurrentHpChanged` 每次都只判断「当前已损失生命百分比 ≥ 本幕阈值（50%/25%/15%）且场上无存活气态炸弹」，没有记账这一段累计掉血是否已经兑现。第二幕 25% 阈值下，121 血猎人杀手在损失 31 点（25.6%）时召出第一只；炸弹被清掉后，再损失 6 点（累计 37 点，30.6%）时仍满足「已损失 ≥25% 且无存活炸弹」，于是再次召唤。这个过程**不需要敌人回血，也不需要真的跌到 50%**。
- **修复**：每名敌人的 `BombardierEnemyPower` 各自维护值类型 `BombardierChargeState`。每次生命变化按当前最大生命的比例累计净掉血；每累计满 `Amount%`（第二幕 25%）记 1 次待结算并扣掉该段，余量继续保留，因此可以反复填满、反复触发；不是 25%/50%/75% 固定档位只兑现一次。
- **治疗**：回血（含「吞噬灵魂」等加最大生命并回血）只回退尚未兑现的进度；已记满的待结算次数不会被治疗抹掉，等下一次掉血再兑现。回满血后再累计掉 25% 仍可再次触发。
- **占位/跨段**：场上有存活或死亡中的气态炸弹时保留待结算次数；一次大伤害跨过多段时先记多次、一次只召一只，后续掉血再兑现；带幻像/同生共死的待复活炸弹仍按原兼容逻辑改为加一只炸弹的生命上限；同生共死/仆从大师站位兼容保留。
- **读档/重连/重新施加**：新实例从 0 开始，只统计之后的新掉血，不追溯旧血量/旧进度，避免重载后补召；多人克隆时进度随值类型复制。
- **日志**：掉血/回血会记录当前生命、累计进度、待结算次数；召唤、保留待结算、待复活炸弹加生命上限、失败回退都会写入 `[HextechRunesrzdiy220][Bombardier]`，后续玩家日志可直接核对。
- **兼容与范围**：最大生命变化按实际缺口夹紧进度；单次跨多段、多敌人独立进度、治疗、读档、复活炸弹均已覆盖。炸弹人描述与 11 语、站位与右移补偿、补丁/模型清单均未变；PCK 未变。0.1.51 的固定档位方案已按用户要求撤回、不发布；0.1.52 接在 0.1.50 之后。本轮未实机。


## 0.1.50

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【纸伤难愈：玩家侧兼容修复 + 玩家持有时的能力说明】
- **根因**：原版 `PaperCutsPower.AfterDamageGiven` 只在 `dealer == Owner && target.IsPlayer && props.IsPoweredAttack() && result.UnblockedDamage > 0` 时让「你」失去最大生命，写死的是「敌方持有 → 攻击玩家」这一侧。0.1.49 的 151「咬人队友」只是把原版 `PaperCutsPower` 施给队友玩家，玩家持有后既不满足 `target.IsPlayer`，也没有任何玩家侧逻辑，因此对敌方造成未被格挡的伤害时完全不扣对方最大生命。
- **修复（`shared.paper-cuts.player`）**：在 `PaperCutsPower.AfterDamageGiven` 后缀包装原方法返回的 `Task`，原逻辑照常运行；若持有者是玩家（`Owner.IsPlayer`）、`dealer == Owner`、目标是敌方、`props.IsPoweredAttack()` 且 `result.UnblockedDamage > 0`，则 `await CreatureCmd.LoseMaxHp(choiceContext, target, Amount, null)`。层数取 `PaperCutsPower.Amount`（151 为 4 层，即每次未被格挡的攻击命中扣 4 点敌方最大生命），多段攻击逐段触发，与原版口径一致；1 点上限保护、死亡与复活流程继续走原版。玩家攻击玩家（多人友伤）仍由原方法处理，不会双扣；敌方持有（咬人卷轴等）完全保留原版。
- **能力说明（`shared.paper-cuts.player-tooltip`）**：玩家持有的可变 `PaperCutsPower` 通过 `PowerModel.SmartDescription` 后缀改为 `RZDIY_PAPER_CUTS_POWER.smartDescription`（「每当这个生物对敌人造成未被格挡的攻击伤害时，该敌人失去 {Amount} 点最大生命」）；敌方/图鉴/关键词提示仍用原版敌方视角。11 语 `powers.json` 均补该键（简中为对敌译文，其余语言英文回退，与现有自定义能力本地化策略一致）。
- **151 范围未改**：仍要求 ≥3 人联机、仍只给其他队友施 4 层纸伤难愈；H/11 语描述不变。
- **实测证据（离线真实模型）**：`out/round238_papercuts_harness` 直接构造 `PaperCutsPower`（玩家持有、4 层）与敌方（50/10），调用真实 `AfterDamageGiven`：未格挡 3 点 → 敌方 MaxHp 50→46；完全格挡 → 50 不变；`Unpowered`/非攻击 → 50 不变；其他生物造成伤害 → 50 不变；两次命中 → 50→42；未格挡 10 点仍只扣层数 4 → 46。见 `out/round238_papercuts_harness/out.txt`。

【一代卡图：改为真正的一代卡面分层外观】
- **原问题**：0.1.47–0.1.49 只是复制 StS2 的 `PortraitBorder` 并用原版横幅材质染色，再叠一圈 5px 圆角描边；外观仍然是「StS2 卡 + 彩色边」，不符合一代卡的底色/类型框/稀有度丝带结构。
- **新外观**：19 张明确的一代移植卡改为叠放 slaythespire.wiki.gg 的一代卡面分层原图：`Bg<Type><Color>.png`（角色底色背景）、`Frame<Type><Rarity>.png`（技能/攻击/能力框 + 底部类型牌）、`Banner<Rarity>.png`（稀有度标题丝带，保留伸出卡边的燕尾）。背景/边框为 300×422 卡面层，横幅为 324×76；共 18 张 PNG 放入 `assets/images/gen1/`。
- **19 张映射**：我方 17 张按 Wiki 角色色与稀有度：Exhume（红/技能/稀有）、Pressure Points（紫/技能/普通）、Ghostly Armor（红/技能/罕见）、Recursion（蓝/技能/普通）、Fission（蓝/技能/稀有）、Immolate（红/攻击/稀有）、Phantasmal Killer（绿/技能/稀有）、Seek（蓝/技能/稀有）、Insight（无色/技能/普通）、Consume（蓝/技能/罕见）、Heatsinks（蓝/能力/罕见）、Fasting（紫/能力/罕见）、Lesson Learned（紫/攻击/稀有）、Deus Ex Machina（紫/技能/稀有）、Miracle（无色/技能/普通）、Necronomicurse（诅咒/普通技能框）、Reaper（红/攻击/稀有）；本体 Catalyst（绿/技能/罕见）、Reprogram（蓝/技能/罕见）。表外卡/Ancient 不套外观。
- **实现**：`Gen1CardArtOverlay` 在 `NCard.UpdatePortrait` 后缀按设置与映射叠放三层；原版 `Frame`/`PortraitBorder`/`TitleBanner` 隐藏，`TypePlaque` 仅隐藏底板（`SelfModulate.A=0`）保留 `TypeLabel`，`TitleLabel` 下移 12px 落在丝带中央；`OnReturnedFromPool` 后缀恢复原版节点并隐藏三层。原节点可见性/位置/自调制在首次启用时保存，关闭、换卡或回池时精确还原；素材缺失/布局不符时只警告并保持原版。两个补丁编号 `ui.gen1-card-art.overlay` / `ui.gen1-card-art.pool` 沿用不变。
- **离线预览**：`out/round238_preview/sheet_gen1_final.png` 用 18 张真实素材 + 实际卡面坐标合成 7 张样板（Exhume/Immolate/Fasting/Catalyst/Recursion/Insight/Necronomicurse）；`out/round238_gen1_asset_manifest.json` 记录每张素材的来源、哈希与尺寸。

【符文圆顶：鼠标悬浮泄露意图修复 + 意图状态机可选兼容】
- **鼠标仍能看到意图的根因**：原补丁只隐藏 `NIntent` 图标（`_intentHolder` 透明）并拦截 `NIntent.OnHovered`；但鼠标停在敌人身上时，`NCreature.OnFocus` 调用 `Creature.HoverTips`，该属性会把 `Monster.NextMove.Intents` 的说明混进敌人悬浮提示，所以即使图标透明、意图图标本身悬停被拦截，仍能从敌人悬浮提示读到「攻势」等意图。
- **修复（`rune.rzdiy-118.intent-tips`）**：新增 `Creature.get_HoverTips` 后缀；本机处于符文圆顶效果（我方 118 或敌方 167）且目标是怪物时，按 `AbstractIntent.GetHoverTip(...).Id` 从返回列表剔除意图条目，保留力量/能力等其它悬浮提示。`NIntent.OnHovered` 原跳过补丁与图标透明补丁继续保留。
- **意图状态机兼容（`shared.intent-graph.runic-dome`，默认关闭）**：识别外部模组 Intent Graph（创意工坊 `intentgraph2`，1.8.1，核心程序集 `intentgraph2core`）；运行时动态挂接 `IntentGraph2.Utils.IntentGraphHost.Create(NCreature)`（不是此前误猜的 `IntentGraph2.IntentGraphHost`）。兼容开关开启且符文圆顶生效时，前缀跳过创建并移除已有面板，后缀再兜底清理；`DismissAllInstalled` 在 118 获取与意图刷新时清理旧面板。Intent Graph 先载入或后载入两种顺序都支持（后载入通过 `AppDomain.AssemblyLoad` 自动挂接）；未安装/开关关闭/未持有时完全不干预。
- **新杂项开关**：在「杂项」页现有两个开关后追加「符文圆顶是否启用意图状态机兼容」，小字逐字为「启用后，符文圆顶的效果对于意图状态机的意图查看也会改为不可见」；默认关闭，保存/取消/重置语义沿用原菜单注入点；配置文件 `rzdiy220_config.json` 升至 `config_version: 3`，新增 `runic_dome_intent_graph_enabled`，旧 v1/v2 配置缺字段按 false 读取。
- **动态挂接证据**：`out/round238_intentgraph_harness` 加载真实 1.8.1 核心程序集，`IntentGraphHost.Create` 上确认 1 prefix + 1 postfix、owner 为本模组；先装模组后载入 Intent Graph 的等待路径与先载入 Intent Graph 路径均 `HARNESS PASS`（`out_loaded_first.txt` / `out_wait.txt`）。

【验证与兼容性】
- 构建：0 警告 0 错误；离线测试通过（新增 `CheckRound238Rules`：纸伤难愈规则矩阵/补丁 IL/说明键 11 语、符文圆顶悬浮规则/补丁元数据/意图状态机规则与源码标记、第三开关逐字文案/默认关闭/保存链路、19 张一代映射与 18 张素材尺寸/路径、旧材质染色与圆角描边已移除）。
- validator 通过；PCK verify 通过：**310 plain / 262 image**（新增 18 张一代素材及 18 个 `.import`，删除 4 张未使用的框素材后净增 18）。
- 补丁快照：`patches.txt` **213→216**，仅新增 `shared.paper-cuts.player`（`PaperCutsPower.AfterDamageGiven` 后缀）、`shared.paper-cuts.player-tooltip`（`PowerModel.get_SmartDescription` 后缀）、`rune.rzdiy-118.intent-tips`（`Creature.get_HoverTips` 后缀）；`models.txt` 309 行、`vanilla_methods.txt` 161 行不变。意图状态机兼容为运行时动态挂接，不进入静态快照，已由独立 harness 验证。
- 本轮未实机：纸伤难愈由真实模型 harness 验证；符文圆顶悬浮拦截与意图状态机动态挂接已离线验证，但游戏内实际悬浮/面板表现、一代卡在真实卡面/手牌/牌库/奖励界面的观感仍需实机确认。



## 0.1.49

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【五重战神：残暴/研习图标与战斗开始动画顺序】
- **图标**：残暴（`RzdiyBrutalityPower`）与研习（`RzdiyStudyPower`）改用《杀戮尖塔》一代对应能力图标 `Icon_Brutality.png` / `Icon_Study.png`（128×128，来源 slaythespire.wiki.gg），落到 `assets/images/powers/rzdiyBrutalityPower.png` / `rzdiyStudyPower.png`；不再使用死亡收割 / 勤学精进卡图。其余五种能力图标不变。
- **动画顺序**：战斗开始时仍按稳定随机施加 6 次能力；施加完成后新增动画等待（快速模式 0.8s / 标准模式 1.6s；游戏速度 Instant 或非交互模式跳过）。能力施加的图标/文字动画（`NPowerAppliedVfx`）约持续 1.25 秒，加上本体 `CombatBegan` 后固定等待的 0.5s（快速）/1s（标准），保证最后一项能力动画播完后，首回合的残暴（扣血抽牌）、研习（回合结束塞洞察）、虚空之唤（抽牌前塞虚无牌）、倦怠（塞悲伤）等 buff 才开始结算。若 6 次全部施加失败则不额外等待；等待异常只记日志，不影响战斗开始。
- 说明：等待在 `BeforeCombatStart` 内、对持有 188 的同一局各端一致执行；`PackLog.Info("RzdiyHex188", ...)` 会记录已施加数量与等待秒数，便于实机核对。

【诅咒项链：控制台/中途获取时地图不刷新修复 + 火堆版文本】
- **根因**：`NNormalMapPoint.UpdateIcon` 的隐藏后缀只会在节点重新执行 `UpdateIcon` 时生效。正常选海克斯/开局时地图节点随后创建，所以有效；但通过控制台（或其它模组）在**地图已打开后**补发 117 时，已有节点不会自动重跑 `UpdateIcon`，117 的 `AfterObtained` 只清了本机字迹，没有刷新节点图标，于是地图仍显示原房间类型。最新日志中可见 `cleared local player map drawings (player-hex-117-selected)`，但没有对应的图标刷新。
- **修复**：`FireCurseMap` 新增 `RefreshLocalMapPointVisuals`（调用 `NMapScreen.RefreshAllPointVisuals`，带空引用/异常保护与日志）；117 的 `AfterObtained` 与 `AfterRemoved` 都立即刷新；169 的激活/停用状态变化（`SetMonsterHexesForAct`）时刷新；新增 `shared.fire-curse.map-open-refresh`（`NMapScreen.Open` 后缀），每次打开地图按当前敌我诅咒状态刷新节点图标。覆盖开关开启的火堆诅咒与关闭时的旧「全部未知」规则，也兼容控制台补发/移除、其它模组直接增删遗物。
- **火堆版文本（开关开启时，11 语同步）**：
  - 我方诅咒项链（117）：`在回合开始时获得能量，你无法看清火堆以外的房间类型`
  - 敌方诅咒项链（169，描述与敌方预览）：`你无法看清火堆以外的房间类型`
  - 不再在小字中展开“其余显示未知/图例不能高亮/清除字迹”等说明；关闭开关时的基础描述（117「无法看到地图上的房间类型」、169「前方 3/2/1 层以外」）保持不变。
- 说明：新增 `shared.fire-curse.map-open-refresh` 是普通可选后缀；117/169 的原有 `UpdateIcon` 隐藏补丁与图例/字迹逻辑不变。

【验证与兼容性】
- 构建：0 警告 0 错误；离线测试通过（新增 `CheckRound237Rules`：11 语逐字文案、新图标映射/PNG 128×128/哈希、动画等待常量与 IL 调用、117/169/Open 地图刷新 IL、补丁元数据）；validator 通过；PCK verify 通过（290 plain / 244 image，新增 2 张能力图标）。
- 补丁：212 → 213（仅新增 `shared.fire-curse.map-open-refresh | postfix 400 | NMapScreen.Open(Boolean)`；models 309 与 vanilla 方法指纹 161 不变）。
- 本轮未启动游戏实机：控制台补发 117 的刷新路径按用户 15:34 日志定位并通过离线 IL/单元测试验证，未在游戏内点击确认；五重战神动画等待时长（0.8s/1.6s）建议实机确认观感。
- 发布：GitHub 与创意工坊均上传 0.1.49。


## 0.1.48

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【火堆诅咒开关小字】
- 杂项「是否启用火堆诅咒」下的小字改为：「使诅咒项链的“房间类型不可见”效果不可使用右侧的便捷框观察，并添加只显示火堆内容的效果」（逐字；不包含外层引号，保留“房间类型不可见”的中文引号，无句末标点）。
- 仅文案变更；开关的保存/取消/重置，以及火堆版描述、图例与地图显示行为都不变。

【树叶药膏 × 营养汤 × 发放入口（规则统一）】
- **统一口径**：只要牌库中还有至少一张可变化的基础打击或基础防御，树叶药膏就照常出现；领取时正常失去 12 点最大生命，并只变化可变化的基础打击/防御（打击与防御各至多一张），不可变化的牌（如营养汤赋予 Eternal 的基础打击）保持原样。牌库完全没有基础打击/防御，或它们全部不可变化（例如营养汤锁完全部基础打击且没有可变化防御）时，不出现树叶药膏。
- **本轮补齐**：涅奥事件（开局先古之民）的诅咒选项也接入同一判定。无可用目标时不再提供树叶药膏；有可用目标时完全不变。新增 `shared.leafy-poultice.neow-filter`（`Neow.get_CurseOptions` 后缀，仅过滤树叶药膏）。
- **其它入口复核**：宝藏发掘（062）、瓦库的收藏（025）、巨型产业（063）、涅奥的遗产（150）维持 0.1.44 的过滤与安全变牌逻辑；025 在无可用目标时继续重抽换下一件。
- **现场根因复核**：0.1.44 之前，玩家先经 062 拿到营养汤（4 张基础打击 Eternal）后，再在休息处挖到树叶药膏：原版先扣 12 最大生命，再对 Eternal 打击构造变牌并抛异常，表现为「扣了血但一张牌都没变」。本轮用 12-29 该局牌组（4 张 Eternal 打击 + 3 张可变化防御 + 营养汤）离线复现：0.1.48 的 062 池保留药膏，领取后最大生命 75→63、只变化 1 张防御，4 张 Eternal 打击不变；把防御也全部锁住或移除后，062/025/063/150 四池与涅奥诅咒选项均不出现药膏；025 跨 241 个楼层抽样，有目标时命中 3 次，无目标时 0 次。
- **未改变**：营养汤（TezcatarasEmber）的 0 费 / Eternal / +3 伤害；其它遗物、卡池、掉落概率、跳过规则与文案。
- **验证说明**：本轮未启动游戏实机；以上为离线真实存档 harness（真实 `NutritiousSoup` / `LeafyPoultice` / `Neow` 与四池代码路径）与离线测试结果。

【验证与兼容性】
- 构建：0 警告 0 错误；离线测试通过（新增 `CheckRound236Rules`，覆盖新小字逐字、营养汤锁打击/全 Eternal/仍有可变化牌矩阵、涅奥过滤补丁存在）；validator 通过；PCK verify 通过（290 plain / 242 image）。
- 补丁：211 → 212（新增 `shared.leafy-poultice.neow-filter` 后缀；models 与 vanilla 方法指纹不变）。
- 发布：GitHub 与创意工坊均上传 0.1.48。


## 0.1.47

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【文案同步（以工作簿 E 列为准）】
- **飞翔之火（073）**：游戏内描述改为「位于火堆节点时，你下一步行动可以无视当前的路线」（原样、无句号，不添加“离开休息处/下一层任意节点”等额外说明）；H 列、图标描述块与 11 语 description 同步。
- **登神长阶（092）**：删除 E 列括号内的内部说明“同more upgrade”（不显示），游戏内描述改为「卡牌可以无限强化，每一场普通/精英/首领战胜利后，随机升级一/二/三张牌。」；纯文本、不加上色标记，保留“一/二/三”写法；11 语 description 同步。

【火堆飞行（072 联谊之火 / 073 飞翔之火 / 074 回溯之火）实机修复】
- **根因**：实机同时持有三火时，073 的整行放行经 `Hook.ShouldAllowFreeTravel` 始终生效；而 072/074 依赖的 `MapTravel.GetTravelablePointsFrom` 后缀在实际运行中被 JIT 内联进已打补丁的 `NMapScreen.RecalculateTravelability` 包装器，实机主路径根本不执行，因此只有 073 有额外候选。离线测试直接调用 `MapTravel.GetTravelablePointsFrom`，掩盖了该问题。
- **修复**：新增 `FireFlightTravel.CollectTravelableForRest`，在 `map.last-row-travel` 的 `NMapScreen.RecalculateTravelability` 后缀里直接合并原版候选与本地持有者的 072 同排、074 上一排未访问节点并去重，逐个设 `State=Travelable`；最后一行首领前原版提前返回时也照常补候选。`map.fire-flight.extra-travel` 仍保留给直接调用 `MapTravel.GetTravelablePointsFrom` 的代码/测试兼容，但不再作为 UI 的唯一依赖。
- **保留交互**：休息处未完成时 `IsTravelEnabled=false`，候选与原版前方节点一样只读；休息结束/允许旅行后由 `map.fire-flight.enable-recalculate` 重算，候选随 `State` 变化立即刷新为可点；073 继续使用 `ShouldAllowFreeTravel` 与多人羽翼之靴补丁，`map.revisit` 与历史行槽/光标补丁不变。
- **实机验证**：在用户当前存档（休息处、同时持有 072/073/074）中，修复前候选仅 `(0,6)(2,6)(3,6)(5,6)`；修复后日志 `fire-flight: added 7 extra candidate(s) from row 5`，11 个候选全部显示且预览点击只读；休息结束后实点 072 同排 `(4,5)` 与 074 上一排 `(5,4)` 均成功进入对应房间。

【死亡证明（010）持久化与选择记录兼容】
- **现象**：死亡证明先记录本幕选择（`RecordRuneChoice(selected=010)`）再在 `AfterObtained` 里移除自己并发放另一个海克斯 B；实际持有 B 而固定记录仍是 010。读档恢复/选择日志回退会把本幕当作未决（二、三幕仅靠选择记录恢复），可能重开选择或重发 010；此外在已完成的先古事件（如 Neow）经 GM/其它效果获得 010 后选完 B，原版 Save&Quit 不写档，重启会回滚到发 010 之前。
- **修复**：
  - 先完成选择再 `Remove + Obtain`；取消/无选择时保留 010，不再出现“010 没了、B 也没拿到”。
  - 在本幕海克斯选择进行中选到 010 时，发完 B 后把本幕当前玩家最后一条 `selected=010` 的固定选择记录改写为 `selected=B`，并把 B 补进 `options`（`DeathCertificateChoiceRules` + `HextechInternals.TryRewriteDeathCertificateChoice`）。读档恢复 `ActRecovery` 与 `RuneSelectionJournal` 回退均认实际持有的 B，不再重开选择/重发 010；单机与联机选择流程均适用。
  - 仅当当前房间是已完成的先古事件（`EventRoom.IsPreFinished`）时，在发完 B 后调用 `PackSave.SaveRunAsync` 补一次安全存档，使 Neow/GM 场景重启后 B 仍保留、010 不在、历史不重复；不在普通事件/战斗/宝箱/商店/休息处内强行存档，保持原版回滚语义，避免重开或污染地图历史。
  - 在幕选择流程内不提前存档，由上游在 `SetStageResolved` 后统一持久化。
- **弑神者（093）核对**：`AfterCombatVictory` 发奖发生在战斗结束自动存档之前，奖励自然落盘；待发计数 `SavedPendingKillRewards` 持久化，读档不重复发奖；无需改代码。
- **离线回归**：Neow 场景发放 B 后自动存档 1 次，重载保留 B、无 010、历史仍 1 条；幕选择进行中存档后，记录由 010 改为 B、`journalFallback` 恢复 B（非 010）、`IsStageResolved` 恢复为真；093 嵌套 010 场景与重载无重复。

【卡牌外观：无色框架 + 一代卡图外框】
- **新增卡统一无色框架**：26 张新增卡改用新基类 `RzdiyOwnerPoolTokenCard`（`VisualCardPool=TokenCardPool`，`card_frame_colorless` 无色框架/能量图标）；`085 发掘` 由 `Rare + IroncladCardPool` 改为 `Token + TokenCardPool`，不再显示铁甲红框/金色 Rare 横幅；卡池归属（`Pool`）、发掘选牌、升级、费用、关键词保持不变。九张兽药卡同样无色框架。
- **杂项新增「是否启用一代卡图」**：位于「是否启用火堆诅咒」之后，小字为「为一代的海克斯卡牌添加对应一代稀有度边框」；开关持久化在 `user://HextechRunesrzdiy220/rzdiy220_config.json` 的 `gen1_card_art_enabled`（默认关，旧配置缺字段按关；与火堆诅咒共用保存/取消/重置）。
- **一代外框**：开启后给 19 张明确的一代（《杀戮尖塔》1）卡牌叠加对应一代稀有度的外框（我方 17 张：Exhume/Pressure Points/Ghostly Armor/Recursion/Fission/Immolate/Phantasmal Killer/Seek/Insight/Consume/Heatsinks/Fasting/Lesson Learned/Deus Ex Machina/Miracle/Necronomicurse/Reaper；本体 2 张：Catalyst、Reprogram）。普通灰 `#C8C8C8`、罕见青 `#64DAE3`、稀有金 `#F6BA43`；实现为 `PortraitBorder` 图框副本 + 5px 整卡外缘描边，插在附魔/异常覆盖层与标题横幅之下，`NCard.UpdatePortrait` 后缀刷新、`OnReturnedFromPool` 后缀隐藏；关闭/非一代/Ancient/材质失败时保持原卡框。九张兽药卡与本体其余 13 张原创卡不套一代框。

【火堆诅咒开关小字与文本一致性】
- 在「是否启用火堆诅咒」下方补逐字小字：「使诅咒项链的房间类型不可见不可使用右下角便捷框观察，并添加只显示火堆内容的效果」；小字沿用本体 `CreateBooleanOption` 的 description 参数格式。
- 开启火堆诅咒后，117/169 的火堆版描述与代码对齐为：地图上只保留火堆的房间类型可见，其余房间类型显示为未知；无法使用图例高亮其他房间类型；117 获得时 / 169 选择（激活）时清除本机地图字迹。11 语同步重写。
- 补齐敌方诅咒项链 169 的 9 个非英语 title/description/flavor/enemyDescription/火堆版译文，标题与 117 各语一致；配置界面、图鉴、选择界面与敌方预览均走 `LocString.GetRawText`，已核对会命中火堆版覆盖。

【验证与兼容】
- 构建 0 警告 0 错误；离线测试通过（新增 `CheckRound235Rules` 与 `CheckRound234FireFlightRules` 的 UI 路径/IL 回归断言）；`validate_content.py` 通过；PCK verify 通过。
- 补丁：209 → 211（新增 `ui.gen1-card-art.overlay`、`ui.gen1-card-art.pool` 两个可选后缀；其余补丁目标/种类/顺序不变；models 与 vanilla 方法指纹不变）。
- 实机仅验证火类修复：072 同排、074 上一排点击进房与休息处预览只读；卡图外观、配置菜单布局/开关保存、010 选择界面均未实机点击验证（已离线测试/结构模拟）。


## 0.1.46

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【火堆飞行（072 联谊之火 / 073 飞翔之火 / 074 回溯之火）交互对齐】
- **撤销 0.1.45 的预览强制可点**：删除 `rune.rzdiy-072.rest-site-preview`；本包不再修改 `NMapPoint.IsTravelable`。火堆未完成时，额外节点与原版前方节点一样只读（`IsTravelEnabled=false`），不会被提前点击或跳过休息选项。
- **统一候选与判定**：新增 `map.fire-flight.extra-travel`，在 `MapTravel.GetTravelablePointsFrom` 中按本地持有者追加 072 同排未访问、074 上一排未访问候选并去重；073 继续使用与「羽翼之靴」相同的原版 `ShouldAllowFreeTravel` 整行放行。三类候选与前方路径在 `NMapScreen.RecalculateTravelability` 的同一轮中被置为 `Travelable`，点击仍由原版 `IsTravelEnabled` 控制。
- **休息结束同步**：新增 `map.fire-flight.enable-recalculate`。`NMapScreen.SetTravelEnabled(true)` 且当前位于休息处、本局有火堆飞行海克斯时，调用原版 `RecalculateTravelability` 重算。无论玩家在预览、关闭地图、休息/锻造动画期间如何开关地图，结束后都按当前休息处重新判定并恢复可点；保留 `map.last-row-travel` 与 `map.revisit`。
- **修复 074 回溯历史**：原版把 `MapPointHistory` 当“每行一条”按行号读取；回溯到上一行或回溯后再前进会让历史错位，并把当前房间统计/历史写到错误行。新增 `map.fire-flight.history-append`（最新条放回当前行槽，列表末尾仍是当前房间）、`map.fire-flight.history-current`（`CurrentMapPointHistoryEntry` 按当前行读取，进入下一房间前仍正确指向上一房间）、`map.fire-flight.history-load`（读档修复旧版 074 append-only 历史并初始化当前行；旧 072 行槽存档兼容）。最早到访被后来到访覆盖的楼层仍按原版行槽语义只保留最新记录。
- **联机**：候选仍只由本地持有者看到/点击（与 073 及羽翼之靴多人补丁的既有设计一致；其他玩家按原路线投票，宿主从所有票中随机选，远程投票可落在额外节点上）。历史同步与启用重算按“任一玩家持有”触发，`RevisitPatch` 在全部客户端生效；新增双人本地/远程持有对照测试。
- **回归测试**：`CheckRound234FireFlightRules` 覆盖 6 组单机候选（无/072/073/074/072+074/072+073+074）、6 组双人本地或远程持有候选、历史前进/同排/回溯/再前进、旧 074 读档归一与旧 072 兼容；并校验预览 `IsTravelable` 补丁已移除、所有新补丁已挂载。离线读取用户存档变体验证：122/122 补丁成功，072 得 `(1,6)+(2,5)/(4,5)/(5,5)/(6,5)`，073 得下一行全部（含 `(3,6)/(4,6)/(5,6)`），074 得上一行未访问 `(2,4)/(3,4)/(4,4)/(5,4)`，组合与真实 RunState 回溯/再前进历史均正确。
- 快照：`patches.txt` 209→210（移除 4 个旧 072/074 补丁，新增 5 个 `map.fire-flight.*`）；`models.txt` / `vanilla_methods.txt` 不变。

【验证与发布】
- build 0 警告 0 错误；离线测试通过（含 `CheckRound233EffectsRules` / `CheckRound234FireFlightRules`）；validator 通过；PCK verify 290 plain / 242 image；zip 内 json/dll/pck 与源产物逐字节一致。
- 本轮未启动游戏实机/联机验证；联机请所有玩家使用相同 0.1.46 版本。本版在 0.1.45 基础上修正火堆飞行交互，并包含 0.1.44/0.1.45 的全部改动。


## 0.1.45

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【工作簿同步】
- 宝藏发掘（062）：描述由“本层”改为“每层额外增加 1 层全是篝火的节点”。核对：每幕新地图都会经 `ModifyGeneratedMap → MapAugmentation.Apply` 在首领前追加 1 层 RestSite；幕初获得时 `RefreshCurrentActAsync` 用同种子重生成当前幕；后续幕照常生效；读档保留已保存的当前幕改动。行为不变，补离线结构/幂等回归。
- 生姜与芜菁（080）：免疫对象由“虚弱+易伤”改为“虚弱+脆弱”。`TryModifyPowerAmountReceived` 改为只拦正向施加到持有者的 `WeakPower`/`FrailPower`；负层、0 层、他人、力量等不拦。人工制品仍按原监听顺序先消耗，不重复触发。11 语描述同步为官方 Frail 术语。
- 递归（180）：描述改为“每回合当你首次使充能球满时，获得 1 张带消耗的递归+”。核对原版只有 `OrbCmd.Channel` 向充能球队列加球并在成功入队后派发 `AfterOrbChanneled`；激发/触发只减球，加栏位只会更不满，故“引导后队列满 + 每回合一次”与“首次使充能球满”一致；行为不变，仅改文案、注释与离线回归。边界：BulkUp 缩容后恰好变满不派发充能钩子，不触发。
- 11 语 `relics.json` 同步 062/080/180 共 33 条；其余键未动。

【联谊之火（072）修复与兼容】
- 根因：休息处尚未可旅行（未选完选项，或选择选项后的结算动画期间）从顶栏打开地图时，`NMapScreen.IsTravelEnabled=false`。072 的候选虽已由 `MapTravel.GetTravelablePointsFrom` 后缀标为 `Travelable`，仍被 `NMapPoint.IsTravelable` 拦下；节点颜色只看 `State`，所以呈现“亮着却点不动”。离线读取用户当前存档备份实测：持有 `RZDIY_HEX072_RUNE` 时，从 `(0,5)` 休息处调用 `GetTravelablePointsFrom` 返回 `(1,6)` 以及同排 `(2,5)/(4,5)/(5,5)/(6,5)`；移除 072 后只返回 `(1,6)`。候选计算、遗物查找和历史归并没有失效。
- 修复：新增 `rune.rzdiy-072.rest-site-preview`（`NMapPoint.get_IsTravelable` 后缀）。仅当本地持有 072、当前节点为休息处、候选为同排未访问且 `State=Travelable`、地图未启用旅行且不在移动中、且 `Hook.ShouldProceedToNextMapPoint` 允许时，放行点击。正常休息完成后流程不变；原版 `RestSiteRoom.Exit → BeforeLocalRestSiteExited` 会清空剩余选项并同步完成，不会卡住房间。只放行同排候选，不影响正常下一行节点。
- 兼容/加固：`sideways-travel` 候选去重并记录候选数量日志；072 的可见/可点仍只面向本地持有者，历史归并按任一持有者处理；`074` 回溯之火仍按原流程在休息后可用（本轮未改）。
- 新增 `CheckRound233MapRules`（8 组预览门控矩阵 + 3 个补丁挂载）；`CheckRound233EffectsRules` 覆盖 080 真实 PowerModel、062 增层结构/幂等、180 满槽判断/触发入口与 11 语文案。`patches.txt` 快照 +1（`rest-site-preview`），`models.txt` / `vanilla_methods.txt` 不变。
- 本版包含 0.1.44 的树叶药膏×营养汤安全变牌与宝藏发掘/瓦库的收藏/巨型产业/涅奥的遗产发放池兼容（创意工坊从 0.1.43 直接升至 0.1.45）。

【验证与发布】
- build 0 警告 0 错误；离线测试通过（含 `CheckRound233EffectsRules` / `CheckRound233MapRules`）；validator 通过；PCK verify 290 plain / 242 image；zip 内 json/dll/pck 与源产物逐字节一致。
- 离线加载用户存档备份验证 072 候选（非实机）；本轮未启动游戏实机/联机测试，联机请所有玩家使用相同 0.1.45 版本。



## 0.1.44

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【树叶药膏 × 营养汤：安全变牌兼容】
- 根因：营养汤（NutritiousSoup）会给牌组中所有基础打击附魔「特兹卡塔拉的余烬」（TezcatarasEmber），添加 `Eternal` 并变为 0 费；牌库中的 `Eternal` 牌 `IsTransformable=false`。原版树叶药膏（LeafyPoultice）先扣 12 点最大生命，再直接取牌库第一张基础打击/防御构造 `CardTransformation`，而构造函数会对不可变化的牌抛 `InvalidOperationException("Non-removable cards cannot be transformed!")`；异常沿 `RelicCmd.Obtain` 传播，导致变牌中止，并会打断宝藏发掘、瓦库的收藏、涅奥的遗产、巨型产业等发放/领取流程。
- 新增补丁 `shared.leafy-poultice.safe-transform`（`LeafyPoultice.AfterObtained` 前缀，Priority.Low，CopiesVanillaLogic）：只在原版会选中不可变化牌、把同一张双标签牌选两次、或根本没有可变化目标时接管；正常牌组仍走原版。安全路径只选择可变化的基础打击与基础防御（互不重复），跳过营养汤等造成的 `Eternal` 牌；至少有一个可变化目标时才扣 12 点最大生命并变牌，一个都没有时跳过（不白扣血）。扣血后会按原版顺序重新读取牌库并挑选目标；异常只记日志，不再中断发放流程。
- 发放池兼容：`AncientRelicSetup` 新增无副作用的 `IsAvailableForGrant`，要求树叶药膏至少有一张可变化的基础打击/防御；`TryPrepare` 同步接入，覆盖宝藏发掘（062）、瓦库的收藏（025）、巨型产业（063）。涅奥的遗产（150）的涅奥遗物池额外过滤不可用树叶药膏。0.115.0 的瓦库选项不含树叶药膏/营养汤，不受影响；尖端发明家（094，仅计数遗物）、会员卡（115，仅商店稀有度）、死亡证明（010，仅海克斯）等路径不会发放树叶药膏。
- 无打击/防御：若牌库里至少还有一张可变化的基础打击或防御，照常变化可用的一张或两张并扣 12 生命；若两者都没有、或存在但全被 Eternal 锁住（例如营养汤后没有防御、或所有打击都被附魔），不变化、不扣最大生命，且上述发放池会直接跳过该遗物。同一张牌同时带打击/防御标签时只变化一次。
- 新增 `CheckRound232Rules`：13 组树叶药膏目标选择矩阵（正常、营养汤锁打击、无防御、无打击、空牌库、非基础牌、前一张被锁后一张可用、双标签同卡、无目标等）、遗物池可发放判定，以及基础打击/防御标签回归。
- 快照：新增 1 个补丁与 `LeafyPoultice.AfterObtained` 的 2 条原版方法指纹；`models.txt` 不变；`docs/patches.md` 增补照抄原版步骤说明。

【验证与发布】
- build 0 警告 0 错误；离线测试通过（含 `CheckRound232Rules`）；validator 通过；PCK verify 290 plain / 242 image；zip 内 json/dll/pck 与源产物逐字节一致。
- 本轮未实机验证；联机请所有玩家使用相同 0.1.44 版本。


## 0.1.43

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【敌方蛇吞象：界面数值修正为 4%】
- 0.1.28 已把实际结算与 `description` 改为 4%，但敌方海克斯悬浮提示实际读取的 11 语 `rzdiyHex165EnemyRune.enemyDescription` 仍保留 5%，导致玩家看到“数值未改”。本轮 11 语统一为 4%，与代码、工作簿 E198/H198/块 200 对齐。
- 逻辑抽出 `PoisonMaxHpPercent = 4m` 与 `PoisonStacksFor(maxHp)`（`floor(最大生命 × 4%)`，至少 1 层）；触发条件（每场战斗敌方首次造成伤害）、中毒施加对象/来源与豁免不变。
- 新增 `CheckRound231Rules` 覆盖 10 组生命上限数值与 11 语文案。

【升级：新生之喜：修复先古牌候选池】
- 原实现从 `owner.Character.CardPool` 找先古牌；储君职业池里排除 `ArchaicTooth` 转化牌后仅余 `TheSealedThrone` 1 张，`EventCardPool` 的 9 张先古（其中 7 张可战斗生成）与全部角色池合计 6 张可生成先古牌都未完整进入候选池。
- 改为 `ModelDb.AllCardPools` 收集先古牌：排除 `ArchaicTooth.TranscendenceCards` 转化牌与 `CanBeGeneratedInCombat=false` 的 `Abundance`/`NeowsFury`；通过 `GetUnlockedCards` 遵守解锁与联机约束，并检查 `IsAllowedInRun`；与无色战斗池合并、按 ID 去重后继续用 `HextechStableRandom.PickDistinct` 稳定抽取。
- 全解锁典型池由 63 无色 + 1 先古 = 64 扩为 63 无色 + 13 先古 = 76；抽 3/4 张时至少 1 张先古的概率约由 4.7%/6.3% 提升到 43.5%/53.6%（随解锁/联机约束浮动）。生成张数（`DynamicVars.Cards`：3/4）、牌入手处理与文本不变，仍只对持有者本人生效。
- 新增真实卡池回归：13 张可生成先古牌清单、EventCardPool=7/RegentCardPool=1、合并池 76 张且无重复。

【086「你强化不过我」工作簿同步】
- 保留用户本轮对 `新增海克斯` C87「联机」、D87「金」、E87 去括号的改动；`图标与描述` 块 89 头同步为「86. 你强化不过我 ｜ 联机 ｜ 金（Gold）」。
- 代码登记本已为 `Gold` + `IMultiplayerOnlyHex`（仅联机、跨角色），效果/H/11 语不变；单人白银版 181（`RzdiyHex055SoloRune`）不变。

【验证与发布】
- build 0 警告 0 错误；离线测试通过（新增 `CheckRound231Rules`）；validator 通过；PCK verify 290 plain / 242 image；`models.txt` / `patches.txt` / `vanilla_methods.txt` 三个快照无变化；zip 内 json/dll/pck 与源产物逐字节一致。
- 本轮未实机验证；联机请所有玩家使用相同 0.1.43 版本。


## 0.1.42

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【咬人队友：稀有度改为银，换同构图银色图标】
- 「咬人队友」（151，通用，≥3 人联机）：登记由 Gold 改为 Silver（仍通用、仍要求 ≥3 人且联机）；效果（战斗开始所有队友获得 4 层纸伤难愈）与 H/11 语描述不变。
- 图标由历史图标库金色「一呼百应」（RallyingCallRune）换成同构图银色「升级：群情激愤」（OutrageUpgradeRune，银/铁甲战士，未占用）的 outrageUpgradeRune.png（256×256 RGBA PNG）；块 186 稀有度/K 列银底/图标来源与历史图标库占用同步（G340 清空 → G358 记「183 咬人队友」）。

【最大生命归零：敌方占场/结算与同生共死复活兼容】
- 原版口径：0.115.0 的 `CreatureCmd.LoseMaxHp` 会把上限夹到至少 1（`Math.Max(1, newMaxHp)`），所以至亮之焰、纸伤难愈等正常游戏内不会把 MaxHp 留成 0；在 MaxHp=1 时再失去会先造成致死伤害（上限仍变 1，随后按死亡/复活流程处理）。只有外部效果/模组直接 `SetMaxHp(0)` 或把上限写成 0 时，才会出现真正的 0 上限。
- 敌方：`RzdiyHex186EnemyPower` 新增 `CanBeginLifeLinkRevive(MaxHp, hasOtherAliveEnemy)`，要求 MaxHp>0：MaxHp 归零时不再安排/保留生命链接复活，`ShouldCreatureBeRemovedFromCombatAfterDeath` 直接移出，`ShouldOwnerDeathTriggerFatal` 视为真正致命；避免死敌人留在 `Enemies` 里继续走行动状态机或等待无法成功的复活。
- 敌方兜底：新增 `ZeroMaxHpCompat.EnemyZeroMaxHpRemovalPatch`（`Hook.ShouldCreatureBeRemovedFromCombatAfterDeath` 后缀）：敌方死亡且 MaxHp≤0 时，若留场原因只有 `IllusionPower`/`ReattachPower`/敌方同生共死这类只能靠 Heal 复活、不能恢复上限的能力，则强制按死亡移出；存在 `AdaptablePower`/`SteamEruptionPower` 或其它模组复活能力时保持原判定（它们可能自行恢复上限）。防止千足虫接续/千面幻象等死亡占场卡住结算。
- 我方「同生共死」（187）：`ReviveOneAsync` 在治疗前若 MaxHp≤0，先 `SetMaxHp(1)` 再按 25%（至少 1）治疗；避免 Heal 被 MaxHp=0 截成 0 造成复活失败、死亡玩家留在场上。
- 我方兜底：新增 `ZeroMaxHpCompat.PlayerReviveHealPatch`（`CreatureCmd.Heal` 低优先级跳过前缀，条件仅限「死亡玩家且 MaxHp≤0 且治疗量>0」）：先恢复最大生命到 1 再走原治疗，覆盖同生共死与战斗结束的原版 `ReviveBeforeCombatEnd`，避免多人战斗结算时死亡玩家无法复活、拿不到奖励/投不了下一幕票而整局卡死。
- 新增补丁已登记 `docs/patches.md`；`patches.txt` +2 补丁、`vanilla_methods.txt` +2 条（`CreatureCmd.Heal` 及其 async 状态机），`models.txt` 无变化（快照已按预期更新）。

【测试】
- 新增 `CheckRound230Rules`：151 登记为 Silver/通用；`RevivableMaxHp`、`ReviveHp(0/1/4/8)`、`CanBeginLifeLinkRevive`；`ZeroMaxHpCompatRules` 的玩家治疗恢复与敌方移除判定矩阵。
- 构建 0 警告 0 错误；validator、离线测试通过；PCK 校验 290 plain / 242 image；快照差异仅上述预期项。

【注意】
- 本轮未实机验证：咬人队友银色显示/图标；外部把 MaxHp 设为 0 时敌我双方的结算/复活；至亮之焰在 MaxHp=1 时致死与 187 复活循环需实机确认。
- 联机请所有玩家使用相同版本。

## 0.1.41

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【敌炸弹人：千足虫等固定站位场景的炸弹卡出屏幕/点不到修复】
- 现象与根因：千足虫精英（DecimillipedeElite）是自定义场景遭遇（HasScene），3 个固定槽位 segment1~3 被三节身体占满；旧逻辑 `PlaceBesideLastEnemy` 尝试把气态炸弹放到最右敌人右侧，超出可用宽度后掉到锚点下方（按千足虫镜头缩放 0.87 后约 y=946），落入屏幕下缘/手牌区，玩家点不到。
- 修复：新增纯几何 `BombLayoutRules.ChooseBesideFormation` 与 `BombLayout.PlaceForSceneEncounter`，对「自定义场景 + 固定槽位」且无空槽的遭遇使用同排摆放：优先最右敌人右侧；右侧放不下则放最左敌人左侧（千足虫落在最左段左侧，约 x=681、y=694）；两侧都放不下也夹在同排屏幕内，绝不再掉到第二行。
- 覆盖千足虫精英及同类固定槽位场景遭遇（槽位用尽时）；无槽遭遇的 `PositionEnemies` 重排与普通槽位路径不变。敌方炸弹人的文案、阈值与 11 语不变。

【紧急降落：改为仅第三幕出现】
- 工作簿 C48 归类改为「储君（仅第三幕出现，括号内容不显示）」。`RzdiyHex016Rune.IsOfferedInAct` 由 `CurrentActIndex > 0` 改为 `CurrentActIndex == 2`：只在第三幕（索引 2）进入候选池；第一、二幕及其它幕索引不出现；仍要求牌组中有可变化的基础打击；跨角色解锁（082 等）同口径生效。
- 稀有度（银）、角色池（储君）、效果与 11 语/H 描述不变；工作簿块 50 头、J48、J29、改动记录 329 同步；E 列未改。

【测试】
- 更新回归为 `CheckRound229Rules`：016 仅第三幕（索引 0/1/3 不可选、2 可选；登记仍 Silver/Regent）；BombLayoutRules 三案（千足虫同排左侧、右侧有余量、两侧均不足时夹在同排屏内）都保证留在敌人同一行且完整在屏幕内。
- 构建 0 警告 0 错误；validator、离线测试通过；PCK 校验 290 plain / 242 image；测试快照无变化。

【注意】
- 本轮未实机验证：千足虫等场景遭遇中气态炸弹实际落点与点击手感、以及紧急降落仅第三幕出现需实机确认。
- 联机请所有玩家使用相同版本。

## 0.1.40

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【紧急降落：第一幕不出现】
- 「紧急降落」（016，储君，银）：归类改为「储君（第一幕不出现，括号内容不显示）」。`RzdiyHex016Rune.IsSelectable` 在原有「牌组中有可变化的基础打击」条件前增加 `RunState.CurrentActIndex > 0`：第一幕不再进入候选池，第二幕起恢复；跨角色解锁（082 等）同样保留该幕次条件（同 039 的「第一幕不出现」口径）。
- 稀有度（银）、角色池（储君）、效果与 11 语/H 描述不变；新增 `IsOfferedInAct` 纯规则与离线回归。
- 工作簿：C48（用户已改）、块 50 头、J48 备注与改动记录 328 同步；E 列未改。

【测试】
- 新增 `CheckRound228Rules`：016 第一幕 `IsOfferedInAct(0)=false`、第二/三幕为 `true`；登记仍为 Silver / Regent。
- 构建 0 警告 0 错误；validator、离线测试通过；PCK 校验 290 plain / 242 image；测试快照无变化。

【注意】
- 本轮未实机验证：第一幕候选池不再出现 016、第二幕起恢复、与 082 跨角色解锁及联机候选一致性需实机确认。
- 联机请所有玩家使用相同版本。

## 0.1.39

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【同步工作簿：超前消费 / 机械动力 / 压片战争 / 农夫乐事】
- 「超前消费」（043）：每个商店最多购买的属性锻造器由 4 个改为 5 个；购买上限补丁、货架售价显示与 11 语描述同步。敌方「超前消费」（044）每幕前 2/3/4 个价格翻倍不变。
- 「机械动力」（049）：稀有度由银改为金，角色池仍仅故障机器人、仍仅第一幕出现；图标换成历史图标库中未被占用的金色「升级：重启」（RebootUpgradeRune，金 / 故障机器人）齿轮沙漏图标；效果与 11 语描述不变。
- 「压片战争」（051）：每移除一张牌的最大生命提升由 3 点改为 2 点；至多移除牌组一半的规则不变；11 语描述同步。
- 「农夫乐事」（052）：拾起时由「牌组中所有未附魔牌附魔播种」改为「随机为牌组中一半未附魔的牌附魔播种」（向下取整，与 104 同口径）；此后每次卡牌奖励随机为其中至多 2 张未附魔且可附魔的牌附魔播种（不足 2 张时全部；已附魔或不可附魔的牌不占用名额）。随机选用 HextechStableRandom（拾起盐 `rdiy-052-sown`、奖励盐 `rdiy-052-reward`，含玩家与牌池的稳定盐），保证同种子与联机各端一致；描述及 11 语同步。
- 工作簿 H / 图标与描述块 / 备注 / 改动记录同步更新（不改 E 列原始需求文本）。

【测试】
- 新增 round227 回归：043 购买上限为 5、051 每移除一张 +2、049 登记为金 / 故障机器人、052 拾起（一半向下取整）与每次奖励（至多 2 张）的附魔数量规则。
- 构建 0 警告 0 错误；validator、离线测试通过；PCK 校验 290 plain / 242 image；测试快照无变化。

【注意】
- 本轮未实机验证：049 金稀有度与更换图标在游戏内的显示、052 在拾起 / 卡牌奖励 / 重抽 / 联机下的随机结果需实机确认。
- 联机请所有玩家使用相同版本。

## 0.1.38

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【五重战神：残暴/研习可叠加，倦怠恢复塞悲伤】
- 「残暴」（RzdiyBrutalityPower）与「研习」（RzdiyStudyPower）由 Single 改为 Counter：重复随机到同一效果时按层数叠加。残暴按层数一次失去等量生命并抽等量牌；若把自己扣死则不再抽牌。研习在回合结束时按层数创建等量「洞察」加入抽牌堆，并检查持有者确实参与了该玩家回合（额外回合中未参与者不触发）。
- 「倦怠」：原版 EnnuiPower 的「塞悲伤」数量存在 DynamicVars.Cards 中，直接施加能力不会像原版 Ennui 卡那样自动调用 IncrementSadnessAmount()，导致此前只增加抽牌、不塞悲伤。现在每次抽到倦怠都会调用 IncrementSadnessAmount()；重复抽到时抽牌数与悲伤数按原版 Counter 一起累加。
- 其余五种效果（好勇斗狠/必备工具/机器学习/虚空之唤/倦怠）原本就是 Counter；七种效果现在都能叠加。单次效果施加异常只记日志，不再阻断其余五次随机。
- 描述同步：工作簿 H/块 223 与 11 语补充「重复获得相同效果时会叠加」；残暴/研习能力描述与 smartDescription 同步显示按当前层数结算（`{Amount}`）。

【棱光残块：候选遵循禁用配置与正常选择条件】
- 原因：`CrossCharacterHexes.GetOtherCharacterExclusive` 原先直接遍历登记表，只筛角色/可配置/已持有，绕过了 `disabled_player_rune_ids`，所以棱光残块（082）的自选可能刷出被 ban 的海克斯。
- 改为复用本体 `HextechRunePoolBuilder.BuildSelectableRunePool`：与正常选海克斯同一套过滤（本局有效禁用配置、已持有、互斥、幕次、可用性/角色解锁）。禁用配置取本局有效快照（联机由本局配置同步），不会读取各端本地菜单的差异值。
- 同时收紧跨角色可用性补丁：对本包符文（PackHexRune）只绕过「角色不符」，牌组、幕次、联机等非角色条件仍按 `IsSelectable` 生效；对本体「升级：XX」类符文（CardUpgradeRuneBase）仍检查牌组中是否有目标牌（`MeetsCardAvailabilityRequirement`），避免放出无牌可升的选择。
- 棱镜碎片（081）与棱光残块（082）共用上述候选入口；多彩结晶（083）、裂变：棱彩阶（053）、弑神者（093）、死亡证明（010）已核对走本体候选池/随机发放过滤，不会绕过禁用。
- 棱光残块/棱镜碎片/多彩结晶的描述保持不变；工作簿追加实现备注与改动记录。

【测试】
- 新增五重战神回归：`RzdiyWargodRules.Stacks`（至少 1 层、按层数结算）、残暴/研习 `StackType == Counter`、跨角色候选池入口绑定检查。
- 构建 0 警告 0 错误；validator、测试通过；PCK 校验 290 plain / 242 image；快照无变化。

【注意】
- 本轮未实机验证：五重战神重复抽到残暴/研习/倦怠的结算与 tooltip、棱光残块在禁用配置下的候选、跨角色条件过滤需实机确认。
- 联机请所有玩家使用相同版本。


## 0.1.37

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【毒蛇之吻：改为首次受伤获得 3 点中毒】
- 「毒蛇之吻」原效果为「每场首次受到未被格挡的伤害时，将伤害的一半作为中毒施加给伤害来源」；现改为：每场战斗首次受到未被格挡的伤害时，自己获得 3 点中毒。
- 触发限定为有来源的未格挡伤害（敌人攻击、卡牌自伤、反伤等）；被完全格挡、纯毒伤/无来源扣血和致死一击不触发；Osty/Wuppy 等替身代挡时由实际承伤者承受，不会让玩家误触发。
- 回合开始额外获得 1 点能量的效果不变。11 语描述、工作簿与实现同步。

【同生共死（玩家）：25% 复活与复活状态清理】
- 玩家版「同生共死」的复活生命从生命上限 50% 改为 25%（向上取整，至少 1 点）。敌方「同生共死」（186）仍维持「2 个敌方回合后以 50% 生命复活」，本次仅同步玩家条目。
- 复活时机改为敌方回合结束、下一次玩家回合开始之前（AfterTurnEnd）：所有死亡玩家在重置能量、抽牌以及 BeforeSideTurnStart/AfterPlayerTurnStart 等回合开始 Hook 之前复活，正常获得完整回合；修复旧实现挂在 AfterPlayerTurnStart 时，死亡玩家已被跳过 setup、是否空手 0 能量空过一回合取决于玩家顺序的问题。
- 持有者已死时仍会由 AfterSideTurnEnd 兜底补丁触发；全灭不复活；战斗已结束（敌人全灭）交给原版战斗结束复活，不抢按 25% 复活。
- 状态清理：复活时清空死亡前残留的格挡；恢复基础充能球栏位并清掉死亡残留的球位 UI（修复故障机器人复活后 0 球位）；按原版战斗开始方式从主牌组重建战斗牌，并补齐抽牌堆 UI 计数通知；保留原版死亡清理（能力移除、星清零、Osty 死亡需重新召唤、球内充能球清空、额外临时球位不保留）。
- 11 语描述、工作簿、测试快照与文档同步。

【测试】
- 新增毒蛇之吻规则回归（3 点、每场一次、0/负伤害、无来源毒伤不触发）、同生共死复活血量（25% 向上取整/至少 1）、复活时机与基础球位规则回归；更新补丁快照。
- 构建 0 警告 0 错误；validator、测试通过；PCK 校验 290 plain / 242 image。

【注意】
- 本轮未实机验证：多人局复活时机/持有者死亡、故障机器人球位与球 UI、抽牌堆计数、星/Osty 等状态、毒伤边界需实机确认。
- 联机请所有玩家使用相同版本。


## 0.1.36

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【火堆诅咒：控制面板新增本机开关】
- 「海克斯配置菜单 → 杂项」页新增开关「是否启用火堆诅咒」，默认关闭。仅本机生效，不写入运行配置快照/分享码，多人各端可不同；点「保存并关闭」写入 user://HextechRunesrzdiy220/rzdiy220_config.json，取消不保存，重置当前页回默认。
- 开启后，敌我「诅咒项链」（我方 117 / 敌方 169）的地图效果改为：只保留休息处（火堆）的房间类型可见，其余普通地图节点一律显示为未知；敌方 169 不再按 3/2/1 层距离显示。
- 火堆诅咒生效时，地图右侧图例悬停不再高亮隐藏的房间类型（休息处仍可高亮）；选择我方或敌方诅咒项链时，清除本机玩家在地图上画的所有字迹（联机时同步清除本机玩家的字迹）。
- 开启时，敌我诅咒项链的描述切换为火堆版：我方 117 为「在每回合开始时，额外获得1点能量。你无法看清火堆以外的房间类型。」（及其他语言译文）；敌方 169 中文为「你无法看清火堆以外的房间类型。」（其余语言补键并沿用现有英文底本）。关闭时保持原效果与原描述。
- 说明：开关只改变地图可见性/图例/字迹与描述，不改变能量上限等战斗效果。

【勤学精进：战末升级改为磨刀石式战后展示】
- 原因：斩杀最后敌人时战斗正在收尾（CombatManager.IsEnding），旧实现立即手动升级并播放展示，升级结果与动画挤在战斗结束瞬间，卡牌放入牌组过快。
- 现在：战末斩杀且持有可用的「勤学精进」海克斯时，先累计待升级次数；在战后奖励界面展示前（无奖励战斗则在胜利结算时）用 CardCmd.Upgrade 默认水平预览逐张升级——与战后拾起磨刀石相同的容器、动画与速度。非战末斩杀仍用原 EventLayout 逻辑；没有对应符文（或符文失效）时保留旧的手动战末 fallback。
- 待升级次数保存在 RzdiyHex023Rune 的存档字段 SavedPendingLessonUpgrades；战末存档发生在奖励界面之前，读档回到奖励流程时会补上；新战斗开始清理异常残留；无可升级牌或牌不足时消费后静默结束，不重复、不囤积。
- 边界：无奖励战斗没有奖励界面，动画仍以同形式播放于胜利结算瞬间；奖励界面淡入的前 0.25–0.5 秒可能与该动画入场重叠（未阻塞奖励界面）。

【涅奥的遗产 × 欧洛巴斯之触】
- 审计：本体欧洛巴斯之触的 Starter 识别会跳过本包海克斯符文，不会把「涅奥的遗产」换成头环；玩家通过欧洛巴斯获得进阶版初始遗物后，150 原移牌逻辑找不到原版初始遗物，本来就会免费发 4 个。先取得 150 再取得欧洛巴斯时，若角色初始遗物已被 150 移除，欧洛巴斯不会替换任何符文或遗物。
- 新增：已持有欧洛巴斯之触时，150 不再进入正常刷新（IsSelectable=false，覆盖候选/重随/锻造/随机符文池）；但可通过直接发放/事件等手段取得。此类取得时 AfterObtained 明确跳过移除步骤（不碰进阶版或任何遗物），免费发放 4 个涅奥遗物，并记录 Info 日志。
- 兼容修复：审计发现手摇鼓（RzdiyDamaruRelic）是未登记为自定义的 Starter 海克斯遗物；在「先由 009/150 移除初始遗物、后遇欧洛巴斯」时会被上游误当角色初始遗物换成头环。本轮只在欧洛巴斯的 Starter 识别处把手摇鼓视为海克斯 Starter，并在查找真正角色初始遗物时跳过它；不改全局 IsHextechCustomRelic，避免影响检视/图鉴。

【巨型产业：每个遗物货位独立概率先古】
- 原逻辑：初始固定第 1 个遗物货位必出随机先古，其余两格普通；补货只在买走先古时再补先古，普通货位永远普通。
- 现在：玩家持有巨型产业时，商店初始 3 个遗物货位以及每次买走遗物后的补货货位，各自独立以 1/3 概率成为随机先古遗物（期望仍约 1 件/店；可为 0～3 件）；同一商店多格先古不重复，无可用先古时该格退回普通。补货不再“先古补先古”，普通/先古货位每次补货都重新判定。
- 普通结果保持原版稀有度与遗物池；先古价格仍为 500～888，涅奥先古 100～250；会员卡特殊商店不替换；本体随机锻造器条目不受影响。初始与补货的 RNG 消耗次数、稳定随机盐（玩家/幕/层/货位/购买计数/金币）与多人确定性已保持；补货补丁标记 CopiesVanillaLogic，docs/patches.md 同步。

【测试与兼容】
- 新增纯函数回归：火堆诅咒地图规则（我方/敌方隐藏规则、图例白名单、首次选择清字迹）；原有阶段档位、均匀抽取等回归继续通过。
- 快照：models.txt 新增 SavedPendingLessonUpgrades；patches.txt +9（火堆诅咒地图/图例/描述、开关注入、欧洛巴斯手摇鼓兼容）；vanilla_methods.txt 新增 NMapScreen.HighlightPointType 指纹。
- 构建 0 警告 0 错误；validator、测试通过；PCK 校验 290 plain / 242 image。

【注意】
- 本轮未实机验证；火堆诅咒开关 UI、地图字迹清除/图例高亮、战后升级动画与 063 商店分布需实机确认。
- 联机请所有玩家使用相同版本。


## 0.1.35

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【调整：涅奥的遗产改为真正等概率随机，不再“骨头优先”】
- 0.1.34 虽然随机抽 4 个，但把「涅奥的骨头」排在发放队列最前：抽到它时会固定先发骨头，其他遗物被提前发放时也会优先顺延到骨头；这不是等概率随机。
- 现在每一步都从当前所有未持有、且允许出现在涅奥的遗物里等概率抽 1 个，共直接发放 4 个互不重复的涅奥遗物；不设骨头优先，也没有固定兜底顺序。
- 若前一件遗物的效果（如涅奥的骨头、胶囊）提前发放了池中其他遗物，下一抽先剔除已持有项，再从剩余池中均匀补位；仍保证直接发满 4 个（可用池不足时记录告警）。
- 骨头与其他遗物完全同概率；若已持有骨头，它不参与抽取（否则又会少给 1 个新遗物）。常见单人/多人局约 28–29 件可选池时，单看 4 次直接抽取，每件入选概率约 4/28～4/29（约 14%），不再是必出或优先，位置也随机。
- 选用稳定随机（同一种子各端一致）；模组新增的涅奥事件遗物若进入涅奥池会自动纳入。

【审计：瓦库的收藏 / 巨型产业 不会漏骨头】
- 瓦库的收藏（025）：池为全部先古之民的全部可能选项，包含涅奥的骨头；不排除已持有，可重复获得；奖励固定发给玩家且不可跳过，没有“已持有就跳过”的分支。未发现漏骨头。
- 巨型产业（063）：池为 ModelDb.AllRelics 的 Ancient，含 EventRelicPool 里的涅奥的骨头；骨头按涅奥遗物定价 100～250；未持有时可正常上架（每次商店仅 1 个先古货位，从约百件先古遗物里抽 1 件，命中骨头约 1%），已持有时按所有遗物通用的“不重复上架”规则排除。未发现硬编码漏骨头。
- 同类加固：025 / 063 / 062（宝藏发掘）的遗物池改用 IsAllowedAtNeow（默认等价于 IsAllowed）；涅奥的「万花筒」「卷轴盒」把牌池解锁条件写在 IsAllowedAtNeow 里，避免条件未满足时发放/购买/挖出后出错。骨头不覆写该条件，未持有时照常可出现/可挖出。

【测试】
- 新增均匀抽取纯函数回归：6000 组种子下 8 件池（骨头置首/置尾）、29 件池的入选率与首位率均在容差内；模拟骨头/胶囊提前发牌后仍补满且不重复；覆盖池耗尽、空池、越界。
- 构建 0 警告 0 错误；validator、测试通过；PCK 校验 290 plain / 242 image。

【注意】
- 涅奥的骨头自身的两条遗物奖励仍按原版逻辑发放（原版不排除已持有）；本符文只保证自己直接发放的 4 个不重复。
- 联机请所有玩家使用相同版本。


## 0.1.34

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【修复：涅奥的遗产只给 3 个遗物】
- 原因：此前固定发 4 个名字带 Neows 的遗物，并跳过已持有；若玩家在涅奥开局已持有其中之一（如涅奥的骨头），实际新增只有 3 个，也不是随机。
- 修复：改为从涅奥事件可能给出的全部遗物池（与「巨型产业」同一口径）中排除已持有后随机选 4 个，不再硬编码 Neows 四件。
- 若池中会再发遗物的涅奥遗物（如涅奥的骨头）提前给出了后续队列里的遗物，则按已持有顺延补位，保证发满 4 个；涅奥的骨头排在发放队列最前。
- 选用稳定随机（同一种子各端一致）；已持有遗物不会被抽到；模组新增的涅奥事件遗物也会自动进入池子。

【注意】
联机请所有玩家使用相同版本。

## 0.1.33

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【撤回：本包对「升级：吊杀」的改动】
- 按用户要求，吊杀属于本体（HextechRunes）的修改范围：移除 0.1.32 的 shared.hang-all-damage-vanilla-stacks 补丁，本包不再修改升级吊杀的伤害倍率。
- 已另附给本体的修改建议与方案（含代码片段、备选方案与测试用例）：让 HextechHangPower 的全伤害倍率计入目标已有的原版 HangPower 层数，同时不替换原版吊杀层数。
- 复核：多次打出动画被取消导致重放中断的问题本体 0.11.0 已修复；人工制品抵消仍按原版吊杀口径。

【保留并复查：敌方海克斯按当前阶段/幕取强度档位】
- 保留 0.1.32 的阶段档位修复（shared.enemy-hex-stage-tier）：自动防御等外部/内置敌方海克斯及本包自算档位海克斯，在额外阶段/阶段错位时取当前阶段/幕对应档位。
- 复查加固：EnemyHexRules.TierValue 的统一口径增加异常兜底（取不到阶段时回退当前幕基准）；复核 0.11.0 的本体方法、全部调用点与快照，未发现新问题。
- 普通三幕与整合运动（ArknightsActs，标准 0/1/2 幕）行为不变。

【注意】
联机请所有玩家使用相同版本。

## 0.1.32

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【升级：吊杀：已有原版吊杀层数计入全伤害倍率】
- 敌人身上已有原版吊杀层数时（队友的吊杀、获得符文前的吊杀、其他模组施加），升级吊杀的全伤害倍率此前只算自己的层数：吊杀牌吃「原版×升级」，其他伤害只吃「升级」。
- 现非吊杀来源的伤害也会乘上已有原版吊杀层数；吊杀牌本身仍由原版乘区结算，不重复乘。
- 不改动、不移除原版吊杀层数；未持有升级吊杀的吊杀与队友的原版吊杀保持原版逻辑。
- 复核：多次打出动画被取消导致重放静默中断的问题，本体 0.11.0 已包含安全补丁（ui.safety.multi-card-play-anim），本包不重复补。

【敌方海克斯按当前阶段/幕取强度档位】
- 敌方海克斯强度此前只读当前幕索引（CurrentActIndex），而启用/选择按阶段索引（含额外阶段/地图扩展临时阶段）；在集成战略终局等额外阶段地图或阶段与幕不同步时，会自动防御等仍按第一幕数值。
- 现按当前幕索引、当前幕模型索引、当前阶段索引与额外阶段标记的最大值取 1/2/3 档，保留本体已有的强度下限。
- 普通三幕与「整合运动」（ArknightsActs，标准 0/1/2 幕）行为不变；额外阶段取应有档位。
- 本包自算档位的敌方海克斯（安东尼的怨恨、偏差认知、超前消费、金币灿灿、稀世珍宝）同步使用同一口径。

【注意】
联机请所有玩家使用相同版本。

## 0.1.31

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【敌方「自动防御」数值：5/10/15 → 4/8/12】
- 敌方海克斯「自动防御」：敌人回合结束时，没有格挡的敌人获得 4/8/12 点格挡（原 5/10/15）；多人按玩家数放大不变。
- 玩家「自动防御」（141，无格挡时 10 点格挡）不变。
- 11 语描述同步。

【「冠军腰带」「斋戒」描述对齐《杀戮尖塔》一代原文】
- 冠军腰带：简中改为「每当你给予易伤时，同时给予1层虚弱。」（原「还会给予」）。
- 斋戒卡：简中改为「获得3点力量。获得3敏捷。每回合开始时少获得1点能量。」（按一代原文；能力提示同步，英文同步一代英文）。
- 效果与数值不变。

【注意】
联机请所有玩家使用相同版本。

## 0.1.30

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【修复：跨角色拿到的「升级：XX形态」符文，战斗开始不自动打出形态牌】
- 原因：本体形态符文（升级：恶魔形态/回响形态/神话形态/死神形态/群蛇形态/虚空形态）的开局自动打出用 IsAvailableForCharacter(Owner) 当闸门；跨角色（棱光残块等）拿到后角色不符就直接返回。
- 修：玩家已持有该符文且有跨角色解锁来源（棱镜碎片/棱光残块/多彩结晶/创造与匕首/弑神者）时放行；候选池筛选不受影响。
- 复查同类：其它角色专属海克斯的角色守卫已被跨角色补丁覆盖，这是唯一漏掉的可用性闸门。

【注意】
联机请所有玩家使用相同版本。

## 0.1.29

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【玩家蛇吞象：数值 10% → 8%】
- 玩家「蛇吞象」：给予其当前生命值 10% → 8% 的中毒。
- 敌方「蛇吞象」不变：4% 最大生命值。
- 11 语描述同步。

【注意】
联机请所有玩家使用相同版本。

## 0.1.28

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【敌方蛇吞象：数值 5% → 4%】
- 敌方「蛇吞象」：给予玩家其最大生命值 5% → 4% 的中毒。
- 玩家「蛇吞象」不变：10% 当前生命值。
- 11 语描述同步。

【注意】
联机请所有玩家使用相同版本。

## 0.1.27

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【敌方蛇吞象：按最新要求改回 生命上限 5%】
- 敌方「蛇吞象」：中毒 10% 当前生命值 → 5% 最大生命值（生命上限）。
- 玩家「蛇吞象」不变：10% 当前生命值。
- 11 语描述同步。

【注意】
联机请所有玩家使用相同版本。

## 0.1.26

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【蛇吞象（敌我）：数值与文本调整】
- 玩家「蛇吞象」：中毒 5% → 10% 当前生命值。
- 敌方「蛇吞象」：中毒 5% → 10%，并改为按「当前生命值」计算（原来按最大生命值）；与玩家版同一公式（向下取整，不足 1 层不施加）。
- 11 语描述同步。

【注意】
联机请所有玩家使用相同版本。

## 0.1.25

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【修复：同生共死 × 仆从大师（幻像）复活冲突】
- 两种复活同时挂在同一个敌人身上时，会互相覆盖招式状态机的复活状态，另一套的「复活中」标记永远清不掉 → 敌人永久无法被击中，战斗卡死。
- 现在有别的复活机制（仆从大师的幻像、千足虫的接续、TestSubject 的适应、WaterfallGiant 的蒸汽喷发等）时，同生共死不再插手它的死亡，交给那套机制（幻像复活优先）。致命判定（弑神者/狂宴等）也跟随那套机制。

【同生共死 × 炸弹人：与仆从大师 + 炸弹人同款逻辑】
- 被生命链接留场等复活的气态炸弹，其它敌人失血时不再白等；改为给死亡中的气态炸弹加一只气态炸弹的生命上限（和仆从大师+炸弹人一样）。

【修复：弑神者 × 灾厄处决 × 同生共死 的致命判定时机】
- 「灾厄处决」的致命判定从处决前挪到处决完成后（与原版 AfterDiedToDoom 的致命口径一致）：同一批被灾厄处决的链接敌人 / 千足虫接续敌人，会被正确算作致命击杀。

【注意】
联机请所有玩家使用相同版本。

## 0.1.24

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【亡者行军：卡牌名改回「幽灵铠甲」】
- 海克斯名仍为「亡者行军」；被变化的卡牌名叫「幽灵铠甲」（不再叫亡者行军）。
- 11 语海克斯描述改为「…变化为幽灵铠甲」。

【离子聚变：改为本场战斗的能量上限】
- 每当你激发一个等离子充能球，将你的本场战斗能量上限提升 1 点（原来写/做的都是「永久提升」）。
- 战斗开始 / 结束清零；计数只在本场战斗显示。

【注意】
联机请所有玩家使用相同版本。

## 0.1.23

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【修复：敌方「诅咒项链」的敌方文本数值没改】
- 主描述已改成 3/2/1，但敌方海克斯显示用的 enemyDescription 11 语还是旧的 5/4/3。
- 11 语 enemyDescription 已同步为 3/2/1，与主描述一致。

【注意】
联机请所有玩家使用相同版本。

## 0.1.22

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【修复：登神长阶的负费会导致联机数据不同步】
- 读档 / 联机同步用 SerializableCard 重新构造卡牌时，逐级重放升级发生在「还没绑定玩家」的阶段：那时查不到「登神长阶」，负费被原版夹回 0 → 同一张牌一端 -N、另一端 0，校验对不上。
- 现在读档重放（以及失去登神长阶后的降级重放）也能把负费逐级升回来：读档、联机中途同步都不再丢负费。
- 读档后负费牌的回能与负费说明/绿色费用显示也随之恢复。

【注意】
联机请所有玩家使用相同版本。

## 0.1.21

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【升级类海克斯：改成原版海克斯显示格式】
- 9 个「升级：XX」海克斯改用 HextechRunes 原版 CardUpgradeRuneBase 基类：升级：欺凌、升级：新生之喜、升级：启动流程、升级：刀刃陷阱、升级：彼岸咆哮、升级：轰击、升级：完美打击、鞭尸（升级：肉盾）、升级：幽魂形态。
- 之前选择界面里「获得时，将1张X加入你的牌组。」这条底部小字不显示；现在和原版升级海克斯（如「升级：子程序」）一样显示。
- 主描述里删掉「拾起时，获得1张X。」那一句（11 语），只留效果描述；获得哪张牌由底部小字显示。

【归类修正】
- 升级：彼岸咆哮 → 铁甲战士；升级：轰击 → 储君。

【注意】
联机请所有玩家使用相同版本。

## 0.1.20

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【修复：瓦库的契约 会在非一层出现】
- 描述写着「通用(限一层)」，但 IsSelectable 只检查了「尚未持有」→ 第二/三幕也会作为候选出现。
- 现在 IsSelectable 增加 CurrentActIndex == 0 → 只在第一幕出现（与 032/049 等「限一层」海克斯同口径）。

【注意】
联机请所有玩家使用相同版本。

## 0.1.19

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【图像损坏：马赛克铺满卡面画框】
- 之前马赛克固定为正方形（96×96 / 128×128），卡面画框约 4:3 → 只占中间，四周（左右/下方）留白。
- 现在按原卡图区域的宽高比生成马赛克（96×72 / 128×96，仍是 16 列方块打乱），刚好铺满画框，不留空白。
- 其余表现不变。

【注意】
联机请所有玩家使用相同版本。

## 0.1.18

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【魔方：同步 E 列新文本】
- 描述改为：你的能量上限增加 1 点；拾起时，将 3 张不同稀有度的随机牌加入牌组并使其获得永恒；每场战斗结束后这些牌会变化为同稀有度的随机牌。
- 旧文本误写「在每回合开始时，额外获得 1 点能量」，已按 E 改回「能量上限增加 1 点」。

【魔方：修复敲过的牌战斗结束后不再变化】
- 牌被升级后，存档里的旧哈希（含升级等级）与当前牌对不上 → 找不出要变的牌 → 不变化。
- 现在匹配时忽略升级等级（逐级试算 ID + 加入楼层），升级过的魔方牌也会照常变化。

【注意】
联机请所有玩家使用相同版本。

## 0.1.17

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【改名：璠祭 → 燔祭】
- 卡牌与海克斯的简中名「璠祭」改为「燔祭」（Immolate 的官方中文）。描述 / 拾起时文本同步；其余语种仍为 Immolate。

【注意】
联机请所有玩家使用相同版本。

## 0.1.16

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【改名：幽灵铠甲 → 亡者行军】
- 海克斯与卡牌改名「亡者行军」（英文 March of the Dead），11 语 title / description 同步。
- 新风味文本：甲中早已无人，行军的脚步声却一夜未停。

【选择条件：缺少对应牌时不出现】
- 亡者行军（156）：牌组里没有可变的「防御」时，不再作为候选出现。
- 机械动力（049）：另外要求牌组里有可变的「打击」或「防御」。
- 同口径补齐：奇巧？（013）无打击不出现、紧急降落（016）无打击不出现、淬白（032）无基础打击/防御不出现。

【注意】
联机请所有玩家使用相同版本。

## 0.1.15

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【幻影杀手：改成塔一 Phantasmal Killer 原版效果】
- 旧实现是「这个回合，你的攻击伤害翻倍」；塔一原版是「下个回合，你的攻击伤害翻倍」。
- 现在：打出后挂「幻影」（可叠层）→ 下个自己回合开始时转为等量层数的「双倍伤害」，并移除自己；双倍伤害在该回合结束时递减。
- 幻影 buff 图标换成塔一「Icon Phantasmal」图标。

【搜寻：改成塔一 Seek 原版数值】
- 费用 1 → 0（升级改为：拿的牌数 1 → 2，不再减费）。
- 未升级只拿 1 张（原来错用了升级后的 2 张）；升级后 2 张。描述与选择提示都改用动态数值。

【注意】
联机请所有玩家使用相同版本。

## 0.1.14

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【递归：改为塔一 Recursion 原版效果】
- 1 费技能（升级后 0 费）：激发你的下一个充能球，并重新生成刚刚被激发的充能球。
- 生成的是激发前的那颗球（浅拷贝）：暗球的累计伤害、玻璃球的层数等激发前的数值都会保留。
- 去掉旧的自创效果（获得 1 点集中 / 抽 1 张牌 / 消耗）和 Exhaust 关键词；「递归」海克斯（180）给的「递归+」另行加上「消耗」。

【点穴：改为塔一 Pressure Points 数值与机制】
- 1 费技能：给予 1 名敌人 8 层「印记」（升级后 11 层）。随后所有带有「印记」的敌人失去等同于其印记层数的生命（无视格挡）。
- 新增「印记」debuff，并使用塔一「印记」图标。

【注意】
联机请所有玩家使用相同版本。

## 0.1.13

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【修复：卡牌关键词重复（消耗 / 虚无 出现两次）】
- 裂变、递归、搜寻：描述末尾另写了「[gold]消耗[/gold]。」，同时牌的 CanonicalKeywords 已有 Exhaust → 卡面出现两个「消耗」词条。删掉描述里的重复关键词句（11 语）。
- 幽灵铠甲：同样问题（描述「[gold]虚无[/gold]。」 + Ethereal）→ 一并删。
- 全卡扫描：其余卡牌的描述与 CanonicalKeywords 没有同类重复。

【注意】
联机请所有玩家使用相同版本。

## 0.1.12

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【新 39 海克斯的新卡卡图】
- 8 张新卡换成对应的《杀戮尖塔》卡图：点穴→Pressure Points、幽灵铠甲→Ghostly Armor、递归→Recursion、裂变→Fission、燔祭→Immolate、幻影杀手→Phantasmal Killer、搜寻→Seek、洞察→Insight。
-  幻影杀手的 buff 图标同步换成新卡图。

【悬停卡图预览】
- 盲人按摩（点穴）、幽灵铠甲、递归 三个海克斯补上悬停卡牌预览（之前缺，光标查看时看不到卡图）。
- 修复「图像损坏」166 的 IsActive 在规范模型上读 Owner 抛 CanonicalModelException（会让地图节点历史的悬浮提示整个不显示）。

【注意】
联机请所有玩家使用相同版本。

## 0.1.11

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【同生共死：改为 50% 生命复活】
- 敌方「同生共死」：复活由 25 点生命 → 生命上限 50%（向上取整、至少 1）；「生命链接」buff 说明 11 语同步。
- 我方「同生共死」：复活由 25% → 生命上限 50%；11 语描述 + 表内 H/E 同步。

【修复：同生共死复活后临时 buff 结算出负数】
- 例：蟾蜍蝌蚪 SPIKEN 给自身 +2 荆棘 → 死亡时荆棘随死亡清理移除 → 复活后它仍会做 SPIKE_SPIT（结算：荆棘 −2）→ 原版 PowerCmd.Apply 对「没有同类实例 + 负数」直接新建负层数能力 → 出现 −2 荆棘。
- 新增补丁 enemy-hex.rzdiy-186.negative-settlement-clamp：PowerCmd.Apply 前缀 —— 不允许负数（AllowNegative=false）且目标没有同类实例的负数应用，视为结算到 0：跳过（记日志）。
- AllowNegative 的能力（力量/敏捷/集中/缩小等）不受影响；已有实例走 ModifyAmount 时原版仍会按规则移除。
- 复活后兜底：清掉 Owner 身上非法（AllowNegative=false 且 <0）的负层数能力并记日志。

【注意】
联机请所有玩家使用相同版本。

## 0.1.10

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【我方同生共死】
- 效果：在你的回合开始时，若仍有玩家存活，将所有死亡的玩家以生命上限 25% 的生命复活（原为 1 点生命）。
- 两处复活（回合开始触发 / 持有者已死亡时由全局补丁触发）同步改为 25% 生命上限（向上取整，至少 1）。
- 11 语描述同步：以生命上限[blue]25%[/blue]的生命复活。

【敌方诅咒项链】
- 数值：前方 3/2/1 层以外（原 5/4/3）的房间类型不可见。登记 3,2,1 + 隐藏上限 switch 同步 + 11 语描述同步。

【新增 39 个海克斯的表格样式】
- 「新增海克斯」表的 39 行样式对齐老行：字体、细边框、对齐、偶数行斑马底 F4F2FA、行高 97.95。
- 「图标与描述」表的 39 个区块补齐老块样式 + B:J 合并 + K 稀有度填色 + 行高 109.95。

【注意】
联机请所有玩家使用相同版本。

## 0.1.9

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【敌方同生共死：buff 文本 / 图标改回「生命链接」】
- 文本：11 语 buff 名称改为「生命链接 / Life Link / …」，说明仍为 2 回合后以 25 点生命复活（按同生共死改写的版本）；敌方海克斯描述关键词 接续 → 生命链接。
- 图标：改用《杀戮尖塔》一代小黑（Darkling）的「生命链接」图标（slaythespire.wiki.gg File:Icon LifeLink.png，128×128）。
- 效果不变：2 回合后以 25 点生命复活，HealIntent、复活后待机动画、全灭正常结算等沿用上一版。

【注意】
联机请所有玩家使用相同版本。

## 0.1.8

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【敌方同生共死（接续）】
- 对齐千足虫：不再覆盖 ShouldStopCombatFromEnding —— 所有敌人死光后战斗正常结算，不会因为还有敌人「等复活」而无法结算。
- 复活意图对齐千足虫：等待回合（≈DEAD_MOVE）不再显示 HealIntent，只在复活回合显示 HealIntent（≈REATTACH_MOVE）。
- 复活后动画仍停在死亡：普通怪物没有原版 Revive 触发，临时给它的 CreatureAnimator 挂上 Revive→idle_loop，走原版 StartReviveAnim 恢复待机动画。
- 复活回血 25 点：上一版只改了兜底路径，主路径仍按 50% 最大生命 → 现在两处都是 25。
- 复活后把 Amount 规范化回 1（Single 的规范值）；出现异常值时记日志。

【图像损坏】
- 马赛克 6×6 → 16×16 块，打乱更细、更难辨认。

【注意】
联机请所有玩家使用相同版本。

## 0.1.7

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【敌方同生共死：改用千足虫的「接续」buff】
- 敌方「同生共死」的 buff 换成千足虫同款「接续」（Reattach）图标/名称，文本按同生共死专门调整：若还有其他敌人存活，则在[blue]2[/blue]回合后以[blue]25[/blue]点生命复活。
- 复活生命改为千足虫的 25 点（原 50% 最大生命）。
- 敌方海克斯描述里的关键词同步：所有敌人获得[gold]接续[/gold]。

【注意】
联机请所有玩家使用相同版本。

## 0.1.6

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【修复】
- 敌方「次品淘汰」：打出未升级的牌被消耗时，卡牌会卡在半空中。
  - 原因：旧实现在 `AfterCardPlayed` 里 `CardCmd.Exhaust(..., skipVisuals: true)`——此时牌还在 Play 堆，原版随后的送牌流程因牌已不在 Play 堆而跳过，没人把卡牌节点送走。
  - 修：改用原版 `ModifyCardPlayResultLocation` Hook，把「打出后的结果堆」设为 Exhaust，走原版正常的消耗动画。

【注意】
联机请所有玩家使用相同版本。

## 0.1.5

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【图像损坏】
- 修复普通卡面显示成黑块：卡图图集是压缩纹理，`GetPixel` 报错后回了兜底噪声；现在先 `Decompress` 再取样，手牌/牌堆/选卡界面的卡面也显示打乱马赛克。
- 166 生效时把「可打出」的青色高光调暗（Modulate alpha ×0.3），不再刺眼。

【同生共死（敌方）】
- 修复「敌人都死完后卡着不动」：复活时先清 IsReviving 会让 `IsEnding` 变 true，`CreatureCmd.Heal` 开头的 IsEnding 守卫直接 return → 复活失败并卡死回合流。改为复活期间保持 IsReviving、Heal 完再清。
- 等待与复活回合显示 HealIntent 复活意图；「生命链接」成为可见 BUFF（图标/名称/11 语说明）。

【同生共死（我方）】
- 复活后按原版方式把牌组重新克隆进抽牌堆（原版死亡会移除其战斗牌，1 血复活后原本无牌可打）。
- 持有者自己死亡（遗物被停用）时，仍由存活玩家回合触发复活。

【注意】
联机请所有玩家使用相同版本。

## 0.1.4

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【图像损坏】
- 卡面乱码改为更友好的马赛克：把原卡图切成 6×6 块、按固定种子打乱块序并用原块颜色填充（颜色仍来自原卡，看得到「是哪张牌的氛围」，但画面已被打乱）；读不到原图时回退为低饱和度的柔和噪声。

【修复】
- 敌方「同生共死」改为按「生命链接」实现：还有别的敌人存活时，死亡的敌人会在 2 个敌方回合后以 50% 生命复活；所有敌人都死掉才结束战斗。
  - 用怪物 MoveState 状态机排「等待 1 回合 → 复活回合（50% 生命）→ 回到原招式」；复活期间保留在战斗中并禁止被选中；不触发 Fatal 类效果。

【注意】
联机请所有玩家使用相同版本。

## 0.1.3

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【文案回改】
- 敌方「图像损坏」的描述改回 E 列原文：`卡牌变得模糊不清`（E 列括号内是机制说明，按规范不显示）；`description` / `enemyDescription` 与 11 种语言同步。

【兼容性】
- 166 的生效判定：卡牌尚未有 Owner 时（选卡界面、图鉴等查看场景）回退到当前 RunState 判定，这些地方的卡牌同样变成乱码。

【注意】
联机请所有玩家使用相同版本。

## 0.1.2

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【图像损坏】
- 卡牌效果描述文本与卡牌名称改为「完全乱码」（由随机字符重新生成，不再只是把原文打乱）。
- 卡面（Portrait / BigPortrait）改为程序化随机噪声图，完全不可识别。
- 升级预览描述同样变成乱码。

【修复】
- 修复悬浮敌方海克斯效果时说明不显示的问题：原版 GetEnemyHexHoverTips 会先把该海克斯的能力也做成 HoverTip（FromPower → GetDumbHoverTip）；本包的 EnemyHexPower 只是效果载体、powers 表没有它的 title/description，抛出的 LocException 发生在原先的后缀裁剪之前，整个悬浮提示直接失败。改为前缀直接拼出主描述（标题 + enemyDescription + 图标），不再构建能力提示；本体海克斯仍走原版。
- 同时消除为本包不存在的 res://HextechRunesrzdiy220/images/relics/rzdiyHexNNNEnemyRune.png 打 Texture load miss 告警的路径（直接用展示遗物自身的图标）。

【注意】
联机请所有玩家使用相同版本。

## 0.1.1

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【兼容性】
- 敌方「安东尼的怨恨」的扣血结算从 `Hook.BeforeCardRemoved` 移到 `CardPileCmd.RemoveFromDeck` 完成之后：与「固态时间」在 `AfterCardPlayed` 中移除能力牌时，不再在移除途中提前扣血（避免扣血致死/触发别的事件打断这次移除与 096 的选牌流程）。
- 数值、频次与触发条件不变：仍为每移除牌组中 1 张牌失去 4/8/12 点生命；批量移除按张数结算；结算异常只记日志，不再回抛进移除流程。

【注意】
联机请所有玩家使用相同版本。

## 0.1.0

> 版本重置 · 模组更名 **HextechRunesrzdiy220**（原 HextechRunesrzdiy180）

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【更名 / 版本重置】
- 模组 ID、目录、命名空间、程序集与资源前缀：HextechRunesrzdiy180 → HextechRunesrzdiy220。
- 版本号从 0.11.26 重置为 0.1.0。

【新增 39 个海克斯】
- 玩家 29 个：涅奥的遗产、咬人队友、盲人按摩、屹然不动、升级：彼岸咆哮、升级：轰击、幽灵铠甲、预备毒药、不朽、高效电容、亡魂唤起、升级：完美打击、鞭尸（升级：肉盾）、同化、升级：幽魂形态、毒蛇之吻、悲伤手风琴、最佳队友、嘹亮号、同盟乐曲、瞄准——、伸展运动、递归、裂变、燔祭、幻影杀手、搜寻、同生共死（联机）、五重战神。
- 敌方 10 个：蛇吞象、图像损坏、符文圆顶、贪婪戒指、诅咒项链、小房子、次品淘汰、极速追杀、不安油灯、同生共死。
- 新增 7 张卡：点穴、幽灵铠甲、递归、裂变、燔祭、幻影杀手、搜寻；1 个能力：幻影杀手。

【0.1.0 修复轮】
- 7 张新卡补登记进 TokenCards 池（此前漏注册）。
- 新卡升级描述改用 DynamicVar 占位符（WeakPower / VulnerablePower / Cards / Block / Damage / FocusPower），修正升级预览数值；适配登神长阶（无限升级、负费）。
- 新增「残暴」「研习」两个能力与「洞察」卡（RzdiyBrutalityPower / RzdiyStudyPower / RzdiyInsightCard）并补图标与本地化；五重战神改为真效果。
- 「幻影杀手」能力补图标映射。
- 7 个敌方海克斯实装：图像损坏、符文圆顶、贪婪戒指、诅咒项链、极速追杀、不安油灯、同生共死。
- 逻辑修缮：小房子防重复、次品淘汰（敌方）触发收窄、递归回合计数、同生共死（联机）改 Heal 复活、预备毒药可空引用等。

【已知限制】
- 简中/英文为完整新文案；其余 9 语仍以英文回填，待补译。
- 「图像损坏」只打乱卡牌名称与描述文字（卡面受资源管线限制未打乱）；部分效果为简化实现（如同盟乐曲“叽”抽 1 而非三选一）。

【注意】
联机请所有玩家使用相同版本。

## 0.11.26

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【修复】
敌方「炸弹人」与「仆从大师」共存时：
- 带幻像的气态炸弹死亡后仍占位（等复活），不再重复召唤新的气态炸弹（修复多只气态炸弹并存 / 站位重叠）。
- 此时若有敌人触发炸弹人效果：改为给死亡中的幻像气态炸弹增加「一只气态炸弹的生命上限」（含多人缩放与敌方海克斯加成，取召唤时的上限快照）；只加上限，不回复当前生命、不复活，复活时按新上限回满。

【文档】
新增海克斯 183–221（序号 182–220）共 39 条：按现有格式补齐 序号/图标来源/游戏内描述/风味文本/备注 及「图标与描述」区块、历史图标库占用。仅文档补齐，未写入代码与模组（未实现）。

【注意】
联机请所有玩家使用相同版本。

## 0.11.25

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【修复】
修复「弑神者」击杀后延迟发奖时，若随机到“升级：瓦皮”，在战斗已结束（AfterCombatVictory）状态召唤瓦皮宠物抛「Attempted to add a creature outside of combat」导致战斗结算卡死的问题：
“升级：瓦皮”：Wuppy.AfterObtained 在非战斗（CombatManager.IsInProgress=false，如刚打赢时房间仍是 CombatRoom）时不再召唤宠物，只完成数值初始化；下一次战斗开始再正常召唤（与其它宠物遗物一致）。
“弑神者”：延迟发奖整体加异常兜底与错误日志，单个奖励异常不再打断战斗胜利流程。

【调整】
“蛇吞象”：改为每回合第一次对敌人造成伤害时（含被格挡的伤害）给予 5% 当前生命值的中毒（原只算未被格挡的伤害）。

【注意】
联机请所有玩家使用相同版本。

## 0.11.24

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【调整】
“升级：启动流程”：打出启动流程的额外效果改为——回复 5 点生命（原 2）、抽 4 张牌、获得 3 点能量、获得 2 个充能球位（新增）、获得 1 点集中。
“升级：钢笔尖”：触发频率从每 2 次攻击改为每一次攻击后，下一次攻击伤害翻倍。

【注意】
联机请所有玩家使用相同版本。

## 0.11.23

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【修复】
“淬白”：效果改为只移除升级后的基础打击 / 基础防御（CardModel.IsBasicStrikeOrDefend：稀有度 Basic 且带 Strike/Defend 标签，与原版潘多拉魔盒同判据），不再误删“适应打击”“完美打击”等非基础的 Strike/Defend 标签牌。文本未改。

【注意】
联机请所有玩家使用相同版本。

## 0.11.22

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【调整】
“淬白”：文本按「效果（原始需求）」E64 原话重写——「你的[gold]打击[/gold]和[gold]防御[/gold]升级后，会从[gold]牌组[/gold]中移除。」（效果与之前一致：升级打击/防御牌后将其从牌组移除）。

【注意】
联机请所有玩家使用相同版本。

## 0.11.21

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【调整】
“极速追杀”：进入精英战斗时回复最大生命的 30%（原 25%）。
“宝藏发掘”：文本按新增海克斯新措辞同步——「你现在挖掘时能挖掘出所有遗物。本层额外增加 1 层全是篝火的节点。」（效果不变：全稀有度遗物挖掘、本层 1 层全休息处）。

【注意】
联机请所有玩家使用相同版本。

## 0.11.20

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【修复】
“发掘”：改用战斗牌堆选牌（FromCombatPile + filter）——
- 消耗牌堆超过 3 张时，不再因为 FromChooseACardScreen 的 3 张上限抛 ArgumentException 而失效（网格选牌，任意张数都行）。
- 联机按卡牌本身同步选择（不再按列表下标），牌序不同也不会选错；本地/远程选择器走同一条路径。
- 死亡/战斗结束/无合法目标（消耗堆里只剩「发掘」）时提前返回，不弹空选牌界面；选完确认牌仍在消耗牌堆。
- 新增 11 语选牌提示。

【注意】
联机请所有玩家使用相同版本。

## 0.11.19

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【调整】
敌方「偏差认知」：队伍里有故障机器人时不再出现（此前是全员都是故障机器人才不出现）；仍第一幕不出现。
“次品淘汰”：随机移除 8 张未升级的牌（原 10）。
“裂变”：描述补上「（基础牌只会变化为基础牌！）」（此括号内容显示给玩家）。
“古怪的旧机箱”：归类改为「通用（第一幕不出现，括号内容不显示）」，第一幕不会出现在候选池。

【修复】
敌方「黑蜡烛」「痛苦永存」：诅咒牌“永恒”改为按共享状态实时推导，不再用本地 AddKeyword 改关键词，修复联机不同步，并兼容卡牌重建/存档/其它模组读取关键词。

【注意】
联机请所有玩家使用相同版本。

## 0.11.18

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【调整】
“剐鳞”：文本按新增海克斯 E 恢复为「每当你打出一张[gold]小刀[/gold]，获得[blue]1[/blue]点[gold]精准[/gold]。」（此前被改成“时…1层”）。
“炸弹人”：回合开始时获得 1 层炸弹，并将 1 张带虚无的「炸弹」牌加入手牌（原为回合结束只获得 1 层炸弹）。
“你强化不过我”（联机专属）：稀有度 银 → 金，换回金色图标；与单人白银版是两个独立海克斯，可在配置界面分别禁用。

【注意】
联机请所有玩家使用相同版本。

## 0.11.17

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【调整】
“当头棒喝”：战斗开始时所有敌人失去 30 点生命（原 20）。
敌方“炸弹人”：移除“每场战斗一次”限制——场上同时最多 1 个气态炸弹，炸弹消失后再次失血可再召唤；文本同步去掉该句。

【复核】
气态炸弹死亡后敌方整排右移补偿（RestoreAfterDeath）仍生效。

【注意】
联机请所有玩家使用相同版本。

## 0.11.16

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【修复】
「登神长阶」：所有无限升级与负费逻辑加严——只有在玩家已选择并确认拥有该海克斯时，才只对该玩家自己的牌生效。
牌名 .MAX 后缀、负费描述、负费 UI、负费升级与随机升级都要求牌主已持有「登神长阶」（未持有者不再出现这些现象）。
读档恢复的上限只放宽到“当前等级 + 1”，不再给所有正在读取的牌无限升级上限。

【注意】
联机请所有玩家使用相同版本。

## 0.11.15

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【调整】
敌方「稀世珍宝」：每幕前 2/3/3 个宝箱是空的（原 1/2/2）。
“恶魔之力！”：稀有度 银 → 金，换金色图标「魔鬼之舞」。
「巨型产业」：先古遗物价格 500～888（原 500～999）。

【修复】
「登神长阶」：诅咒牌与状态牌彻底修复——不可升级、不进随机升级池、永不显示负费、不追加负费说明、打出不回能；旧存档里多出来的等级与负费在读档时清除。
「原初回归」：单个角色只显示自己对应的先古卡牌图标（图鉴仍显示三张）。

【注意】
联机请所有玩家使用相同版本。

## 0.11.14

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【调整】
“实验体”：每经过 4 个房间获得 1 个蜥蜴尾巴（原 5 个房间）。
“炸弹人”：文本同步为“获得 1 层炸弹…”（原“获得一个炸弹”）。

【注意】
联机请所有玩家使用相同版本。

## 0.11.13

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【修复】
“登神长阶”：诅咒牌和状态牌一律不可升级（即使其他来源把升级上限设成默认 1，也压回现有等级），也不会被随机升级选中。
“登神长阶”：诅咒牌和状态牌不再被当作负费牌（负费 UI、负费说明、打出回能、负费升级 4 条路径都按卡牌类型排除）。

【注意】
联机请所有玩家使用相同版本。

## 0.11.12

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【调整】
“备用药剂”：每场战斗开始时触发的药水 50% 效果，数值由向下取整改为向上取整（如 3 点 → 2 点、1 点 → 1 点）。

【注意】
联机请所有玩家使用相同版本。

## 0.11.11

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【调整】
“西西弗斯”稀有度由 银 改为 彩；图标换成彩色图标「轮转不息（EndlessRotationRune）」。效果与文本不变。

【注意】
联机请所有玩家使用相同版本。

## 0.11.10

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【复核】
逐条复核全部 16 个敌方海克斯的目标与玩家可见文本：除 0.11.9 已修的敌方「自动防御」外，未发现其它同类问题（没有其它敌方海克斯误给玩家收益，也没有残留的多人数值说明）。
新增内容校验：敌方海克斯描述不得出现“多人/玩家数翻倍”类说明，防止再次写进玩家可见文本。

【注意】
联机请所有玩家使用相同版本。

## 0.11.9

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【修复】
敌方「自动防御」：修正目标——敌人回合结束时，没有[gold]格挡[/gold]的敌人才获得 5/10/15 点格挡（此前误给玩家）；11 语敌方描述同步。
移除玩家可见文本中的“每多一名玩家，该数值翻倍”一句（敌方孤注一掷 / 自动防御 / 强力护盾的 11 语敌方描述与工作簿 H 列），文本按新增海克斯 E 列对齐。多人数值翻倍效果保留，仅不写在给玩家看的描述里。

【注意】
联机请所有玩家使用相同版本。

## 0.11.8

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【调整】
“同协共振”：改为只在你获得非诅咒牌时分享（诅咒牌不再复制给队友）；11 语描述同步。
“金币灿灿”：你获得金币时，你额外获得等量金币，其他玩家获得一半（向下取整，为 0 不发放）；11 语描述同步。
“瓦库的契约”：文案同步为“每层先古之民后额外增加一个瓦库，选择瓦库选项时获得全部选项的奖励”；11 语描述同步。

【修复】
“登神长阶”：不能打出的牌（如进阶之灾等诅咒，以 -1 耗能占位）不再被显示/当作负费（负费 UI、负费提示、负费升级、打出回能量 4 处均排除）。
“同协共振”“金币灿灿”：逐目标异常隔离与日志，单个队友失败不中断其余；多份同协共振 / 金币灿灿在不同队友身上时不会递归。

【注意】
联机请所有玩家使用相同版本。

## 0.11.7

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【调整】
敌方「孤注一掷」「自动防御」「强力护盾」在多人游戏中按玩家人数放大：2 人 2 倍、3 人 3 倍（每多一名玩家加一倍）；11 语敌方描述已补充说明。
敌方「孤注一掷」改为默认禁用：新配置默认不启用；已有配置一次性迁移为禁用（之后仍可在配置菜单手动开启）。

【修复】
「永恒回响」分享遗物 / 「瓦库的契约」全选项发放补上异常隔离与空值保护：单件遗物发放失败只记日志、不再中断奖励或事件流程（避免黑屏/软锁）；补丁自身异常也不再影响原版获得遗物的返回任务。

【注意】
联机请所有玩家使用相同版本。

## 0.11.6

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【调整】
每幕我方/敌方海克斯数量上限 36 改为由拓展包自身实现，不再修改 HextechRunes 本体：装拓展包 + 官方本体即可把设置上限调到 36。
设置说明里的“0～6”运行期显示为“0～36”（11 语）；敌方海克斯超过 10 个时自动改用折叠视图，折叠面板按 10 列折行。

【注意】
联机请所有玩家使用相同版本。

## 0.11.5

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【调整】
“神圣共鸣”：不再分享等量数值——每名队友改为获得你回复生命或提升最大生命值的一半（向下取整，不足 1 点不分享）；11 语描述同步。

【修复】
“永恒回响”：恢复逐队友 try/catch 异常隔离与空安全：单个队友发放失败不再中断其余队友，也不会只在一端抛错造成命令流分叉；补回发放日志。
“瓦库的契约”：全选项发放时检查遗物是否允许出现在本局——单人局的「巨大卷轴」（多人专属）不再被发放；多人局的「羽翼之靴」改为按「飞翔之火」的多人规则生效：仅本机持有者、且当前位于休息处时可无视路线。

【注意】
联机请所有玩家使用相同版本。

## 0.11.4

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【调整】
“登神长阶”：武装、升级后只增加“保留”或“固有”的牌也归入一次性 MAX 升级（升级后牌名显示为“.MAX”）；此前这些牌会被无限升级白吃次数。
“登神长阶”：扩展包卡牌和衍生卡（小刀、仆从打击等）同样受无限升级效果影响。
每幕我方与敌方海克斯数量上限由 6 提升到 36；敌方海克斯较多时会自动使用折叠视图并折行显示。
“你强化不过我”两个版本：覆盖所有玩家的版本仍只在联机出现，单人使用仅强化自己的版本。

【修复】
跨角色获得本体专属海克斯：把逐条手写的角色守卫放行名单改为动态扫描（覆盖 65 个效果方法，含锻造器、缺陷/储君归属 getter 等 19 个此前漏掉的方法），并在补丁后逐个回读确认替换生效。
“魔方”：存档里的转动牌哈希数组改为规范排序，避免顺序差异影响联机校验和；“符文圆顶”：隐藏意图的状态不再残留（失去海克斯或换局后恢复显示）。

【注意】
联机请所有玩家使用相同版本。

## 0.11.3

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【调整】
“登神长阶”：升级后减费的牌在耗能降到 0 后继续升级会降到负数；打出负费牌后获得等同于负耗能绝对值的能量。负费会显示在卡牌耗能位置并带能量图标，升级预览和卡牌描述同步显示该效果。
“登神长阶”：升级只移除“消耗”或“虚无”的牌只能升级一次，升级后牌名显示为“.MAX”，且不会再进入无限升级池。

【注意】
联机请所有玩家使用相同版本。

## 0.11.2

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【调整】
“清仓大甩卖”：普通稀有度商品价格仍降低 80%；购买任意商品后都会立即补货，与“送货员”相同（此前仅购买普通稀有度商品后才补货）。
新增单人专属白银版“你强化不过我”：回合开始时你获得 2 点敏捷，所有敌人获得 1 点力量。此版本只会在单人游戏出现（联机版仍是所有玩家 +2 敏捷）。

【修复】
修复持有“瓦库的收藏”时进入地图保存触发的 DuplicateModelException 黑屏问题：SaveIfNotPropertyDefault 取属性默认值时会实例化遗物并触发 ModelDb 同 ID 重复注册，改为 AlwaysSave。
同类的“稀世珍宝”“悬赏令”“会员卡”共 6 个 SavedProperty 字段一并改为 AlwaysSave；第一幕的 0 值、旧存档的 -1 均保留。

【注意】
本版本修改了联机存档字段的保存条件，不能与 0.11.1 及更早版本联机，所有玩家需要更新。

## 0.11.1

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【调整】
“你强化不过我”的稀有度由黄金改为白银，图标同步更换；

【优化】
重写全部海克斯、卡牌与能力的简体中文描述，写明触发条件、次数与数值，术语和句式与官方一致；
补全英语、日语、韩语、法语、西班牙语（两种）、葡萄牙语、俄语、泰语和阿拉伯语的翻译，此前大部分文本显示为中文；

【修复】
修复敌方“超前消费”在读档后重新计算翻倍次数的问题；
修复敌方“偏差认知”和“安东尼的怨恨”在联机中可能导致不同步的问题；
修复敌方“谁选的硫磺！”“自动防御”和“强力护盾”在额外回合中误触发的问题；
修复敌方“祸不单行”在多名玩家同时抽到状态牌时可能漏触发的问题；
修复“神圣树皮”由两名玩家同时持有时格挡变为四倍的问题；
修复“神圣树皮”使提升最大生命值的药水额外回复生命、使肌肉药水和速度药水留下永久属性的问题；
修复“神圣树皮”在玩家等待选牌期间使队友的格挡和治疗翻倍的问题；
修复“神圣树皮”持有者在药水生效途中死亡后，翻倍效果持续到战斗结束的问题；
修复“神圣树皮”持有者对队友使用药水时，能量和部分能力没有翻倍的问题；
修复“淬白”在牌没有真正升级时也将其移除的问题；
修复“飞镖型护盾”在结算中途打出其他技能牌时丢失格挡的问题；
修复“瓦库的收藏”抽到无法使用的先古遗物时奖励界面卡住的问题；
修复“瓦库的契约”可能丢失额外的瓦库事件的问题；
修复“弑神者”由多名玩家持有时，灾厄击杀只奖励其中一人的问题；
修复“孤注一掷”的减益可能被人工制品抵消的问题；
修复持有“空无之魂”时，战斗中同步卡牌状态会报错的问题；
修复“安东尼的怨恨”在一次移除多张牌时，选中其中尚未移除的牌会报错的问题；
修复“分裂金币”在事件中的战斗结束后额外给予一次金币的问题；
修复“联谊之火”与“回溯之火”一起使用时，地图历史记录错位的问题；
修复“生不如死”和“死期将至”由多名玩家同时持有时，转换的层数和目标可能错乱的问题；
修复“会员卡”在第一阶段获得后，读档时特殊商店的位置丢失的问题；
修复选到改变地图的海克斯后，当前地图不立即刷新的问题；
修复队友离开神格时，你的神格音效和特效也被中断的问题；
修复“勤学精进”在联机时给其他玩家播放升级动画的问题；
修复部分海克斯给予的遗物在联机时记入队友图鉴的问题；
修复部分临时能力没有显示图标的问题；

【注意】
这个版本不能与旧版拓展包联机，所有玩家都需要更新；
建议先完成正在进行的一局再更新；

## 0.11.0

适配游戏版本：0.115.0；需要海斗 0.11.0 或更高版本。

【调整】
“金币灿灿”改为：每当你获得金币时，包括你在内的所有玩家额外获得等量的金币；
“炸弹人”改为每回合结束时获得一个炸弹；
“有形幸运”的金币底线由300提升至400；
“分裂金币”的比例由8%提升至12%；
“清仓大甩卖”的普通货物折扣由70%提升至80%；
“你强化不过我”改为：回合开始时，所有玩家获得2点敏捷；并改为仅在联机时出现；
“最佳队友”（猎人）和“谁选的硫磺！”的效果也作用于奥斯提；

【修复】
修复失去“登神长阶”后，高等级的牌被随机降级时报错的问题；
修复“金币灿灿”在单人游戏和事件中没有效果的问题；
修复选完海克斯后地图不刷新的问题；
