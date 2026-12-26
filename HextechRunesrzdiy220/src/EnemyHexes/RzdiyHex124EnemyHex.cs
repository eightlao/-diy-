namespace HextechRunesrzdiy220;

public sealed class RzdiyHex124EnemyRune : EnemyHexDisplayRelic
{
	protected override string IconFileName => "corruptedBranchRune.png";
}

/// <summary>敌方「祸不单行」：玩家生成、获得或抽到一张状态牌时，把 1/1/2 张随机状态牌放入该玩家的弃牌堆。</summary>
public sealed class RzdiyHex124EnemyPower : EnemyHexPower
{
	private static readonly Func<ICombatState, Player, CardModel>[] StatusCards =
	[
		static (combat, player) => combat.CreateCard<Burn>(player),
		static (combat, player) => combat.CreateCard<Dazed>(player),
		static (combat, player) => combat.CreateCard<Slimed>(player),
		static (combat, player) => combat.CreateCard<Wound>(player),
		static (combat, player) => combat.CreateCard<MegaCrit.Sts2.Core.Models.Cards.Void>(player)
	];

	// 本效果放入的状态牌不再触发本效果。
	private static readonly HextechScopedDepthGuard GeneratingGuard = new();

	private int _triggerOrdinal;

	public override Task AfterCardGeneratedForCombat(CardModel card, Player? creator)
	{
		return AddStatusCards(card, "generated");
	}

	public override Task AfterCardDrawn(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
	{
		return AddStatusCards(card, "drawn");
	}

	public override Task AfterCardChangedPiles(CardModel card, PileType oldPileType, AbstractModel? clonedBy)
	{
		// 抽牌和生成各有自己的钩子；这里只处理从弃牌堆、消耗堆等处回到手牌。
		return card.Pile?.Type == PileType.Hand && oldPileType is not (PileType.Draw or PileType.Hand or PileType.None)
			? AddStatusCards(card, "gained")
			: Task.CompletedTask;
	}

	private async Task AddStatusCards(CardModel card, string source)
	{
		if (card.Type != CardType.Status
			|| GeneratingGuard.IsActive
			|| card.Owner is not { Creature.IsDead: false } player
			|| Owner.CombatState is not { } combatState
			|| player.Creature.CombatState != combatState
			|| !EnemyHexRules.IsLeadInstance(this))
		{
			return;
		}

		await GeneratingGuard.RunAsync(async () =>
		{
			for (int i = 0; i < Amount; i++)
			{
				int index = HextechStableRandom.Index(
					(RunState)player.RunState,
					StatusCards.Length,
					"rzdiy-enemy-124-status",
					HextechStableRandom.PlayerKey(player),
					combatState.RoundNumber.ToString(),
					_triggerOrdinal.ToString(),
					source);
				_triggerOrdinal++;
				await HextechCardGeneration.AddGeneratedCardToCombat(
					StatusCards[index](combatState, player),
					PileType.Discard,
					addedByPlayer: false,
					previewNonHandAdds: false);
			}
		});
	}
}
