namespace HextechRunesrzdiy220;

/// <summary>「升级：痛殴」（战士）：拾起时获得一张痛殴（由原版升级选择界面的 footer 小字说明）；你的痛殴打出后回到抽牌堆顶。</summary>
public sealed class ThrashUpgradeRune : CardUpgradeRuneBase<Thrash>
{
	protected override bool IsAvailableForCharacter(Player player) => PackHexRune.IsCharacterAllowed(GetType(), player);

	public override async Task AfterObtained()
	{
		await base.AfterObtained();
		Flash();
	}

	// 此时牌还在打出区，原版要等这个 Hook 返回后才归堆，并且只处理仍在打出区的牌，所以先移走就不会再进弃牌堆。
	public override async Task AfterCardPlayedLate(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.Card is not Thrash thrash
			|| thrash.Owner != Owner
			|| thrash.Pile?.Type != PileType.Play
			|| Owner.Creature.IsDead)
		{
			return;
		}

		Flash();
		await CardPileCmd.Add(thrash, PileType.Draw, CardPilePosition.Top, this);
	}
}