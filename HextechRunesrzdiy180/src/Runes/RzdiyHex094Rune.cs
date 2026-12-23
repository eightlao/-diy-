using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunesrzdiy180;

/// <summary>所有遗物每回合计数额外加二，获得随机四个计数遗物</summary>
public sealed partial class RzdiyHex094Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	private const int CounterBonus = 2;
	private const int RelicGrantCount = 4;

	// 2026-12-22 round132：苦无/手里剑/锁镰（镰刃）的 ShowCounter 只在战斗中为 true，选海克斯时（非战斗）会被漏掉。
	// 候选池用与战斗内 ShowCounter 等效的静态判定补齐这三件；其余计数遗物仍按 ShowCounter 判定。
	private static bool IsCounterRelicCandidate(RelicModel relic)
		=> relic.ShowCounter || relic is Kunai or Shuriken or Kusarigama;

	private static readonly MethodInfo? InvokeDisplayAmountChangedMethod =
		typeof(RelicModel).GetMethod("InvokeDisplayAmountChanged", BindingFlags.Instance | BindingFlags.NonPublic);

	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		if (Owner.Creature.IsDead)
		{
			return;
		}

		List<RelicModel> pool = ModelDb.AllRelics
			.Where(static relic => IsCounterRelicCandidate(relic))
			.Where(static relic => relic is not HextechRelicBase && !HextechRunesApi.IsHextechRelic(relic))
			.Where(static relic => relic.Rarity is RelicRarity.Common or RelicRarity.Uncommon or RelicRarity.Rare)
			.Where(relic => Owner.Relics.All(owned => owned.Id != relic.Id))
			.DistinctBy(static relic => relic.Id)
			.OrderBy(static relic => relic.Id.Entry, StringComparer.Ordinal)
			.ToList();
		if (pool.Count == 0)
		{
			return;
		}

		List<RelicModel> picked = HextechStableRandom.PickDistinct(
			pool,
			RelicGrantCount,
			(RunState)Owner.RunState,
			static relic => relic.Id.Entry,
			"rzdiy-hex094-counter-relics",
			HextechStableRandom.PlayerKey(Owner));
		if (picked.Count == 0)
		{
			return;
		}

		Flash();
		await RelicBundleGrantHelper.GrantRelics(Owner, picked.Select(static relic => relic.GetType()));
	}

	// 「所有遗物每回合计数额外加二」：每回合开始，对持有的所有 ShowCounter 遗物的 int 计数状态 +2。
	// 原版计数器分两类：SavedProperty（TurnsSeen/AttacksPlayed/TimesUsed 等）与每回合私有的内存计数（如 Kunai 的 _attacksPlayedThisTurn）；
	// 这里统一反射：先写可读写的 int 属性（setter 会刷新显示），再补没有属性包装的 int 字段，覆盖两类计数。
	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner || Owner.Creature.IsDead)
		{
			return;
		}

		bool changed = false;
		int penNibStacks = 0;
		int bookOfFiveRingsHeals = 0;
		bool lastingCandyArmed = false;
		foreach (RelicModel relic in Owner.Relics.ToList())
		{
			if (ReferenceEquals(relic, this) || !relic.ShowCounter)
			{
				continue;
			}

			// 2026-12-22 round132 门禁：HextechRelicBase 覆盖全部海克斯与锻造器（HextechForgeBase）。
			// 它们的 ShowCounter 是叠层数 SavedStackCount、任务/历史派生计数或内部状态位，不是原版「每回合计数遗物」的阈值计数器。
			// 例：锻造器 SavedStackCount 被 +2 会永久多叠 2 层；实验体 SavedRoomsEntered、061 的额外能量上限、忍术修炼的整局奖励计数同理，均不能碰。
			// 只对原版普通遗物加计数；海克斯与锻造器一概跳过。
			if (relic is HextechRelicBase || HextechRunesApi.IsHextechRelic(relic))
			{
				continue;
			}

			// round136：LetterOpener 在 AfterSideTurnStart 才把 SkillsPlayedThisTurn 清零（晚于本钩子），
			// 这里 +2 会被它立刻吃掉。改交下方 RzdiyHex094LetterOpenerLateBumpPatch 在清零后补 +2。
			if (relic is LetterOpener)
			{
				continue;
			}

			// round136：PaelsLegion 的 ShowCounter 来自私有 Cooldown；它不是阈值计数。
			// 未加门禁时每回合 Bump +2、它自身 AfterSideTurnStart 又 -1 → 冷却只增不减，格挡翻倍永远回不来。
			if (relic is MegaCrit.Sts2.Core.Models.Relics.PaelsLegion)
			{
				continue;
			}

			// 以下两项为历史遗留的 HextechRelicBase 特判（现已被上面的总门禁覆盖，保留以兼容旧结构）：
			// 本包两个不能盲加 int 的 ShowCounter：九龙是 9-bit 掩码（数值 +2 会点亮错误药品位）；忍术修炼另有历史派生计数/首奖位。
			if (relic is TrueNineDragonPowerRune)
			{
				continue;
			}
			if (relic is NinjutsuTrainingRune ninjutsu)
			{
				int ninjutsuCount = ReadIntCounter(ninjutsu, "SavedNinjutsuCount");
				if (ninjutsuCount >= 0)
				{
					int nextThreshold = ninjutsuCount < 6 ? 6 : ninjutsuCount < 10 ? 10 : int.MaxValue;
					int target = ninjutsuCount + CounterBonus;
					if (nextThreshold != int.MaxValue && target >= nextThreshold)
					{
						// 停回奖励阈值前一格，下一张相应小刀会走原版 ResolveThresholds 发奖。
						target = nextThreshold - 1;
					}
					WriteIntCounter(ninjutsu, "SavedNinjutsuCount", target);
					changed = true;
				}
				continue;
			}

			Dictionary<FieldInfo, int>? fieldsBefore = null;
			RelicStatus statusBefore = relic.Status;
			try
			{
				int displayBefore = ReadDisplayAmountSafe(relic);
				fieldsBefore = CaptureIntFields(relic);
				bool relicChanged = false;

				int penNibBefore = relic is PenNib penNib ? penNib.AttacksPlayed : -1;
				bool clamp = TryGetCounterClamp(relic, out string clampProperty, out int clampThreshold);
				int clampBefore = clamp ? ReadIntCounter(relic, clampProperty) : -1;
				bool hasHardCap = TryGetCounterHardCap(relic, out string hardCapProperty, out int hardCap);
				int hardCapBefore = hasHardCap ? ReadIntCounter(relic, hardCapProperty) : -1;

				relicChanged |= BumpCounterState(relic, CounterBonus) > 0;

				if (penNibBefore >= 0)
				{
					int crossed = (penNibBefore + CounterBonus) / 10 - penNibBefore / 10;
					if (crossed > 0 && Owner.GetRelic<RzdiyHex148Rune>() != null)
					{
						// 升级：钢笔尖把 10 次一循环改成“每 2 次攻击后置 9，下一次攻击双倍”。
						// 这里不能用 10 阈值 -> PenNib buff：148 的 setter 会在下一次攻击时把 2→9 再送一次
						// 触发（RzdiyPenNibPower 与 AttackToDouble 同击叠加/连击混乱）。
						// 148 在场：+2 直接钉到原版 148 的“就绪位”9（等价 ceil并阈：7→9、8→9、9→9）。
						WriteIntCounter(relic, nameof(PenNib.AttacksPlayed), 9);
					}
					else if (crossed > 0)
					{
						// 原版钢笔尖：+2 跨过 10 时 setter 把 8→0/9→1，但不会设 AttackToDouble，
						// 下一张攻击不翻倍。跨阈值就补 1 层“钢笔尖”buff（图标用钢笔尖遗物图标）。
						penNibStacks += crossed;
					}
				}
				else if (relic is BookOfFiveRings bookOfFiveRings
					&& clampBefore >= 0
					&& clampThreshold > 1)
				{
					// 五轮书是“每 5 张牌加牌 → 回复 20”：+2 跨过 5 的倍数时，不再卡 4（threshold-1）等玩家加牌，
					// 而是立刻补发原版 Heal，并把 CardsAdded 落到 crossing 之后的余数（照原版 % 语义）。
					int after = clampBefore + CounterBonus;
					int crossed = after / clampThreshold - clampBefore / clampThreshold;
					if (crossed > 0)
					{
						WriteIntCounter(relic, clampProperty, after % clampThreshold);
						bookOfFiveRingsHeals += crossed;
					}
				}
				else if (clamp
					&& clampBefore >= 0
					&& clampThreshold > 1
					&& (clampBefore % clampThreshold) + CounterBonus >= clampThreshold
					&& await TryTriggerCounterThresholdEffectAsync(choiceContext, relic, clampProperty, clampBefore, clampThreshold))
				{
					// 2026-12-22 round133：所有“跨阈值触发型”遗物都已由 helper 立即补发原版效果，并把计数写为余数/对应状态。
				}
				else if (clamp
					&& clampBefore >= 0
					&& clampThreshold > 1
					&& (clampBefore % clampThreshold) + CounterBonus >= clampThreshold
					&& (relic is PaelsWing or BrilliantScarf or LastingCandy))
				{
					// 2026-12-22 round133：通用「threshold−1」兜底已移除；此处只保留必须靠就绪态生效的 3 类：
					// PaelsWing（献祭下一次奖励才发，无法回合开始直接发）、BrilliantScarf（第6张牌免费看 ==threshold−1 状态）、
					// LastingCandy（下一场战斗奖励看 CombatRewardsSeen 奇偶）。不是“跨阈值触发型”，不能即时补发。
					if (relic is LastingCandy)
					{
						// LastingCandy 看 CombatRewardsSeen 奇偶（奇数=下一场战斗奖励多一张能力牌）。不靠 threshold−1，
						// 直接把跨阈后的值写成奇数（偶数就 +1），就绪标志/RzdiyLastingCandyPower 照旧。
						int armed = clampBefore + CounterBonus;
						if (armed % 2 == 0) armed++;
						WriteIntCounter(relic, clampProperty, armed);
						lastingCandyArmed = true;
						// LastingCandy.CombatRewardsSeen 的 setter 不会 InvokeDisplayAmountChanged；补一次刷新。
						try { InvokeDisplayAmountChangedMethod?.Invoke(relic, null); } catch (Exception) { }
					}
					else
					{
						// 只有 PaelsWing（无法在回合开始直接完成奖励）与 BrilliantScarf（第6张免费是 ==threshold−1 的持续状态）
						// 仍需写到就绪位；其余触发型已由 TryTriggerCounterThresholdEffectAsync 即时补发原版效果。
						WriteIntCounter(relic, clampProperty, clampThreshold - 1);
					}
				}

				// 通用“压制”（其它模组也适用）：不再只认写死类型表。外部模组若在自己的 DynamicVars 里声明了
				// 数字阈值（如 N 张牌/回合、N 次攻击…），本次 +2 从 < t 跨到 >= t 且候选阈值唯一时，
				// 回滚初乘并只添到 t-1，避免跨过阈值但没有原版 handler 的“溢出跳效果”。
				// 只对未知程序集做（本包/原版已有精确表）；多个候选阈值或重放后显示未到 t-1 就放弃或恢复快照。
				if (!clamp && penNibBefore < 0 && displayBefore >= 0
					&& relic.GetType().Assembly != typeof(RelicModel).Assembly
					&& relic.GetType().Assembly != typeof(RzdiyHex094Rune).Assembly
					&& TryInferForeignCounterClamp(relic, displayBefore, displayAfter: ReadDisplayAmountSafe(relic), out int inferredThreshold))
				{
					int desired = inferredThreshold - 1;
					int retryDelta = desired - displayBefore;
					RestoreIntFields(relic, fieldsBefore);
					relic.Status = statusBefore;
					try { InvokeDisplayAmountChangedMethod?.Invoke(relic, null); } catch (Exception) { }
					if (retryDelta > 0 && retryDelta < CounterBonus)
					{
						relicChanged |= BumpCounterState(relic, retryDelta) > 0;
					}
					else
					{
						relicChanged = false;
					}
					if (ReadDisplayAmountSafe(relic) != desired)
					{
						RestoreIntFields(relic, fieldsBefore);
					relic.Status = statusBefore;
						try { InvokeDisplayAmountChangedMethod?.Invoke(relic, null); } catch (Exception) { }
						relicChanged = false;
					}
					PackLog.Info("Rzdiy094", $"Foreign counter inferred clamp: {relic.GetType().Name} before={displayBefore} after=+{CounterBonus} threshold={inferredThreshold} -> {desired}.");
				}

				if (hasHardCap && hardCapBefore > 0)
				{
					// 有硬上限的遗物（Girya maxLifts、WingedBoots 使用次数、Byrdpip 6、SwordOfStone 5）：
					// 加 2 后钉回 cap，避免计数越过满值（如 WingedBoots 显示 3-TimesUsed 为负数）。
					int hardCapAfter = ReadIntCounter(relic, hardCapProperty);
					if (hardCapAfter > hardCap) WriteIntCounter(relic, hardCapProperty, hardCap);
				}

				if (relic is MegaCrit.Sts2.Core.Models.Relics.Wuppy wuppy)
				{
					// Wuppy 上限 60（strongHp）：两格 HP 计数也不允许顶出满值。
					if (wuppy.CurrentHp > MegaCrit.Sts2.Core.Models.Relics.Wuppy.strongHp) wuppy.CurrentHp = MegaCrit.Sts2.Core.Models.Relics.Wuppy.strongHp;
					if (wuppy.MaxHp > MegaCrit.Sts2.Core.Models.Relics.Wuppy.strongHp) wuppy.MaxHp = MegaCrit.Sts2.Core.Models.Relics.Wuppy.strongHp;
				}

				// 不再用“DisplayAmount 必须变化”否决其它模组的计数 +2：那会把不少按战史/派生字段
				// 实时算显示数的扩展遗物直接回滚掉。可写的 int 计数照常 +2，异常见下：只有读数变负
				// 或处理抛异常（事务恢复）才恢复快照；显示没变也保留其真实计数改动。
				int displayAfter = ReadDisplayAmountSafe(relic);
				if (displayAfter == int.MinValue || (displayBefore >= 0 && displayAfter < 0))
				{
					RestoreIntFields(relic, fieldsBefore);
					relic.Status = statusBefore;
					try { InvokeDisplayAmountChangedMethod?.Invoke(relic, null); } catch (Exception) { }
					PackLog.Warn("Rzdiy094", $"Counter bump reverted (DisplayAmount invalid: {displayAfter}) for {relic.GetType().Name}.");
					relicChanged = false;
				}

				changed |= relicChanged;
			}
			catch (Exception ex)
			{
				// 事务恢复：若 setter/读数中途抛错（含其它模组不接受的越界值），把这次已改的 int 全部还原，
				// 不能把半截状态留给遗物（这是“不会因为溢出而报错”的兜底）。
				if (fieldsBefore != null)
				{
					try
					{
						RestoreIntFields(relic, fieldsBefore);
						relic.Status = statusBefore;
					}
					catch (Exception)
					{
					}
					try { InvokeDisplayAmountChangedMethod?.Invoke(relic, null); } catch (Exception) { }
				}
				PackLog.Warn("Rzdiy094", $"Counter bump rolled back for {relic.GetType().Name}: {ex.GetType().Name}: {ex.Message}");
			}
		}

		if (bookOfFiveRingsHeals > 0)
		{
			BookOfFiveRings? bookOfFiveRings = Owner.GetRelic<BookOfFiveRings>();
			if (bookOfFiveRings != null)
			{
				await CreatureCmd.Heal(Owner.Creature, bookOfFiveRings.DynamicVars["Heal"].BaseValue * bookOfFiveRingsHeals);
			}
		}

		if (penNibStacks > 0)
		{
			await PowerCmd.Apply<RzdiyPenNibPower>(choiceContext, Owner.Creature, penNibStacks, Owner.Creature, null);
		}

		if (lastingCandyArmed && Owner.Creature.GetPower<RzdiyLastingCandyPower>() == null)
		{
			// 与 TheHuntPower 同模式的展示型 buff：真正的额外能力牌仍由就绪后的原版 LastingCandy.TryModifyCardRewardOptions 发出。
			await PowerCmd.Apply<RzdiyLastingCandyPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, null);
		}

		if (changed)
		{
			Flash();
		}
	}

	/// <summary>
	/// 2026-12-22 round133：094 的 +2 跨过阈值时，原版很多触发都是「条件走完后才发效果」（AfterCardPlayed / AfterTurn ...）；
	/// 只写数会跳阈值、不归零、不触发。这里按原版代码即时补发对应效果，并写回正确的余数/状态：
	/// Nunchaku 能量1；IronClub 抽1；Metronome 全体30；Happy/FakeHappy 能量1；Pendulum 抽1；PollinousCore 抽2；
	/// FishingRod 随机升级1；ToyBox 融化1件蜡遗物；SwordOfStone → SwordOfJade；苦无敏捷1；手里剑力量1；
	/// OrnamentalFan 格挡4；锁镰 6 伤害；LetterOpener 全体5伤害。PaelsWing / BrilliantScarf / LastingCandy 属状态型，返回 false 交回法。
	/// </summary>
	private async Task<bool> TryTriggerCounterThresholdEffectAsync(PlayerChoiceContext choiceContext, RelicModel relic, string propertyName, int before, int threshold)
	{
		int after = before + CounterBonus;
		switch (relic)
		{
			case Nunchaku nunchaku:
				WriteIntCounter(relic, propertyName, after % threshold);
				await PlayerCmd.GainEnergy(nunchaku.DynamicVars.Energy.BaseValue, Owner);
				break;
			case IronClub:
				WriteIntCounter(relic, propertyName, after % threshold);
				await CardPileCmd.Draw(choiceContext, 1m, Owner);
				break;
			case Metronome metronome:
				WriteIntCounter(relic, propertyName, threshold);
				await CreatureCmd.Damage(choiceContext, Owner.Creature.CombatState.HittableEnemies, metronome.DynamicVars.Damage, Owner.Creature);
				break;
			case HappyFlower flower:
				WriteIntCounter(relic, propertyName, after % threshold);
				await PlayerCmd.GainEnergy(flower.DynamicVars.Energy.BaseValue, Owner);
				break;
			case FakeHappyFlower fakeFlower:
				WriteIntCounter(relic, propertyName, after % threshold);
				await PlayerCmd.GainEnergy(fakeFlower.DynamicVars.Energy.BaseValue, Owner);
				break;
			case Pendulum pendulum:
				WriteIntCounter(relic, propertyName, after % threshold);
				await CardPileCmd.Draw(choiceContext, pendulum.DynamicVars.Cards.BaseValue, Owner);
				break;
			case PollinousCore core:
				// round136：+2 可能过冲（before=3→after=5，threshold=4），必须写余数 after%threshold，不能一律写 0（会少抽一次）。
				WriteIntCounter(relic, propertyName, after % threshold);
				await CardPileCmd.Draw(choiceContext, core.DynamicVars.Cards.BaseValue, Owner);
				break;
			case TuningFork tuningFork:
				// round137：TuningFork 是 >= 触发（非 %==0）。+2 跨阈若不即时补格挡，SkillsPlayed 会一路涨到 18 层。
				WriteIntCounter(relic, propertyName, after % threshold);
				await CreatureCmd.GainBlock(Owner.Creature, tuningFork.DynamicVars.Block, null);
				break;
			case JossPaper jossPaper:
			{
				// round137：JossPaper 只在 AfterCardExhausted/回合末调 DrawIfThresholdMet 才 %=；094 直接 +2 不调它，
				// CardsExhausted 会一路累积到 33。跨阈时按原版 DrawIfThresholdMet 补抽 floor(after/threshold) 次并写余数。
				int draws = after / threshold;
				WriteIntCounter(relic, propertyName, after % threshold);
				if (draws > 0) await CardPileCmd.Draw(choiceContext, draws, Owner);
				break;
			}
			case FishingRod fishingRod:
			{
				WriteIntCounter(relic, propertyName, after % threshold);
				IEnumerable<CardModel> items = PileType.Deck.GetPile(Owner).Cards.Where(static c => c.IsUpgradable);
				CardModel? card = Owner.PlayerRng.NonCombatGeneration.NextItem(items);
				if (card != null) CardCmd.Upgrade(card);
				break;
			}
			case ToyBox toyBox:
			{
				int cap = toyBox.DynamicVars["Combats"].IntValue * toyBox.DynamicVars["Relics"].IntValue;
				// ToyBox 的 IsUsedUp 看绝对 CombatsSeen（上限 Combats*Relics=15），不能写余数否则永远用不完；写 after、到顶封 cap。
				WriteIntCounter(relic, propertyName, after >= cap ? cap : after);
				RelicModel? wax = Owner.Relics.FirstOrDefault(static r => r != null && r.IsWax && !r.IsMelted);
				if (wax != null) await RelicCmd.Melt(wax);
				break;
			}
			case SwordOfStone sword:
				await RelicCmd.Replace(sword, ModelDb.Relic<SwordOfJade>().ToMutable());
				break;
			case Kunai kunai:
				WriteIntCounter(relic, propertyName, after % threshold);
				await PowerCmd.Apply<DexterityPower>(choiceContext, kunai.Owner.Creature, kunai.DynamicVars.Dexterity.BaseValue, kunai.Owner.Creature, null);
				break;
			case Shuriken shuriken:
				WriteIntCounter(relic, propertyName, after % threshold);
				await PowerCmd.Apply<StrengthPower>(choiceContext, shuriken.Owner.Creature, shuriken.DynamicVars.Strength.BaseValue, shuriken.Owner.Creature, null);
				break;
			case OrnamentalFan fan:
				WriteIntCounter(relic, propertyName, after % threshold);
				await CreatureCmd.GainBlock(Owner.Creature, fan.DynamicVars.Block, null);
				break;
			case Kusarigama kusarigama:
			{
				WriteIntCounter(relic, propertyName, after % threshold);
				Creature? target = kusarigama.Owner.RunState.Rng.CombatTargets.NextItem(kusarigama.Owner.Creature.CombatState.HittableEnemies);
				if (target != null) await CreatureCmd.Damage(choiceContext, target, kusarigama.DynamicVars.Damage, kusarigama.Owner.Creature);
				break;
			}
			case LetterOpener opener:
				WriteIntCounter(relic, propertyName, after % threshold);
				await CreatureCmd.Damage(choiceContext, Owner.Creature.CombatState.HittableEnemies, opener.DynamicVars.Damage, Owner.Creature);
				break;
			default:
				return false;
		}
		PackLog.Info("Rzdiy094", $"threshold crossing effect triggered: {relic.GetType().Name} before={before} +{CounterBonus}={after} threshold={threshold}.");
		return true;
	}

	/// <summary>
	/// 094 的 +2 可能跨过“按 %==0 / ==阈值 才结算”的计数遗物触发点；跨过去时原版不会补效果。
	/// 对这类遗物在跨阈值时改为停在阈值前一格（Active），下一次原版自然触发即可生效（钢笔尖另走 RzdiyPenNibPower）。
	/// </summary>
	// 只给“恰好踩中阈值才触发（== / 取模）”的遗物做 clamp。
	// GalacticDust 的 DisplayAmount 本身取 StarsSpent % 阈值（不会显示大数）；其 AfterStarsSpent 用 floor(StarsSpent/阈值) 一次结清，
	// 若 clamp 到 threshold-1=9，094 每回合 +2 会把它永远钉在 9（星系尘埃卡9），因此不含它。
	// round137：TuningFork 与 JossPaper 的 DisplayAmount 是绝对计数（>=触发、只减一次/%=），必须纳入 clamp+即时补发，
	// 否则 094 +2 不经过它们的 AfterCardPlayed/AfterCardExhausted/回合末 DrawIfThresholdMet，会显示 18/33 层。
	private static bool TryGetCounterClamp(RelicModel relic, out string propertyName, out int threshold)
	{
		switch (relic)
		{
			case Nunchaku nunchaku:
				propertyName = nameof(Nunchaku.AttacksPlayed); threshold = nunchaku.DynamicVars.Cards.IntValue; return true;
			case IronClub ironClub:
				propertyName = nameof(IronClub.CardsPlayed); threshold = ironClub.DynamicVars.Cards.IntValue; return true;
			case BookOfFiveRings rings:
				propertyName = nameof(BookOfFiveRings.CardsAdded); threshold = rings.DynamicVars.Cards.IntValue; return true;
			case Metronome metronome:
				propertyName = "OrbsChanneled"; threshold = metronome.DynamicVars["OrbCount"].IntValue; return true;
			case HappyFlower flower:
				propertyName = nameof(HappyFlower.TurnsSeen); threshold = flower.DynamicVars["Turns"].IntValue; return true;
			case FakeHappyFlower fakeFlower:
				propertyName = nameof(FakeHappyFlower.TurnsSeen); threshold = fakeFlower.DynamicVars["Turns"].IntValue; return true;
			case Pendulum pendulum:
				propertyName = nameof(Pendulum.TurnsSeen); threshold = pendulum.DynamicVars["Turns"].IntValue; return true;
			case FishingRod fishingRod:
				propertyName = nameof(FishingRod.CombatsSeen); threshold = fishingRod.DynamicVars["Combats"].IntValue; return true;
			case ToyBox toyBox:
				propertyName = nameof(ToyBox.CombatsSeen); threshold = toyBox.DynamicVars["Combats"].IntValue; return true;
			case PaelsWing wing:
				propertyName = nameof(PaelsWing.RewardsSacrificed); threshold = wing.DynamicVars["Sacrifices"].IntValue; return true;
			case SwordOfStone sword:
				propertyName = nameof(SwordOfStone.ElitesDefeated); threshold = sword.DynamicVars["Elites"].IntValue; return true;
			case BrilliantScarf scarf:
				propertyName = "CardsPlayedThisTurn"; threshold = scarf.DynamicVars.Cards.IntValue; return true;
			case PollinousCore core:
				propertyName = nameof(PollinousCore.TurnsSeen); threshold = core.DynamicVars["Turns"].IntValue; return true;
			case TuningFork tuningFork:
				// round137：原版 AfterCardPlayed 是 >=10 时给7格挡并只减一次10；+2 跨阈不即时补就显示18层。
				propertyName = nameof(TuningFork.SkillsPlayed); threshold = tuningFork.DynamicVars.Cards.IntValue; return true;
			case JossPaper jossPaper:
				// round137：原版 DrawIfThresholdMet 到5抽1并%=5；094 +2 必须立即按 after/5 补抽并写余数，否则见33层。
				propertyName = nameof(JossPaper.CardsExhausted); threshold = jossPaper.DynamicVars["ExhaustAmount"].IntValue; return true;
			case Kunai kunai:
				propertyName = "AttacksPlayedThisTurn"; threshold = kunai.DynamicVars.Cards.IntValue; return true;
			case Shuriken shuriken:
				propertyName = "AttacksPlayedThisTurn"; threshold = shuriken.DynamicVars.Cards.IntValue; return true;
			case OrnamentalFan fan:
				propertyName = "AttacksPlayedThisTurn"; threshold = fan.DynamicVars.Cards.IntValue; return true;
			case Kusarigama kusarigama:
				propertyName = "AttacksPlayedThisTurn"; threshold = kusarigama.DynamicVars.Cards.IntValue; return true;
			case LetterOpener opener:
				propertyName = "SkillsPlayedThisTurn"; threshold = opener.DynamicVars.Cards.IntValue; return true;
			case LastingCandy lastingCandy:
				// 吃不完的糖只看 CombatRewardsSeen%2；裸 +2 不改变奇偶 → 永远没有效果。
				// 入 clamp 表：+2 后钉回 threshold-1=1（就绪），让原版 TryModifyCardRewardOptions 每次战斗都补能力牌。
				propertyName = nameof(LastingCandy.CombatRewardsSeen); threshold = 2; return true;
			default:
				propertyName = string.Empty; threshold = 0; return false;
		}
	}

	/// <summary>
	/// 外部模组没有写死的 threshold 表：读取该遗物自己的 DynamicVars 数字，若本次 +2 让 DisplayAmount
	/// 从 &lt; t 跨到 &gt;= t，且 (displayBefore, displayAfter] 里只有一个候选值，就认为它是阈值。
	/// 回滚后只添到 t-1（同已知表的“停回生效前一格”）；不唯一则不猜，避免误伤。
	/// </summary>
	private static bool TryInferForeignCounterClamp(RelicModel relic, int displayBefore, int displayAfter, out int threshold)
	{
		threshold = 0;
		if (displayBefore < 0 || displayAfter <= displayBefore) return false;
		SortedSet<int> candidates = [];
		foreach (var pair in relic.DynamicVars)
		{
			int value = pair.Value.IntValue;
			if (value > 1 && value > displayBefore && value <= displayAfter)
			{
				candidates.Add(value);
			}
		}
		if (candidates.Count != 1) return false;
		threshold = candidates.Min;
		return true;
	}

	/// <summary>有明确硬上限的计数遗物：+2 后钉回 cap，不允许把满值计数顶出上限。</summary>
	private static bool TryGetCounterHardCap(RelicModel relic, out string propertyName, out int cap)
	{
		switch (relic)
		{
			case Girya girya:
				propertyName = nameof(Girya.TimesLifted); cap = Girya.maxLifts; return true;
			case WingedBoots boots:
				propertyName = nameof(WingedBoots.TimesUsed); cap = 3; return true;
			case MegaCrit.Sts2.Core.Models.Relics.Byrdpip byrdpip:
				propertyName = nameof(MegaCrit.Sts2.Core.Models.Relics.Byrdpip.SwoopsPlayed); cap = MegaCrit.Sts2.Core.Models.Relics.Byrdpip.playsToEvolve; return true;
			case SwordOfStone sword:
				propertyName = nameof(SwordOfStone.ElitesDefeated); cap = sword.DynamicVars["Elites"].IntValue; return true;
			default:
				propertyName = string.Empty; cap = 0; return false;
		}
	}

	private static int ReadIntCounter(RelicModel relic, string propertyName)
	{
		PropertyInfo? property = relic.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		return property?.GetValue(relic) is int value ? value : -1;
	}

	private static void WriteIntCounter(RelicModel relic, string propertyName, int value)
	{
		PropertyInfo? property = relic.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		property?.GetSetMethod(nonPublic: true)?.Invoke(relic, [value]);
	}

	internal static int BumpCounterState(RelicModel relic, int delta)
	{
		int changed = 0;
		// round136：BumpCounterState 只处理遗物自身声明的计数；此前无 DeclaredOnly 会把继承来的
		// CategorySortingId / EntrySortingId / StackCount / FloorAddedToDeck 也每回合 +2（FloorAddedToDeck 进联机 checksum）。
		FieldInfo[] intFields = relic.GetType()
			.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
			.Where(static field => field.FieldType == typeof(int))
			.ToArray();
		HashSet<FieldInfo> claimedFields = [];

		foreach (PropertyInfo property in relic.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
		{
			if (property.PropertyType != typeof(int)
				|| property.GetIndexParameters().Length > 0
				|| !property.CanRead
				|| !property.CanWrite)
			{
				continue;
			}

			try
			{
				MethodInfo? setter = property.GetSetMethod(nonPublic: true);
				if (setter == null || IsAuxiliaryCounterMember(relic, property.Name))
				{
					continue;
				}

				int value = (int)property.GetValue(relic)!;
				if ((long)value + delta > int.MaxValue)
				{
					// 防 int 溢出：到 int.MaxValue 后不再加。
					continue;
				}

				int[] beforeValues = intFields.Select(field => (int)(field.GetValue(relic) ?? 0)).ToArray();
				setter.Invoke(relic, [value + delta]);

				List<FieldInfo> touched = [];
				for (int fieldIndex = 0; fieldIndex < intFields.Length; fieldIndex++)
				{
					if ((int)(intFields[fieldIndex].GetValue(relic) ?? 0) != beforeValues[fieldIndex])
					{
						touched.Add(intFields[fieldIndex]);
					}
				}

				// 老版权限同名/不同名别名（如 HextechRunes 的 SavedStacks→_stacks、
				// GoldenSpatula 的 SavedBaseMaxHp + BaseMaxHp 同一字段）会重复 +2；若这次 setter
				// 碰到已经加过的字段，就撤销这次调用并跳过。
				if (touched.Any(claimedFields.Contains))
				{
					for (int fieldIndex = 0; fieldIndex < intFields.Length; fieldIndex++)
					{
						if ((int)(intFields[fieldIndex].GetValue(relic) ?? 0) != beforeValues[fieldIndex])
						{
							intFields[fieldIndex].SetValue(relic, beforeValues[fieldIndex]);
						}
					}
					continue;
				}

				// setter 因 clamp 恰好没改字段时（如已到上限），也要靠类型同名/后缀识别其底层字段，避免字段循环又加一次。
				foreach (FieldInfo field in intFields)
				{
					string bare = field.Name.TrimStart('_');
					if (bare.Length > 0
						&& (string.Equals(property.Name, bare, StringComparison.OrdinalIgnoreCase)
							|| property.Name.EndsWith(bare, StringComparison.OrdinalIgnoreCase)))
					{
						claimedFields.Add(field);
					}
				}

				foreach (FieldInfo field in touched)
				{
					claimedFields.Add(field);
				}
				changed++;
			}
			catch (Exception)
			{
				// 个别计数属性带校验/上限，不可写就跳过。
			}
		}

		foreach (FieldInfo field in intFields)
		{
			if (claimedFields.Contains(field) || field.IsInitOnly || field.IsLiteral || IsAuxiliaryCounterMember(relic, field.Name))
			{
				continue;
			}

			string fieldName = field.Name.TrimStart('_');
			if (fieldName.Contains("k__BackingField", StringComparison.Ordinal)
				|| fieldName.Contains("last", StringComparison.OrdinalIgnoreCase)
				|| fieldName.Contains("previous", StringComparison.OrdinalIgnoreCase)
				|| fieldName.Contains("round", StringComparison.OrdinalIgnoreCase))
			{
				// 非计数状态：上回合快照/上次回合号（Pocketwatch._cardsPlayedLastTurn、HextechRunes _lastProcRound 等）。
				continue;
			}

			try
			{
				int value = (int)(field.GetValue(relic) ?? 0);
				if ((long)value + delta > int.MaxValue)
				{
					continue;
				}
				field.SetValue(relic, value + delta);
				changed++;
			}
			catch (Exception)
			{
			}
		}

		if (changed > 0)
		{
			try
			{
				InvokeDisplayAmountChangedMethod?.Invoke(relic, null);
			}
			catch (Exception)
			{
			}
		}

		return changed;
	}

	/// <summary>
	/// 与阈值计数无关、不能当计数器 +2 的成员：JossPaper 的 EtherealCount 是回合末并入的暂存堆；
	/// SilverCrucible 的 TreasureRoomsEntered 是「去过宝箱房」判定；PaelsLegion 的 Cooldown 冷却（已整件跳过）。
	/// </summary>
	private static bool IsAuxiliaryCounterMember(RelicModel relic, string memberName)
	{
		return (relic is JossPaper && memberName is "EtherealCount" or "_etherealCount")
			|| (relic is SilverCrucible && memberName is "TreasureRoomsEntered" or "_treasureRoomsEntered")
			|| (relic is MegaCrit.Sts2.Core.Models.Relics.PaelsLegion && memberName is "Cooldown" or "_cooldown");
	}

	private static Dictionary<FieldInfo, int> CaptureIntFields(RelicModel relic)
	{
		Dictionary<FieldInfo, int> snapshot = [];
		foreach (FieldInfo field in relic.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
		{
			if (field.FieldType == typeof(int) && !field.IsLiteral)
			{
				snapshot[field] = (int)(field.GetValue(relic) ?? 0);
			}
		}
		return snapshot;
	}

	private static void RestoreIntFields(RelicModel relic, Dictionary<FieldInfo, int> snapshot)
	{
		foreach ((FieldInfo field, int value) in snapshot)
		{
			try
			{
				field.SetValue(relic, value);
			}
			catch (Exception)
			{
			}
		}
	}

	private static int ReadDisplayAmountSafe(RelicModel relic)
	{
		try
		{
			return relic.DisplayAmount;
		}
		catch (Exception)
		{
			return int.MinValue;
		}
	}

}
