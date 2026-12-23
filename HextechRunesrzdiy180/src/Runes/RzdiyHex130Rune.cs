namespace HextechRunesrzdiy180;

/// <summary>你的所有牌在被消耗时会再打出一次</summary>
public sealed partial class RzdiyHex130Rune : RzdiyHexBatchRune
{
	// 记录正在因本海克斯而重打的牌，防止它再次被消耗后无限递归；外层结束后移除，下一次独立消耗仍可触发。
	private readonly HashSet<CardModel> _replayingCards = new(ReferenceEqualityComparer.Instance);

	protected override bool IsRoleAllowed(Player player) => IsNecrobinderPlayer(player);

	public override async Task AfterCardExhausted(PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal)
	{
		if (card.Owner != Owner
			|| Owner.Creature.IsDead
			|| CombatManager.Instance.IsOverOrEnding
			|| Owner.Creature.CombatState == null
			|| !_replayingCards.Add(card))
		{
			return;
		}

		try
		{
			// 原版卡牌在消耗后仍保留 CurrentTarget；若已死亡则交给 AutoPlay 重新随机选目标。
			Creature? target = card.CurrentTarget is { IsDead: false } currentTarget ? currentTarget : null;
			Flash();
			await CardCmd.AutoPlay(choiceContext, card, target, AutoPlayType.Default, skipXCapture: false, skipCardPileVisuals: true);
		}
		finally
		{
			_replayingCards.Remove(card);
		}
	}
}
