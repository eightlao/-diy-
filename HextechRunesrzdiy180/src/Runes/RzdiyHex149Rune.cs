using MegaCrit.Sts2.Core.Entities.FoolArrows;

namespace HextechRunesrzdiy180;

/// <summary>所有消耗[箭矢]的牌不再需要箭矢，手中有几张箭矢的话会额外造成几次等额伤害。</summary>
public sealed partial class RzdiyHex149Rune : RzdiyHexBatchRune
{
	private CardModel? _bonusArrowCard;
	private int _bonusArrowCount;
	private bool _hitCountBonusApplied;

	protected override bool IsRoleAllowed(Player player) => IsFoolPlayer(player);

	public override Task BeforeCardPlayed(CardPlay cardPlay)
	{
		if (cardPlay.Card.Owner == Owner && cardPlay.Card.Tags.Contains(CardTag.Shoot))
		{
			_bonusArrowCard = cardPlay.Card;
			_bonusArrowCount = ArrowCmd.GetAvailableArrowCount(Owner);
			_hitCountBonusApplied = false;
		}

		return Task.CompletedTask;
	}

	public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (ReferenceEquals(cardPlay.Card, _bonusArrowCard))
		{
			_bonusArrowCard = null;
			_bonusArrowCount = 0;
			_hitCountBonusApplied = false;
		}

		return Task.CompletedTask;
	}

	// “额外造成几次等额伤害”：常规 Shoot 牌走原版 AttackCommand 的命中次数 Hook，追加等同于可用箭矢数的等额命中。
	public override int ModifyAttackHitCount(AttackCommand attack, int hitCount)
	{
		if (_bonusArrowCount <= 0
			|| !attack.DamageProps.HasFlag(ValueProp.FromArrow)
			|| attack.ModelSource is not CardModel card
			|| card.Owner != Owner
			|| !ReferenceEquals(card, _bonusArrowCard))
		{
			return hitCount;
		}

		_hitCountBonusApplied = true;
		return hitCount + _bonusArrowCount;
	}

	public override decimal ModifyDamageAdditiveCompat(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		if (amount <= 0m
			|| _bonusArrowCount <= 0
			|| _hitCountBonusApplied
			|| cardSource == null
			|| !ReferenceEquals(cardSource, _bonusArrowCard)
			|| !props.HasFlag(ValueProp.FromArrow))
		{
			return 0m;
		}

		// 直伤路径（如 RainShot 不走 AttackCommand）：同样按可用箭矢数追加等额伤害；
		// 常规 Shoot 牌已由 ModifyAttackHitCount 增加命中次数，这里不再重复。
		// 每命中一次都按等额数值追加（乘区由伤害管线统一结算）。
		return amount * _bonusArrowCount;
	}

	// 没有可用箭矢时，借出原版同形的 ArrowSlot 走完整条射击/扎穿流程，但该槽不进入玩家箭矢列表：
	// 既不消耗箭矢，也不会让玩家平白多出永久箭矢槽（不再需要箭矢）。
	[HarmonyPatch(typeof(ArrowCmd), nameof(ArrowCmd.TryShootArrow), typeof(Player), typeof(PlayerChoiceContext), typeof(CardModel))]
	[PackPatch("rune.rzdiy149.arrow-supply", "无限", Hexes = [typeof(RzdiyHex149Rune)])]
	private static class ArrowSupplyPatch
	{
		[HarmonyPrefix]
		private static bool Prefix(Player player, PlayerChoiceContext context, CardModel? source, ref Task<ArrowSlot?> __result)
		{
			if (player.GetRelic<RzdiyHex149Rune>() == null || ArrowCmd.GetAvailableArrowCount(player) > 0)
			{
				return true;
			}

			__result = ShootWithVirtualArrowAsync(player, context, source);
			return false;
		}

		private static async Task<ArrowSlot?> ShootWithVirtualArrowAsync(Player player, PlayerChoiceContext context, CardModel? source)
		{
			HextechCombatState? combatState = player.Creature.CombatState;
			if (combatState == null)
			{
				return null;
			}

			ArrowSlot arrow = new(player) { Status = ArrowStatus.Away };
			CombatManager.Instance.History.ArrowShot(combatState, arrow);
			await MegaCrit.Sts2.Core.Hooks.Hook.AfterArrowShot(combatState, player, arrow, context, source);
			return arrow;
		}
	}
}
