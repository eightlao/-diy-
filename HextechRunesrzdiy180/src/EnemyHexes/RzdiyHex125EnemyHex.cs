using MegaCrit.Sts2.Core.Hooks;

namespace HextechRunesrzdiy180;

public sealed class RzdiyHex125EnemyRune : EnemyHexDisplayRelic
{
	protected override string IconFileName => "forgottenSoulRune.png";
}

/// <summary>敌方「痛苦永存」：玩家的诅咒和状态牌被消耗后回到手牌；牌组中的诅咒获得永恒（见 <see cref="EternalCurses"/>）。</summary>
/// <remarks>消耗照常发生，所以由消耗触发的效果仍会触发；等全部消耗钩子跑完再把牌放回，避免与其中移动这张牌的效果冲突。</remarks>
public sealed class RzdiyHex125EnemyPower : EnemyHexPower
{
	[HarmonyPatch(typeof(Hook), nameof(Hook.AfterCardExhausted), typeof(ICombatState), typeof(PlayerChoiceContext), typeof(CardModel), typeof(bool))]
	[PackPatch("enemy-hex.rzdiy-125.return-exhausted", "敌方海克斯：痛苦永存")]
	private static class ReturnExhaustedCardPatch
	{
		[HarmonyPostfix]
		private static void Postfix(CardModel card, ref Task __result)
		{
			if (IsAffected(card))
			{
				__result = ReturnToHandAfterAsync(__result, card);
			}
		}

		private static async Task ReturnToHandAfterAsync(Task original, CardModel card)
		{
			await original;
			if (IsAffected(card) && card.Pile is { } pile && pile.Type != PileType.Hand)
			{
				await CardPileCmd.Add(card, PileType.Hand);
			}
		}

		private static bool IsAffected(CardModel card)
		{
			return card.Type is CardType.Status or CardType.Curse
				&& card.Owner?.Creature.CombatState is { } combatState
				&& EnemyHexState.IsActive<RzdiyHex125EnemyRune>(combatState.RunState);
		}
	}
}
