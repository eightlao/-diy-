using MegaCrit.Sts2.Core.Saves;

namespace HextechRunesrzdiy180;

/// <summary>幸运方块合成：同时持有古怪的武器匣/破背包/旧机箱时，消耗三者并获得幸运方块（原版面包三明治式）。</summary>
internal static class RzdiyHex040AssemblyHelper
{
	public static async Task TryAssemble(Player player)
	{
		if (player.GetRelic<RzdiyHex040Rune>() != null)
		{
			return;
		}

		RzdiyHex037Rune? weapon = player.GetRelic<RzdiyHex037Rune>();
		RzdiyHex038Rune? bag = player.GetRelic<RzdiyHex038Rune>();
		RzdiyHex039Rune? caseBox = player.GetRelic<RzdiyHex039Rune>();
		if (weapon == null || bag == null || caseBox == null)
		{
			return;
		}

		foreach (RelicModel rune in new RelicModel[] { weapon, bag, caseBox })
		{
			await RelicCmd.Remove(rune);
		}

		RelicModel luckyBlock = ModelDb.GetById<RelicModel>(ModelDb.GetId<RzdiyHex040Rune>()).ToMutable();
		SaveManager.Instance.MarkRelicAsSeen(luckyBlock);
		await RelicCmd.Obtain(luckyBlock, player);
	}
}

/// <summary>每当你生成牌时，将其升级，并随机获得一张地狱之刃+或声东击西+或白噪声+至你的牌库(它有可能出现在你的手牌、抽牌堆、或弃牌堆!)</summary>
public sealed partial class RzdiyHex040Rune : RzdiyHexBatchRune
{
	// AsyncLocal 重入闸：只抑制本次 async 生成链（await 出来的后续生成）内的再次触发；独立并发生成不互相抑制。
	private static readonly HextechScopedDepthGuard BonusGenerationGuard = new();
	private int _generationOrdinal;

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int SavedGenerationOrdinal
	{
		get => _generationOrdinal;
		set => _generationOrdinal = Math.Max(0, value);
	}

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<InfernalBlade>(upgrade: true),
		HoverTipFactory.FromCard<Distraction>(upgrade: true),
		HoverTipFactory.FromCard<WhiteNoise>(upgrade: true)
	];

	protected override bool IsRoleAllowed(Player player) => true;

	public override Task BeforeCombatStart()
	{
		_generationOrdinal = 0;
		return Task.CompletedTask;
	}

	public override async Task AfterCardGeneratedForCombat(CardModel card, Player? creator)
	{
		// AfterCardGeneratedForCombat 也会在「敌方给你塞状态牌」时触发（creator == null）；
		// 官方语义 creator == Owner 才是你生成牌（同版 ArsenalPower/AllIsWellPower 等都以 creator == Owner 为条件）。
		// 不能放行 null，否则敌方塞状态牌时 040 也升级它并把「生成牌」的奖励送给你，甚至和 124 祸不单行互相触发。
		if (BonusGenerationGuard.IsActive
			|| card.Owner != Owner
			|| creator != Owner
			|| Owner.Creature.IsDead
			|| Owner.Creature.CombatState is not HextechCombatState combatState)
		{
			return;
		}

		await BonusGenerationGuard.RunAsync(async () =>
		{
			if (card.IsUpgradable && card.CurrentUpgradeLevel < card.MaxUpgradeLevel)
			{
				RzdiyHexBatch024046Helper.UpgradeToMax(card);
			}

			int ordinal = _generationOrdinal++;
			RunState runState = (RunState)Owner.RunState;
			int cardChoice = HextechStableRandom.Index(
				runState,
				3,
				"rzdiy040-bonus-card",
				HextechStableRandom.PlayerKey(Owner),
				combatState.RoundNumber.ToString(),
				ordinal.ToString(),
				card.Id.Entry);
			CardModel bonus = cardChoice switch
			{
				0 => RzdiyHexBatch024046Helper.CreateMaxUpgradedCardForCombat<InfernalBlade>(Owner),
				1 => RzdiyHexBatch024046Helper.CreateMaxUpgradedCardForCombat<Distraction>(Owner),
				_ => RzdiyHexBatch024046Helper.CreateMaxUpgradedCardForCombat<WhiteNoise>(Owner)
			};
			int pileChoice = HextechStableRandom.Index(
				runState,
				3,
				"rzdiy040-bonus-pile",
				HextechStableRandom.PlayerKey(Owner),
				combatState.RoundNumber.ToString(),
				ordinal.ToString(),
				card.Id.Entry);
			PileType pileType = pileChoice switch
			{
				0 => PileType.Hand,
				1 => PileType.Draw,
				_ => PileType.Discard
			};
			Flash();
			await HextechCardGeneration.AddGeneratedCardToCombat(bonus, pileType, addedByPlayer: true);
		});
	}
}
