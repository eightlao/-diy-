namespace HextechRunesrzdiy180;

/// <summary>「同协共振」（通用，联机）：你的牌组获得一张牌时，每名存活队友也获得一张同样的牌。</summary>
/// <remarks>各端都会执行获得牌的同一段命令，因此直接按相同次序各自复制，不需要额外广播。</remarks>
public sealed class HarmonicResonanceRune : PackHexRune, IMultiplayerOnlyHex
{
	// 队友因此获得的牌不再触发任何人的同协共振。
	private static readonly HextechScopedDepthGuard Sharing = new();

	public override async Task AfterCardChangedPiles(CardModel card, PileType oldPileType, AbstractModel? clonedBy)
	{
		if (Sharing.IsActive
			|| oldPileType != PileType.None
			|| card.Pile?.Type != PileType.Deck
			|| card.Owner != Owner
			|| Owner.Creature.IsDead
			|| AutoPlay.GetOtherAlivePlayers(Owner) is not { Count: > 0 } teammates)
		{
			return;
		}

		await Sharing.RunAsync(async () =>
		{
			Flash();
			foreach (Player teammate in teammates.Where(static teammate => teammate.Creature.IsAlive))
			{
				// 注明复制来源，宾邦这类复制“新获得的牌”的遗物才不会再复制一次。
				CardModel copy = Owner.RunState.CloneCard(card);
				await CardPileCmd.GiveToAnotherPlayer(copy, teammate, PileType.Deck, CardPilePosition.Bottom, clonedBy: this);
			}
		});
	}
}
