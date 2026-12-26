namespace HextechRunesrzdiy220;

/// <summary>「灰电平衡」（故障机器人）：每生成或抽到 2 张状态牌，获得 1 点能量。</summary>
public sealed class RzdiyHex031Rune : PackHexRune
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

	public override Task BeforeCombatStart()
	{
		_statusCardsCounted = 0;
		return Task.CompletedTask;
	}

	public override async Task AfterCardDrawn(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
	{
		await CountIfStatusAsync(card);
	}

	// 敌人塞给玩家的状态牌没有生成者，不算玩家生成的。
	public override async Task AfterCardGeneratedForCombat(CardModel card, Player? creator)
	{
		if (creator == Owner)
		{
			await CountIfStatusAsync(card);
		}
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_statusCardsCounted = 0;
		return Task.CompletedTask;
	}

	private async Task CountIfStatusAsync(CardModel card)
	{
		if (card.Owner != Owner || card.Type != CardType.Status || Owner.Creature.IsDead)
		{
			return;
		}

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
