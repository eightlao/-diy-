using MegaCrit.Sts2.Core.Models.Relics;
using Byrdpip = MegaCrit.Sts2.Core.Models.Relics.Byrdpip;
using Wuppy = MegaCrit.Sts2.Core.Models.Relics.Wuppy;

namespace HextechRunesrzdiy180;

// 原版计数遗物。原版都在“加 1 之后刚好数满”的那一刻触发效果，直接加 2 会越过那一刻，
// 所以数满时由这里补发原版效果，并把计数写成原版触发之后的样子。
public sealed partial class RzdiyHex094Rune
{
	private bool HasPenNibUpgrade => Owner.GetRelic<RzdiyHex148Rune>() != null;

	/// <summary>推进每件遗物的计数，返回是否有遗物被推进。</summary>
	private async Task<bool> AdvanceCountersAsync(PlayerChoiceContext choiceContext, IEnumerable<RelicModel> relics)
	{
		bool advanced = false;
		DeferredEffects deferred = new();
		foreach (RelicModel relic in relics)
		{
			advanced |= await AdvanceCounterAsync(choiceContext, relic, deferred);
		}

		if (Owner.Creature.IsAlive)
		{
			await ApplyDeferredEffectsAsync(choiceContext, deferred);
		}

		return advanced;
	}

	private async Task<bool> AdvanceCounterAsync(PlayerChoiceContext choiceContext, RelicModel relic, DeferredEffects deferred)
	{
		switch (relic)
		{
			case Wuppy wuppy:
				wuppy.CurrentHp = Math.Min(wuppy.CurrentHp + CounterBonus, Wuppy.strongHp);
				wuppy.MaxHp = Math.Min(wuppy.MaxHp + CounterBonus, Wuppy.strongHp);
				return true;
			case Pocketwatch when VanillaMembers.PocketwatchCardsPlayed is { } cardsPlayed:
				// 怀表的计数是没有属性包装的字段。上回合的出牌数是另一个字段，决定本回合抽牌，不能动。
				cardsPlayed.SetValue(relic, (int)cardsPlayed.GetValue(relic)! + CounterBonus);
				VanillaMembers.RefreshRelicCounter?.Invoke(relic, null);
				return true;
		}

		if (!VanillaMembers.RelicCounters.TryGetValue(relic.GetType(), out PropertyInfo? counter))
		{
			return AdvanceModdedCounter(relic);
		}

		int before = (int)counter.GetValue(relic)!;
		int after = before + CounterBonus;
		if (after > GetUseLimit(relic))
		{
			return false;
		}

		int threshold = GetThreshold(relic);
		if (threshold <= 1 || before % threshold + CounterBonus < threshold)
		{
			counter.SetValue(relic, Math.Min(after, GetCap(relic)));
			return true;
		}

		counter.SetValue(relic, GetCountAfterTrigger(relic, after, threshold));
		await TriggerAsync(choiceContext, relic, deferred);
		return true;
	}

	/// <summary>数到这个数就触发一次效果；0 表示没有这种阈值。</summary>
	/// <remarks>星系尘埃不在此列：它在花费辉星时按累计数一次结清，加 2 不会漏掉触发。</remarks>
	private static int GetThreshold(RelicModel relic)
	{
		return relic switch
		{
			Nunchaku or IronClub or BookOfFiveRings or TuningFork or BrilliantScarf
				or Kunai or Shuriken or Kusarigama or OrnamentalFan or LetterOpener => relic.DynamicVars.Cards.IntValue,
			HappyFlower or FakeHappyFlower or Pendulum or PollinousCore => relic.DynamicVars["Turns"].IntValue,
			FishingRod or ToyBox => relic.DynamicVars["Combats"].IntValue,
			JossPaper => relic.DynamicVars["ExhaustAmount"].IntValue,
			Metronome => relic.DynamicVars["OrbCount"].IntValue,
			PaelsWing => relic.DynamicVars["Sacrifices"].IntValue,
			SwordOfStone => relic.DynamicVars["Elites"].IntValue,
			PenNib => 10,
			LastingCandy => 2,
			_ => 0
		};
	}

	/// <summary>数满之后不再增长的计数。超出上限会让羽翼之靴的剩余次数显示成负数。</summary>
	private static int GetCap(RelicModel relic)
	{
		return relic switch
		{
			Byrdpip => Byrdpip.playsToEvolve,
			Girya => Girya.maxLifts,
			WingedBoots => 3,
			_ => int.MaxValue
		};
	}

	/// <summary>数满就报废或兑换的遗物。剩余次数不足 2 时整次不加，留给原版自己走完最后一步。</summary>
	private static int GetUseLimit(RelicModel relic)
	{
		return relic switch
		{
			SilverCrucible => relic.DynamicVars.Cards.IntValue,
			WongosMysteryTicket => WongosMysteryTicket.combatsToActivate,
			_ => int.MaxValue
		};
	}

	private int GetCountAfterTrigger(RelicModel relic, int after, int threshold)
	{
		return relic switch
		{
			// 效果不能在回合开始时补发：艳丽围巾让第 6 张牌免费，佩尔之翼要等玩家献祭奖励。停在数满前一格，由原版触发。
			BrilliantScarf or PaelsWing => threshold - 1,
			// 「升级：钢笔尖」把 9 当作“下一次攻击双倍”的就绪状态。
			PenNib when HasPenNibUpgrade => threshold - 1,
			// 只看奇偶，奇数表示下一场战斗的奖励多一张能力牌。
			LastingCandy => after | 1,
			// 节拍器每场战斗只触发一次，停在数满的值才不会再数一轮。
			Metronome => threshold,
			// 玩具盒按总场数判断是否用完，写余数会让它永远用不完。
			ToyBox => Math.Min(after, threshold * relic.DynamicVars["Relics"].IntValue),
			SwordOfStone => after,
			_ => after % threshold
		};
	}

	/// <summary>补发原版数满时的效果，数值和随机来源与各遗物自己的触发代码一致。</summary>
	private async Task TriggerAsync(PlayerChoiceContext choiceContext, RelicModel relic, DeferredEffects deferred)
	{
		Creature self = Owner.Creature;
		DynamicVarSet vars = relic.DynamicVars;
		switch (relic)
		{
			case Nunchaku or HappyFlower or FakeHappyFlower:
				await PlayerCmd.GainEnergy(vars.Energy.BaseValue, Owner);
				break;
			case IronClub or JossPaper:
				await CardPileCmd.Draw(choiceContext, 1m, Owner);
				break;
			case Pendulum or PollinousCore:
				await CardPileCmd.Draw(choiceContext, vars.Cards.BaseValue, Owner);
				break;
			case TuningFork or OrnamentalFan:
				await CreatureCmd.GainBlock(self, vars.Block, null);
				break;
			case Kunai:
				await PowerCmd.Apply<DexterityPower>(choiceContext, self, vars.Dexterity.BaseValue, self, null);
				break;
			case Shuriken:
				await PowerCmd.Apply<StrengthPower>(choiceContext, self, vars.Strength.BaseValue, self, null);
				break;
			case Kusarigama:
				if (Owner.RunState.Rng.CombatTargets.NextItem(self.CombatState!.HittableEnemies) is { } target)
				{
					await CreatureCmd.Damage(choiceContext, target, vars.Damage, self);
				}

				break;
			case Metronome or LetterOpener:
				await CreatureCmd.Damage(choiceContext, self.CombatState!.HittableEnemies, vars.Damage, self);
				break;
			case FishingRod:
				if (Owner.PlayerRng.NonCombatGeneration.NextItem(Owner.Deck.Cards.Where(static card => card.IsUpgradable)) is { } card)
				{
					CardCmd.Upgrade(card);
				}

				break;
			case ToyBox:
				if (Owner.Relics.FirstOrDefault(static owned => owned.IsWax && !owned.IsMelted) is { } wax)
				{
					await RelicCmd.Melt(wax);
				}

				break;
			case SwordOfStone:
				await RelicCmd.Replace(relic, ModelDb.Relic<SwordOfJade>().ToMutable());
				break;
			case BookOfFiveRings:
				deferred.Heal += vars.Heal.BaseValue;
				break;
			case PenNib when !HasPenNibUpgrade:
				deferred.PenNibReady = true;
				break;
			case LastingCandy:
				deferred.LastingCandyReady = true;
				// 吃不完的糖的计数属性不会刷新图标。
				VanillaMembers.RefreshRelicCounter?.Invoke(relic, null);
				break;
		}
	}

	private async Task ApplyDeferredEffectsAsync(PlayerChoiceContext choiceContext, DeferredEffects deferred)
	{
		Creature self = Owner.Creature;
		if (deferred.Heal > 0m)
		{
			await CreatureCmd.Heal(self, deferred.Heal);
		}

		if (deferred.PenNibReady)
		{
			// 原版只在打出攻击牌的那一刻记下要翻倍的牌，这里没有牌可记，改用能力让下一次攻击翻倍。
			await PowerCmd.Apply<RzdiyPenNibPower>(choiceContext, self, 1m, self, null);
		}

		if (deferred.LastingCandyReady && self.GetPower<RzdiyLastingCandyPower>() == null)
		{
			// 只用来提示，多出来的能力牌仍由遗物自己加进奖励。
			await PowerCmd.Apply<RzdiyLastingCandyPower>(choiceContext, self, 1m, self, null);
		}
	}

	/// <summary>等全部遗物推进完再结算的效果，免得治疗和能力插进其他遗物的触发之间。</summary>
	private sealed class DeferredEffects
	{
		internal decimal Heal;
		internal bool PenNibReady;
		internal bool LastingCandyReady;
	}
}
