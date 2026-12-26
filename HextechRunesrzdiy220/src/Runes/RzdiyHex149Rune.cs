using MegaCrit.Sts2.Core.Entities.FoolArrows;
using MegaCrit.Sts2.Core.Hooks;

namespace HextechRunesrzdiy220;

/// <summary>「无限」（愚者）：需要箭矢的牌没有箭矢也能射出；打出时每有一根可用箭矢，额外造成一次等额伤害。</summary>
public sealed class RzdiyHex149Rune : PackHexRune
{
	private CardModel? _bonusArrowCard;
	private int _bonusArrowCount;
	private bool _hitCountIncreased;

	public override Task BeforeCardPlayed(CardPlay cardPlay)
	{
		if (cardPlay.Card.Owner == Owner && cardPlay.Card.Tags.Contains(CardTag.Shoot))
		{
			_bonusArrowCard = cardPlay.Card;
			_bonusArrowCount = ArrowCmd.GetAvailableArrowCount(Owner);
			_hitCountIncreased = false;
		}

		return Task.CompletedTask;
	}

	// 原版在同一次攻击里先调用这里，再查询一次命中次数。
	public override Task BeforeAttack(AttackCommand attack)
	{
		if (IsBonusAttack(attack))
		{
			_hitCountIncreased = true;
		}

		return Task.CompletedTask;
	}

	public override int ModifyAttackHitCount(AttackCommand attack, int hitCount)
	{
		return IsBonusAttack(attack) ? hitCount + _bonusArrowCount : hitCount;
	}

	// 散雨射击等牌直接造成箭矢伤害，没有命中次数可加，改为按箭矢数追加等额伤害。
	public override decimal ModifyDamageAdditiveCompat(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		return amount > 0m
			&& _bonusArrowCount > 0
			&& !_hitCountIncreased
			&& cardSource != null
			&& cardSource == _bonusArrowCard
			&& props.HasFlag(ValueProp.FromArrow)
				? amount * _bonusArrowCount
				: 0m;
	}

	public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.Card == _bonusArrowCard)
		{
			_bonusArrowCard = null;
			_bonusArrowCount = 0;
			_hitCountIncreased = false;
		}

		return Task.CompletedTask;
	}

	private bool IsBonusAttack(AttackCommand attack)
	{
		return _bonusArrowCount > 0
			&& attack.DamageProps.HasFlag(ValueProp.FromArrow)
			&& attack.ModelSource is CardModel card
			&& card == _bonusArrowCard;
	}

	/// <summary>没有可用箭矢时，用一根不属于玩家的箭矢走完射击和扎穿流程。</summary>
	/// <remarks>
	/// 只能跳过原方法：它没有箭矢时返回 null 并已触发一次 AfterArrowShot，用后缀补箭会让这个 Hook 触发两次；
	/// 把箭矢加进玩家的箭矢列表则会多出一个永久箭矢槽。
	/// </remarks>
	[HarmonyPatch(typeof(ArrowCmd), nameof(ArrowCmd.TryShootArrow), typeof(Player), typeof(PlayerChoiceContext), typeof(CardModel))]
	[PackPatch("rune.rzdiy-149.arrow-supply", "无限", Hexes = [typeof(RzdiyHex149Rune)], CopiesVanillaLogic = true)]
	private static class ArrowSupplyPatch
	{
		[HarmonyPrefix]
		[HarmonyPriority(Priority.Low)]
		private static bool Prefix(Player player, PlayerChoiceContext context, CardModel? source, ref Task<ArrowSlot?> __result)
		{
			if (player.Creature.CombatState is not { } combatState
				|| ArrowCmd.GetAvailableArrowCount(player) > 0
				|| player.GetRelic<RzdiyHex149Rune>() == null)
			{
				return true;
			}

			__result = ShootTemporaryArrowAsync(combatState, player, context, source);
			return false;
		}

		private static async Task<ArrowSlot?> ShootTemporaryArrowAsync(HextechCombatState combatState, Player player, PlayerChoiceContext context, CardModel? source)
		{
			ArrowSlot arrow = new(player) { Status = ArrowStatus.Away };
			CombatManager.Instance.History.ArrowShot(combatState, arrow);
			await Hook.AfterArrowShot(combatState, player, arrow, context, source);
			return arrow;
		}
	}
}
