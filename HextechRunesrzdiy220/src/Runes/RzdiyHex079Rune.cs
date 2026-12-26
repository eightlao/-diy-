using MegaCrit.Sts2.Core.CardSelection;

namespace HextechRunesrzdiy220;

/// <summary>「化作尘泥」（通用）：在休息处锻造后，可以额外升级 1 张牌。</summary>
public sealed class RzdiyHex079Rune : PackHexRune
{
	public override async Task AfterRestSiteSmith(Player player)
	{
		if (player != Owner || Owner.Creature.IsDead)
		{
			return;
		}

		CardSelectorPrefs prefs = new(CardSelectorPrefs.UpgradeSelectionPrompt, 1)
		{
			Cancelable = true,
			RequireManualConfirmation = true
		};
		foreach (CardModel card in await CardSelectCmd.FromDeckForUpgrade(Owner, prefs))
		{
			Flash();
			CardCmd.Upgrade(card);
		}
	}
}
