using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Saves;

namespace HextechRunes;

// ============================================================================
// 第 1 组（RzdiyHex001–023）的 1:1 补充模型。
// 新增类型清单（需要 lead 统一注册/本地化）：
//   - RzdiyConsumeCard           (001 耗尽 / STS1 Consume)
//   - RzdiyDamaruRelic           (009 手摇鼓 / STS1 Damaru，继承 HextechRelicBase；需加入 SharedRelicPool)
//   - RzdiyMantraPower           (009 真言计数；满 10 层进神格)
//   - RzdiyDivinityPower         (009 神格：本回合攻击三倍伤害)
//   - RzdiyNecronomicurseCard    (018 死灵诅咒 / STS1 Necronomicurse)
//   - RzdiyLessonLearnedCard     (023 勤学精进 / STS1 Lesson Learned)
// ============================================================================

/// <summary>
/// 001「耗尽」：STS1 故障机器人 Consume 的 1:1 移植（按本海克斯描述「耗尽能耗减一」：费用 2 → 1）。
/// 1 费技能：获得 2 点集中；失去 1 个充能球栏位（升级后获得 3 点集中）。
/// </summary>
public sealed class RzdiyConsumeCard : HextechOwnerPoolTokenCard
{
	private const string ConsumePortraitPath = "res://HextechRunesrzdiy180/images/cards/sts1_consume_art.png";

	public override string PortraitPath => ConsumePortraitPath;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new PowerVar<FocusPower>(2m),
		new DynamicVar("OrbSlots", 1m)
	];

	public RzdiyConsumeCard()
		: base(1, CardType.Skill, CardRarity.Token, TargetType.Self, shouldShowInCardLibrary: true)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
		await PowerCmd.Apply<FocusPower>(choiceContext, Owner.Creature, DynamicVars["FocusPower"].BaseValue, Owner.Creature, this);
		OrbCmd.RemoveSlots(Owner, DynamicVars["OrbSlots"].IntValue);
	}

	protected override void OnUpgrade()
	{
		DynamicVars["FocusPower"].UpgradeValueBy(1m);
	}
}

/// <summary>
/// 009「手摇鼓」：STS1 观者遗物 Damaru 的 1:1 移植。
/// 在你的回合开始时，获得 1 层真言。
/// （继承 HextechRelicBase 以被原版自然遗物池过滤排除；需 lead 把它加进 SharedRelicPool 才能让 RelicModel.Pool 可用。）
/// </summary>
public sealed class RzdiyDamaruRelic : HextechRelicBase
{
	private const string DamaruArtPath = "res://HextechRunesrzdiy180/images/relics/sts1_damaru_art.png";

	public override string PackedIconPath => DamaruArtPath;

	protected override string PackedIconOutlinePath => DamaruArtPath;

	protected override string BigIconPath => DamaruArtPath;

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner || Owner.Creature.IsDead || Owner.Creature.CombatState == null)
		{
			return;
		}

		Flash();
		await PowerCmd.Apply<RzdiyMantraPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, null);
	}
}

/// <summary>
/// 009「真言」：STS1 观者 Mantra。达到 10 层时消耗 10 层（溢出保留）并进入神格：获得 3 点能量，本回合攻击三倍伤害。
/// </summary>
public sealed class RzdiyMantraPower : PowerModel
{
	private const int DivinityThreshold = 10;
	private const int DivinityEnergy = 3;

	private bool _enteringDivinity;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
	{
		if (power != this
			|| _enteringDivinity
			|| Amount < DivinityThreshold
			|| Owner.IsDead
			|| Owner.Player == null)
		{
			return;
		}

		_enteringDivinity = true;
		try
		{
			// STS1：达到 10 层时立刻消耗恰好 10 层真言（溢出保留），获得 3 点能量并进入神格。
			await PowerCmd.ModifyAmount(this, -DivinityThreshold, Owner, null);
			await PlayerCmd.GainEnergy(DivinityEnergy, Owner.Player);
			await PowerCmd.Apply<RzdiyDivinityPower>(choiceContext, Owner, 1m, Owner, null);
			// STS1 观者 DivinityStance.onEnterStance：原版 enter/loop 音效 + BorderFlash(粉) + 20 枚放射粒子 + 眼/光晕粒子。
			RzdiyDivinityFeedback.PlayEnter(Owner.Player);
		}
		finally
		{
			_enteringDivinity = false;
		}
	}
}

/// <summary>
/// 009「神格」：STS1 观者 Divinity。持有时你的攻击造成三倍伤害，在你（参与）的回合结束时移除。
/// </summary>
public sealed class RzdiyDivinityPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
	{
		if (dealer != Owner && !Owner.Pets.Contains(dealer))
		{
			return 1m;
		}

		if (!props.IsPoweredAttack() || cardSource == null)
		{
			return 1m;
		}

		return 3m;
	}

	public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (participants.Contains(Owner))
		{
			await PowerCmd.Remove(this);
		}
	}

	public override Task AfterRemoved(Creature oldOwner)
	{
		RzdiyDivinityFeedback.Stop();
		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		RzdiyDivinityFeedback.Stop();
		return Task.CompletedTask;
	}
}

// CardKeywordOrder 把 Eternal 排在说明之后；但 018 要求「永恒词条放最顶上」。
// 只对 RzdiyNecronomicurseCard 的最终描述做一次重排，其他卡的正常顺序不动。
[HarmonyPatch]
[HextechPatch("rune.rdziy-018.necro-eternal-top", "死灵诅咒：永恒词条置顶", Rune = typeof(RzdiyHex018Rune))]
internal static class RzdiyNecronomicurseEternalTopPatch
{
	private static readonly MethodInfo? CardTextMethod = typeof(CardModel).Assembly
		.GetType("MegaCrit.Sts2.Core.Entities.Cards.CardKeywordExtensions")
		?.GetMethod("GetCardText", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

	[HarmonyTargetMethod]
	private static MethodBase? TargetMethod()
	{
		return typeof(CardModel).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
			.FirstOrDefault(static m => m.Name == "GetDescriptionForPile" && m.GetParameters().Length == 3);
	}

	[HarmonyPostfix]
	private static void Postfix(CardModel __instance, ref string __result)
	{
		try
		{
			if (__instance is not RzdiyNecronomicurseCard || string.IsNullOrEmpty(__result))
			{
				return;
			}

			string eternalText = CardTextMethod?.Invoke(null, new object[] { CardKeyword.Eternal }) as string ?? string.Empty;
			if (eternalText.Length == 0)
			{
				return;
			}

			string[] lines = __result.Split('\n');
			if (lines.Length <= 1 || lines[^1] != eternalText)
			{
				return;
			}

			__result = eternalText + "\n" + string.Join("\n", lines, 0, lines.Length - 1);
		}
		catch
		{
			// 文本排序失败绝不阻塞卡面显示；退回游戏默认顺序。
		}
	}
}

/// <summary>
/// 018「死灵诅咒」：STS1 Necronomicurse 的 1:1 移植。不能被打出；当这张牌被消耗时，将其返还到你的手牌。
/// 文本对齐 StS1 原版：「不能被打出。这个诅咒无法逃脱。」另加 StS2「永恒」词条（无法移除/变化），
/// 并用 Harmony 把自动生成的「永恒。」行从末尾移到最顶上（CardKeywordOrder 默认把它排在说明之后）。
/// </summary>
public sealed class RzdiyNecronomicurseCard : HextechOwnerPoolTokenCard
{
	private const string NecronomicursePortraitPath = "res://HextechRunesrzdiy180/images/cards/sts1_necronomicurse_art.png";

	public override string PortraitPath => NecronomicursePortraitPath;

	public override int MaxUpgradeLevel => 0;

	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Eternal, CardKeyword.Unplayable];

	public RzdiyNecronomicurseCard()
		: base(-1, CardType.Curse, CardRarity.Curse, TargetType.None, shouldShowInCardLibrary: true)
	{
	}

	public override async Task AfterCardExhausted(PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal)
	{
		// 2026-12-22 round130：不再要求此刻 Pile==Exhaust。其它消耗时效果可能先跑并把牌打了/移到弃牌堆
		// （如 130「所有牌被消耗时会再打出一次」的 AutoPlay / 125 的结算顺序）。只要它还在战斗里且没回到手，
		// 就按 STS1 Necronomicurse 语义补回手牌；已回手则跳过，避免重复 Add。
		if (!ReferenceEquals(card, this)
			|| Owner == null
			|| Owner.Creature.IsDead
			|| card.Pile == null
			|| card.Pile.Type == PileType.Hand)
		{
			return;
		}

		// STS1：Necronomicurse 被消耗时即刻回到手牌（可被再次消耗，反复触发）。
		await CardPileCmd.Add(this, PileType.Hand);
	}
}

/// <summary>
/// 023「勤学精进」：STS1 观者 Lesson Learned 的 1:1 移植。
/// 2 费攻击：造成 10 点伤害（升级 13）。若击杀敌人，升级你牌组中的一张随机牌。消耗。
/// </summary>
public sealed class RzdiyLessonLearnedCard : HextechOwnerPoolTokenCard
{
	private const string LessonLearnedPortraitPath = "res://HextechRunesrzdiy180/images/cards/sts1_lessonLearned_art.png";

	private int _upgradeOrdinal;

	public override string PortraitPath => LessonLearnedPortraitPath;

	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DamageVar(10m, ValueProp.Move)
	];

	public RzdiyLessonLearnedCard()
		: base(2, CardType.Attack, CardRarity.Token, TargetType.AnyEnemy, shouldShowInCardLibrary: true)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");
		// 与原版 Feed/HandOfGreed 同口径：目标身上必须没有阻止“击杀触发”的 Power。
		bool shouldTriggerFatal = cardPlay.Target.Powers.All(static power => power.ShouldOwnerDeathTriggerFatal());
		AttackCommand attack = DamageCmd.Attack(DynamicVars.Damage.BaseValue)
			.FromCard(this, cardPlay)
			.Targeting(cardPlay.Target)
			.WithHitFx("vfx/vfx_attack_slash");
		await attack.Execute(choiceContext);

		bool fatal = attack.Results
			.SelectMany(static results => results)
			.Any(static result => result.WasTargetKilled);
		if (shouldTriggerFatal && fatal)
		{
			await UpgradeRandomDeckCardAsync();
		}
	}

	private async Task UpgradeRandomDeckCardAsync()
	{
		if (Owner == null || Owner.Creature.IsDead)
		{
			return;
		}

		List<CardModel> upgradable = Owner.Deck.Cards
			.Where(static card => card.IsUpgradable)
			.ToList();
		if (upgradable.Count == 0)
		{
			return;
		}

		int ordinal = _upgradeOrdinal++;
		int index = HextechStableRandom.Index(
			(RunState)Owner.RunState,
			upgradable.Count,
			"rzdiy-023-lesson-learned",
			HextechStableRandom.PlayerKey(Owner),
			ordinal.ToString());
		CardModel chosen = upgradable[index];
		ApplyUpgrade(chosen);
	}

	/// <summary>
	/// CardCmd.Upgrade 在 CombatManager.IsEnding（例如斩杀最后一个敌人）时会直接 return，导致“斩杀升级”在收尾一击失效。
	/// 这里镜像它的无动画路径：记入 UpgradedCards 历史、UpgradeInternal + FinalizeUpgradeInternal；正常战斗仍走原版 CardCmd.Upgrade。
	/// 两条路径都用原版事件的随机升级展示（CardPreviewStyle.EventLayout 的 NCardUpgradeVfx），让升级结果原地亮一下。
	/// </summary>
	private static void ApplyUpgrade(CardModel card)
	{
		if (!CombatManager.Instance.IsEnding)
		{
			CardCmd.Upgrade(card, CardPreviewStyle.EventLayout);
			return;
		}

		CardPile? pile = card.Pile;
		if (pile != null && pile.Type == PileType.Deck)
		{
			card.Owner.RunState.CurrentMapPointHistoryEntry?.GetEntry(card.Owner.NetId).UpgradedCards.Add(card.Id);
		}

		card.UpgradeInternal();
		card.FinalizeUpgradeInternal();
		ShowEventUpgradeVfx(card);
	}

	/// <summary>
	/// 与 CardCmd.Upgrade(EventLayout) 同一段原版表现：NCardUpgradeVfx 放进 EventCardPreviewContainer。
	/// 仅用于 IsEnding 时被原版 CardCmd 的早退挡掉的那张已升级牌。
	/// </summary>
	private static void ShowEventUpgradeVfx(CardModel card)
	{
		if (card.Pile is not { Type: PileType.Deck })
		{
			return;
		}

		MegaCrit.Sts2.Core.Nodes.Vfx.NCardUpgradeVfx? vfx = MegaCrit.Sts2.Core.Nodes.Vfx.NCardUpgradeVfx.Create(card);
		Godot.Control? container = MegaCrit.Sts2.Core.Nodes.NRun.Instance?.GlobalUi?.EventCardPreviewContainer;
		if (vfx != null && container != null)
		{
			container.AddChild(vfx);
		}
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Damage.UpgradeValueBy(3m);
	}
}

/// <summary>010 死亡证明的反射桥：走 HextechRunes 内部选择协调器的真实棱彩选择界面（无限刷新 = 自选全池）。</summary>
internal static class RzdiyHex010SelectionBridge
{
	// HextechRuneConfiguration.InfiniteRerollLimit == -1（internal const；该值在 0.115.0 的 HextechRunes 中固定）。
	private const int InfiniteRerollLimit = -1;

	internal sealed record RzdiyHex010RarityPage(HextechRarityTier Rarity, string Label, List<RelicModel> Options);

	internal static List<RelicModel>? BuildRarityPool(Player owner, RunState runState, HextechRarityTier rarity)
	{
		try
		{
			Assembly assembly = typeof(HextechRunesApi).Assembly;
			Type? builder = assembly.GetType("HextechRunes.HextechRunePoolBuilder");
			MethodInfo? build = builder?.GetMethod("BuildSelectableRunePool", BindingFlags.Public | BindingFlags.Static);
			MethodInfo? makeOption = builder?.GetMethod("CreateSelectableRuneOption", BindingFlags.Public | BindingFlags.Static);
			if (build == null || makeOption == null)
			{
				return null;
			}

			object? built = build.Invoke(null, new object?[] { owner, rarity, runState, null });
			if (built is not IEnumerable<RelicModel> relics)
			{
				return null;
			}

			List<RelicModel> options = [];
			foreach (RelicModel relic in relics)
			{
				if (makeOption.Invoke(null, new object?[] { owner, relic }) is RelicModel option)
				{
					options.Add(option);
				}
			}

			return options;
		}
		catch (Exception ex)
		{
			HextechRunesrzdiy180.PackLog.Warn("RzdiyHex010", $"BuildRarityPool failed for {rarity}: {ex.GetType().Name}: {ex.Message}");
			return null;
		}
	}

	internal static List<RzdiyHex010RarityPage> BuildRarityPages(Player owner, RunState runState)
	{
		// 死亡证明新效果：移除自身，从「本局游戏解锁」的棱彩/黄金/白银三页里挑 1 个海克斯并获得。
		// 三页都用官方 BuildSelectableRunePool 的同一合法性口径（配置启用、版本可用、本幕允许、角色可用、已拥有与互斥排除）。
		List<RzdiyHex010RarityPage> pages = [];
		foreach ((HextechRarityTier rarity, string label) in new[] { (HextechRarityTier.Prismatic, "棱彩"), (HextechRarityTier.Gold, "黄金"), (HextechRarityTier.Silver, "白银") })
		{
			List<RelicModel>? options = BuildRarityPool(owner, runState, rarity);
			if (options is { Count: > 0 })
			{
				pages.Add(new RzdiyHex010RarityPage(rarity, label, options));
			}
		}
		return pages;
	}

	private const int SyncedChoiceBucketCapacity = 64;

	internal static async Task<RelicModel?> SelectPrismaticRuneAsync(Player owner, RunState runState, List<RelicModel> options, IReadOnlyList<RzdiyHex010RarityPage> pages)
	{
		// 与锻造选择同一套联机同步事务（本地弹界面，远端等同一候选下标还原）。
		Type? choiceType = typeof(HextechRunesApi).Assembly.GetType("HextechRunes.HextechSyncedRelicChoice");
		FieldInfo? kindField = choiceType?.GetField("RelicOption", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		MethodInfo? selectAsync = choiceType?.GetMethod("SelectAsync", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		if (choiceType == null || kindField == null || selectAsync == null)
		{
			HextechRunesrzdiy180.PackLog.Warn("RzdiyHex010", "Synced prismatic selection API unavailable; using local selection.");
			return await OpenLocalPrismaticSelectionAsync(owner, runState, options, pages);
		}

		try
		{
			object kind = kindField.GetValue(null)!;
			if (options.Count <= SyncedChoiceBucketCapacity)
			{
				return await InvokeSyncedPrismaticSelectionAsync(
					selectAsync, kind, owner, options, "rzdiy-010-prismatic",
					() => OpenLocalPrismaticSelectionAsync(owner, runState, options, pages));
			}

			return await SelectBoundedMultiplayerPrismaticAsync(selectAsync, kind, owner, runState, options, pages);
		}
		catch (Exception ex)
		{
			HextechRunesrzdiy180.PackLog.Warn("RzdiyHex010", $"Synced prismatic selection failed: {ex.GetType().Name}: {ex.Message}");
			throw;
		}
	}

	private static async Task<RelicModel?> InvokeSyncedPrismaticSelectionAsync(
		MethodInfo selectAsync, object kind, Player owner, IReadOnlyList<RelicModel> options, string context, Func<Task<RelicModel?>> selectLocal)
	{
		object? result = selectAsync.Invoke(null, new object?[] { kind, owner, options, context, true, selectLocal });
		if (result is Task<RelicModel?> task)
		{
			return await task;
		}

		if (result is Task plain)
		{
			await plain;
		}

		return null;
	}

	/// <summary>
	/// round140：HextechStableModelIdListCodec 单次候选上限 64，大于 64 的全池直接塞进
	/// HextechSyncedRelicChoice.SelectAsync 会在 CreateRelicChoice 抛 ArgumentOutOfRangeException（309）。
	/// 这里把大池拆成「分组代表 ≤64 → 组内 ≤64」两次官方同步选择：本机仍只在完整三页池界面选一次，
	/// 远端每次只收 ≤64 个候选 ID，最终按组内下标还原同一枚。未改官方线格式。
	/// </summary>
	private static async Task<RelicModel?> SelectBoundedMultiplayerPrismaticAsync(
		MethodInfo selectAsync, object kind, Player owner, RunState runState, List<RelicModel> options, IReadOnlyList<RzdiyHex010RarityPage> pages)
	{
		if (options.Count > SyncedChoiceBucketCapacity * SyncedChoiceBucketCapacity)
		{
			throw new InvalidOperationException($"Three-page prismatic pool too large for two-level sync: {options.Count}");
		}

		int groupSize = (options.Count + SyncedChoiceBucketCapacity - 1) / SyncedChoiceBucketCapacity;
		List<RelicModel> groupReps = [];
		for (int i = 0; i < options.Count; i += groupSize) groupReps.Add(options[i]);

		RelicModel? localChoice = null;
		RelicModel? groupRep = await InvokeSyncedPrismaticSelectionAsync(
			selectAsync, kind, owner, groupReps, "rzdiy-010-prismatic#stage1-groups",
			async () =>
			{
				localChoice = await OpenLocalPrismaticSelectionAsync(owner, runState, options, pages);
				if (localChoice == null) return null;
				int chosenIndex = IndexOfRelicOption(options, localChoice);
				if (chosenIndex < 0)
				{
					HextechRunesrzdiy180.PackLog.Warn("RzdiyHex010", $"Selected relic not found in three-page pool: {localChoice.Id.Entry}");
					return null;
				}
				return groupReps[chosenIndex / groupSize];
			});
		if (groupRep == null) return null;

		int group = IndexOfRelicOption(groupReps, groupRep);
		if (group < 0)
		{
			throw new InvalidOperationException("Synced three-page group representative is not in local option list.");
		}
		int start = group * groupSize;
		int count = Math.Min(groupSize, options.Count - start);
		List<RelicModel> groupOptions = options.GetRange(start, count);
		HextechRunesrzdiy180.PackLog.Info("RzdiyHex010", $"Bucket sync: options={options.Count} groupSize={groupSize} groups={groupReps.Count} chosenGroup={group} groupOptions={count}");

		return await InvokeSyncedPrismaticSelectionAsync(
			selectAsync, kind, owner, groupOptions, $"rzdiy-010-prismatic#stage2-{group}",
			() => Task.FromResult(localChoice));
	}

	private static int IndexOfRelicOption(IReadOnlyList<RelicModel> options, RelicModel? relic)
	{
		if (relic == null) return -1;
		for (int i = 0; i < options.Count; i++)
		{
			if (ReferenceEquals(options[i], relic)) return i;
		}

		var id = relic.CanonicalInstance?.Id ?? relic.Id;
		for (int i = 0; i < options.Count; i++)
		{
			if ((options[i].CanonicalInstance?.Id ?? options[i].Id) == id) return i;
		}
		return -1;
	}

	private static async Task<RelicModel?> OpenLocalPrismaticSelectionAsync(Player owner, RunState runState, List<RelicModel> options, IReadOnlyList<RzdiyHex010RarityPage> pages)
	{
		int initialCount = Math.Min(3, options.Count);
		List<RelicModel> initial = HextechStableRandom.PickDistinct(
			options,
			initialCount,
			runState,
			static relic => relic.Id.Entry,
			"rzdiy-010-prismatic-initial",
			HextechStableRandom.PlayerKey(owner));
		object? screen = await CreateSelectionScreenAsync(initial, options);
		if (screen == null)
		{
			return null;
		}

		AttachRarityTabs(screen, pages);

		MethodInfo? selectedMethod = screen.GetType().GetMethod("RelicsSelected", BindingFlags.Public | BindingFlags.Instance);
		if (selectedMethod == null)
		{
			return null;
		}

		object? selectedTask = selectedMethod.Invoke(screen, new object[] { true });
		if (selectedTask is Task<IEnumerable<RelicModel>> task)
		{
			IEnumerable<RelicModel> selected = await task;
			return selected.FirstOrDefault();
		}

		return null;
	}


	/// <summary>给官方自选界面加「棱彩 / 黄金 / 白银」三页标签：用按钮可见性切页，不改变官方确认/联机逻辑。</summary>
	private static void AttachRarityTabs(object screen, IReadOnlyList<RzdiyHex010RarityPage> pages)
	{
		try
		{
			if (screen is not Godot.Control control || pages.Count <= 1) return;
			if (control.FindChild("SelfPickPanel", true, false) is not Godot.Control panel) return;
			if (control.FindChild("SelfPickGrid", true, false) is not Godot.Control grid) return;
			HideDeathProofChrome(control, panel);

			Dictionary<string, int> pageByEntry = new(StringComparer.Ordinal);
			for (int i = 0; i < pages.Count; i++)
			{
				foreach (RelicModel option in pages[i].Options) pageByEntry[ModelDb.GetId(option.GetType()).Entry] = i;
			}

			List<Godot.Button>[] pageButtons = new List<Godot.Button>[pages.Count];
			for (int i = 0; i < pages.Count; i++) pageButtons[i] = [];
			foreach (Godot.Node child in grid.GetChildren())
			{
				if (child is not Godot.Button button) continue;
				string name = button.Name.ToString();
				const string prefix = "SelfPick_";
				if (!name.StartsWith(prefix, StringComparison.Ordinal)) continue;
				int pageIndex = pageByEntry.TryGetValue(name[prefix.Length..], out int page) ? page : 0;
				pageButtons[pageIndex].Add(button);
			}

			Godot.HBoxContainer tabs = new()
			{
				Name = "RzdiyHex010RarityTabs",
				SizeFlagsHorizontal = Godot.Control.SizeFlags.ExpandFill,
				Alignment = Godot.BoxContainer.AlignmentMode.Center
			};
			tabs.AddThemeConstantOverride("separation", 12);
			List<Godot.Button> tabButtons = [];
			void ShowPage(int pageIndex)
			{
				for (int i = 0; i < pageButtons.Length; i++)
				{
					foreach (Godot.Button button in pageButtons[i]) button.Visible = i == pageIndex;
				}
				for (int i = 0; i < tabButtons.Count; i++) tabButtons[i].ButtonPressed = i == pageIndex;
			}
			for (int i = 0; i < pages.Count; i++)
			{
				int pageIndex = i;
				Godot.Button tab = new()
				{
					Name = $"Rzdiy010RarityTab_{i}",
					Text = pages[i].Label,
					ToggleMode = true,
					ButtonPressed = i == 0,
					CustomMinimumSize = new Godot.Vector2(170f, 52f)
				};
				tab.Pressed += () => ShowPage(pageIndex);
				tabs.AddChild(tab);
				tabButtons.Add(tab);
			}
			panel.AddChild(tabs);
			panel.MoveChild(tabs, 1);
			ShowPage(0);
			HextechRunesrzdiy180.PackLog.Info("RzdiyHex010", $"Rarity pages attached: {string.Join("/", pages.Select(static p => $"{p.Label}={p.Options.Count}"))}");
		}
		catch (Exception ex)
		{
			HextechRunesrzdiy180.PackLog.Warn("RzdiyHex010", $"AttachRarityTabs failed: {ex.GetType().Name}: {ex.Message}");
		}
	}


	/// <summary>死亡证明专属：去掉官方选择页的标题「选择一枚海克斯符文」和无限重随说明，并把空确认文案改为「选择一个海克斯」。</summary>
	private static void HideDeathProofChrome(Godot.Control control, Godot.Control panel)
	{
		// Title = ContentPanel/MarginContainer/root 的第一个子节点（BuildContentRoot 顺序固定）。
		if (control.FindChild("ContentPanel", true, false) is Godot.Control contentPanel
			&& contentPanel.GetChildCount() > 0
			&& contentPanel.GetChild(0) is Godot.Control contentMargin
			&& contentMargin.GetChildCount() > 0
			&& contentMargin.GetChild(0) is Godot.Control root
			&& root.GetChildCount() > 0
			&& root.GetChild(0) is Godot.Control title)
		{
			title.Visible = false;
		}

		// SelfPickPanel 原顺序：hint(MegaLabel) → ScrollContainer → ConfirmButton。
		if (panel.GetChildCount() > 0 && panel.GetChild(0) is Godot.Control hint && hint is not Godot.ScrollContainer)
		{
			hint.Visible = false;
		}

		try
		{
			FieldInfo? confirmLabelField = control.GetType().GetField("_selfPickConfirmLabel", BindingFlags.Instance | BindingFlags.NonPublic);
			object? confirmLabel = confirmLabelField?.GetValue(control);
			if (confirmLabel != null)
			{
				MethodInfo? setText = confirmLabel.GetType().GetMethod("SetTextAutoSize", [typeof(string)]);
				if (setText != null) setText.Invoke(confirmLabel, ["选择一个海克斯"]);
				else confirmLabel.GetType().GetProperty("Text")?.SetValue(confirmLabel, "选择一个海克斯");
			}
		}
		catch (Exception ex)
		{
			HextechRunesrzdiy180.PackLog.Warn("RzdiyHex010", $"Adjust handle chrome failed: {ex.GetType().Name}: {ex.Message}");
		}
	}

	private static async Task<object?> CreateSelectionScreenAsync(IReadOnlyList<RelicModel> initial, IReadOnlyList<RelicModel> selfPickPool)
	{
		Type? coordinator = typeof(HextechRunesApi).Assembly.GetType("HextechRunes.HextechRuneSelectionCoordinator");
		MethodInfo? create = coordinator?.GetMethod("CreateRuneSelectionScreenAsync", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		if (create == null)
		{
			return null;
		}

		ParameterInfo[] parameters = create.GetParameters();
		object?[] args = new object?[parameters.Length];
		for (int i = 0; i < parameters.Length; i++)
		{
			args[i] = parameters[i].HasDefaultValue ? parameters[i].DefaultValue : null;
		}

		void SetByName(string name, object? value)
		{
			for (int i = 0; i < parameters.Length; i++)
			{
				if (parameters[i].Name == name)
				{
					args[i] = value;
					return;
				}
			}
		}

		SetByName("relics", initial);
		SetByName("monsterHexRelic", null);
		SetByName("playerRuneRerollLimit", InfiniteRerollLimit);
		SetByName("selfPickPool", selfPickPool);
		SetByName("continueOnly", false);

		object? taskObject = create.Invoke(null, args);
		if (taskObject is Task task)
		{
			await task;
			return task.GetType().GetProperty("Result")?.GetValue(task);
		}

		return null;
	}
}
