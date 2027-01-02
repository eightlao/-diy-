# 非常规补丁

全部补丁的目标、种类与优先级见 [`tests/…/snapshots/patches.txt`](../tests/HextechRunesrzdiy220.Tests/snapshots/patches.txt)，由离线装载测试生成。这里只列会跳过原版、改写 IL 或照抄原版步骤的补丁，以及为什么不能换成更温和的做法。

新增这类补丁时，先确认没有等价的 Hook、后缀或不跳过的前缀，再在这里加一行。

## 跳过原版的前缀

都只在表中条件成立时跳过，优先级为 `Priority.Low`，让其他模组的前缀先执行。

| 编号 | 目标 | 何时跳过 | 为什么只能跳过 |
| --- | --- | --- | --- |
| `map.revisit` | `RunState.AddVisitedMapCoord` | 走到去过、但不是当前位置的节点 | 原版把重复到访当成无效移动，地图界面会停在移动状态 |
| `rune.rzdiy-026.discard-button` | `NPotionPopup.OnDiscardButtonPressed` | 持有「异蛇精华」，目标是异蛇之油 | 没有“能否丢弃”的 Hook，按下后栏位会先置灰 |
| `rune.rzdiy-026.discard-command` | `PotionCmd.Discard` | 同上 | 事件等入口不经过丢弃按钮 |
| `rune.rzdiy-068.card-reward-weight` | `CardFactory.CreateForReward(Player, IEnumerable<CardModel>, CardCreationOptions)` | 持有「创造与匕首」的猎人/储君，且反射绑定齐全 | 原版在私有方法内直接 `NextItem`，没有逐卡权重 Hook；需按新体系罕见/稀有牌 ×2 加权 |
| `rune.rzdiy-068.merchant-type-weight` | `CardFactory.CreateForMerchant(Player, IEnumerable<CardModel>, IEnumerable<CardModel>, CardType)` | 同上 | 商店同稀有度/类型抽选写死在方法内，没有逐卡权重 Hook |
| `rune.rzdiy-068.merchant-rarity-weight` | `CardFactory.CreateForMerchant(Player, IEnumerable<CardModel>, IEnumerable<CardModel>, CardRarity)` | 同上 | 同上 |
| `rune.rzdiy-068.potion-random-out` | `PotionFactory.CreateRandomPotionsOutOfCombat` | 持有「创造与匕首」的猎人/储君 | 同稀有度药水抽选写死在私有 `CreateRandomPotions` 内，没有权重 Hook |
| `rune.rzdiy-068.potion-random-in` | `PotionFactory.CreateRandomPotionInCombat` | 同上 | 同上 |
| `rune.rzdiy-068.dusty-tome-setup` | `DustyTome.SetupForPlayer` | 储君持有「创造与匕首」 | 不给将被移除的尘封魔典选到辉星先古牌，也避免为已排除选项消耗奖励随机数 |
| `rune.rzdiy-068.dusty-tome-obtain` | `DustyTome.AfterObtained` | 储君持有「创造与匕首」 | 最后兜底：即使外来源发放了尘封魔典，也不生成已移除的辉星先古牌 |
| `rune.rzdiy-029.ancient-generation` | `BundleOfJoy.OnPlay` | 持有「升级：新生之喜」 | 候选牌池写死在方法里 |
| `rune.rzdiy-043.purchase-limit` | `MerchantEntry.OnTryPurchaseUnsynchronized` | 持有「超前消费」且本店已买 5 个属性锻造器 | 没有“能否购买”的 Hook，改成缺货会让货位消失 |
| `rune.rzdiy-062.dig-all-relics` | `DigRestSiteOption.OnSelect` | 持有「宝藏发掘」 | 候选遗物池写死在方法里 |
| `rune.rzdiy-063.stock` | `MerchantInventory.GetDefaultRelicEntries` | **会员卡（115）特殊商店判定优先**：特殊商店内一律不接管；普通商店持有「巨型产业」且先古池有可用遗物时，三格各自独立 1/3 判定；三格全空时均匀强制 1 格保底（每店至少 1 个，可出 2～3 个） | 需保留每格独立 1/3 概率并允许 2～3 个，同时避免 0 个；用后缀替换货位会先从遗物池抽走一件再丢掉；先古池为空时退回原版普通货位 |
| `rune.rzdiy-063.restock` | `MerchantRelicEntry.RestockAfterPurchase` | **会员卡（115）特殊商店判定优先**：特殊商店内一律不接管；普通商店持有「巨型产业」、买走的是非 hextech 条目时，该格独立 1/3 判定先古；若货架其余格已无先古则强制补 1 个保底（先古池无货时退回原版） | 没有 Hook 能指定补什么；逐格 1/3 与无先古时保底都需要接管原版补货 |
| `shared.zero-max-hp.player-revive-heal` | `CreatureCmd.Heal` | 目标为已死亡且最大生命 ≤ 0 的玩家、治疗量 > 0 | 死亡玩家的 `CurrentHp` 会被 `SetCurrentHpInternal` 截到 `MaxHp=0`，必须先把最大生命恢复到 1 再走原治疗；后缀做不了。0.115.0 正常 `LoseMaxHp` 不会产生 0 上限，仅外部效果把 MaxHp 设为 0 时兜底 |
| `shared.fire-curse.legend-highlight` | `NMapScreen.HighlightPointType` | 火堆诅咒开关开启且当前有我方或敌方诅咒项链；只放行休息处与 `Unassigned` | 图例悬停直接调用该方法，没有“是否允许高亮”的 Hook |
| `shared.fire-curse.legacy-choice-guard` | `PlayerChoiceSynchronizer.OnReceivePlayerChoice` | 收到旧版（0.1.58 及以前）火堆开关独立载荷（`[标记, 版本, 幕号, 0/1]`）时 | 旧版复用幕掷骰的 `choiceId` 追加第二条选择结果；原版对同 ID 重复结果会再次 `SetResult` 抛异常并删掉先到的幕掷骰缓冲，尚未开始等待的客户端会永远等不到 ActRoll。这里只拦截带专用标记的旧载荷，其它选择照旧；新版已把开关写入幕掷骰载荷尾部，不再发第二条结果 |
| `rune.rzdiy-118.intent-hover` | `NIntent.OnHovered` | 本地玩家的「符文圆顶」正在隐藏意图 | 方法唯一的作用就是弹出说明 |
| `shared.intent-graph.runic-dome` | 外部模组 Intent Graph 的 `IntentGraphHost.Create(NCreature)`（运行时动态挂接） | 兼容开关开启、符文圆顶生效，且 Intent Graph 要求创建某个敌人的意图面板 | 意图状态机是独立模组，不能编译期引用；关闭时不跳过。打开期间直接跳过创建并移除已有面板，避免从状态机侧绕过符文圆顶 |
| `rune.rzdiy-149.arrow-supply` | `ArrowCmd.TryShootArrow` | 持有「无限」且没有可用箭矢 | 原版没有箭矢时也触发一次 `AfterArrowShot`，用后缀补箭会触发两次 |
| `ui.power-icon`、`ui.power-big-icon` | `PowerModel.Icon`、`PowerModel.BigIcon` | 本包的能力且图标已找到 | 原版按固定目录加载，找不到时每次都报错 |

「会员卡」（115）的特殊商店判定优先于「巨型产业」（063）：特殊商店内 063 的进货、补货与先古保底一律让位，由 115 只卖商店遗物并补满 3 个商店遗物货位；115 的 `MerchantEntered` 二次清理后也会再次调用 `FillRelicSlots`，避免 063 先古或随机锻造器等晚段条目被移除后只剩两格。普通商店不受此优先级影响。

「巨型产业」（063）普通商店保底：初始进货每格独立 1/3（全空时均匀强制 1 格），因此至少 1 个、可出 2～3 个（3 个概率 1/27，另有 2 个概率 6/27；每格加上保底分摊后的总概率为 35/81）；补货时该格基础 1/3，若其余格已无先古则强制补先古。

## Transpiler

| 编号 | 目标 | 为什么只能改 IL |
| --- | --- | --- |
| `shared.cross-character-guards` | 运行时扫描出的本体海克斯/锻造器角色守卫方法（当前 65 个，含 async 状态机） | 角色检查写在方法体中间，前缀和后缀都够不到。只替换被调用的检查方法，不增删指令；扫描只限 `HextechRelicBase` 派生类型且跳过 `IsAvailable*` 可用性入口，逐个方法回读确认替换数，找不到检查时计为失败 |

## 照抄了原版步骤的补丁

标有 `CopiesVanillaLogic = true`。目标方法的 IL 指纹记在 [`snapshots/vanilla_methods.txt`](../tests/HextechRunesrzdiy220.Tests/snapshots/vanilla_methods.txt)，游戏更新后指纹变化时测试会失败，需要对照新版原方法重新核对，再用 `--update` 更新。

除上表中的 `map.revisit`、`rune.rzdiy-029.ancient-generation`、`rune.rzdiy-062.dig-all-relics`、`rune.rzdiy-063.stock`、`rune.rzdiy-063.restock` 和 `rune.rzdiy-149.arrow-supply` 外，还有：

| 编号 | 目标 | 照抄的内容 |
| --- | --- | --- |
| `shared.leafy-poultice.safe-transform` | `LeafyPoultice.AfterObtained`（前缀，仅在原版会选中不可变化牌、同一张牌同时被选为打击/防御或没有目标时接管） | 原版只取第一张基础打击/防御且不检查 `IsTransformable`；营养汤等给基础打击添加 `Eternal` 后 `CardTransformation` 会抛异常，同一张双标签牌会被选两次，无目标时还会白扣 12 最大生命。安全路径只选可变化且不重复的基础打击/防御；有目标才扣血，无目标时跳过；正常情况仍走原版 |
| `rune.imbued-trio.any-card-type` | `EnchantmentModel.CanEnchant`（后缀） | 除卡牌类型以外的附魔条件 |
| `rune.rzdiy-068.card-reward-weight`、`rune.rzdiy-068.merchant-type-weight`、`rune.rzdiy-068.merchant-rarity-weight` | `CardFactory` 的奖励/商店抽选（前缀） | 复制原版卡池、黑名单、稀有度掷骰、Hook 与升级掷骰，只把 `NextItem` 换成按新体系罕见/稀有牌 ×2 的加权抽选 |
| `rune.rzdiy-068.potion-random-out`、`rune.rzdiy-068.potion-random-in` | `PotionFactory` 的战斗外/战斗内随机药水（前缀） | 复制原版 65/25/10 稀有度分布与黑名单，只把同稀有度 `NextItem` 换成新体系药水 ×2 的加权抽选 |

「尖端发明家」（`RzdiyHex094Rune.Counters.cs`）没有打补丁，但按原版各遗物数满时的效果补发，对照的遗物类同样记在指纹清单里。
