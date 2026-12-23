using MegaCrit.Sts2.Core.CardSelection;

namespace HextechRunesrzdiy180;

/// <summary>当你在休息处锻造卡牌时，可以额外升级一张卡牌</summary>
public sealed partial class RzdiyHex079Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	private bool _selectingExtraUpgrade;

	public override async Task AfterRestSiteSmith(Player player)
	{
		if (player != Owner || Owner.Creature.IsDead || _selectingExtraUpgrade)
		{
			return;
		}

		_selectingExtraUpgrade = true;
		try
		{
			CardSelectorPrefs prefs = new(CardSelectorPrefs.UpgradeSelectionPrompt, 1)
			{
				Cancelable = true,
				RequireManualConfirmation = true
			};
			IEnumerable<CardModel> selected = await CardSelectCmd.FromDeckForUpgrade(Owner, prefs);
			foreach (CardModel card in selected)
			{
				Flash();
				CardCmd.Upgrade(card);
			}
		}
		finally
		{
			_selectingExtraUpgrade = false;
		}
	}
}
