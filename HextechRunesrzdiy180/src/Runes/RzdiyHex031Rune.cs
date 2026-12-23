namespace HextechRunesrzdiy180;

/// <summary>每生成或抽到两张状态牌，生成一点能量</summary>
public sealed partial class RzdiyHex031Rune : RzdiyHexBatchRune
{
	private const int StatusCardsPerEnergy = 2;
	private const decimal EnergyPayoff = 1m;

	private int _statusCardsCounted;

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int SavedStatusCardsCounted
	{
		get => _statusCardsCounted;
		set => _statusCardsCounted = Math.Max(0, value);
	}

	protected override bool IsRoleAllowed(Player player) => IsDefectPlayer(player);

	public override Task BeforeCombatStart()
	{
		_statusCardsCounted = 0;
		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_statusCardsCounted = 0;
		return Task.CompletedTask;
	}

	public override async Task AfterCardDrawn(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
	{
		if (card.Owner != Owner || card.Type != CardType.Status || Owner.Creature.IsDead)
		{
			return;
		}

		await CountStatusCardAsync();
	}

	public override async Task AfterCardGeneratedForCombat(CardModel card, Player? creator)
	{
		if (creator != Owner || card.Owner != Owner || card.Type != CardType.Status || Owner.Creature.IsDead)
		{
			return;
		}

		await CountStatusCardAsync();
	}

	private async Task CountStatusCardAsync()
	{
		_statusCardsCounted++;
		if (_statusCardsCounted < StatusCardsPerEnergy)
		{
			return;
		}

		_statusCardsCounted -= StatusCardsPerEnergy;
		Flash();
		await PlayerCmd.GainEnergy(EnergyPayoff, Owner);
	}
}
