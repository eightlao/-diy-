namespace HextechRunesrzdiy220;

/// <summary>「恶灵咆哮」（亡灵契约师）：你的牌被消耗时，再打出一次。</summary>
public sealed class RzdiyHex130Rune : PackHexRune
{
	// 正在因本海克斯再次打出的牌。它打出后又被消耗时不再触发，否则会无限循环。
	private HashSet<CardModel> _replaying = [];

	protected override void AfterCloned()
	{
		base.AfterCloned();
		_replaying = [];
	}

	public override async Task AfterCardExhausted(PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal)
	{
		if (card.Owner != Owner
			|| Owner.Creature.IsDead
			|| CombatManager.Instance.IsOverOrEnding
			|| !_replaying.Add(card))
		{
			return;
		}

		try
		{
			// 优先沿用原来的目标；目标已死亡时由自动打出重新选择。
			Creature? target = card.CurrentTarget is { IsDead: false } currentTarget ? currentTarget : null;
			Flash();
			await CardCmd.AutoPlay(choiceContext, card, target, skipCardPileVisuals: true);
		}
		finally
		{
			_replaying.Remove(card);
		}
	}
}
