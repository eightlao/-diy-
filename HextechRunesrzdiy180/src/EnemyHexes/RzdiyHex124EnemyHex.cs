using MegaCrit.Sts2.Core.Entities.Relics;

namespace HextechRunesrzdiy180;

// ============================================================================
// 124 / 125 / 126 的展示遗物（没有同名玩家海克斯类，只能新建）。
// 图标借用 HextechRunes 本体已有图标；标题/enemyDescription 由 lead 在本地化里补齐：
//   RZDIY_HEX124_ENEMY_RUNE.title / rzdiyHex124EnemyRune.enemyDescription
//   RZDIY_HEX125_ENEMY_RUNE.title / rzdiyHex125EnemyRune.enemyDescription
//   RZDIY_HEX126_ENEMY_RUNE.title / rzdiyHex126EnemyRune.enemyDescription
// ============================================================================

/// <summary>敌方海克斯「祸不单行」的展示遗物（实际效果在 RzdiyHex124EnemyPower）。</summary>
public sealed class RzdiyHex124EnemyRune : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Starter;

	public override string PackedIconPath => RzdiyEnemyHexShared.MainRelicImages + "corruptedBranchRune.png";

	protected override string PackedIconOutlinePath => PackedIconPath;

	protected override string BigIconPath => PackedIconPath;
}

// ============================================================================
// 124 祸不单行（敌方，棱彩）
// 原文：当你生成/获得/抽到一张状态牌时，随机生成1/1/2张状态牌到弃牌堆中。
// 触发：AfterCardGeneratedForCombat（生成）、AfterCardDrawn（抽到）、
// AfterCardChangedPiles 从弃牌/消耗堆拿到手（获得）。
// 只由领头的敌人 Power 实例处理（否则每个敌人都会触发一遍）；自己生成的状态牌用 _generating 防递归。
// ============================================================================

public sealed class RzdiyHex124EnemyPower : PowerModel
{
	// 单线程主循环里的重入保护：自己生成的 1/1/2 张状态牌不再触发下一次「祸不单行」。
	private static bool _generating;

	// 稳定随机盐的序号（每个敌人实例各记，领头的死了换人时序号重新从 0 开始，不影响正确性）。
	private int _procOrdinal;

	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override bool IsVisibleInternal => false;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => Array.Empty<IHoverTip>(); // 文本严格对齐 H：不显示额外悬浮提示

	public override async Task AfterCardGeneratedForCombat(CardModel card, Player creator)
	{
		await TryTriggerAsync(card, "generated");
	}

	public override async Task AfterCardDrawn(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
	{
		await TryTriggerAsync(card, "drawn");
	}

	public override async Task AfterCardChangedPiles(CardModel card, PileType oldPileType, AbstractModel clonedBy)
	{
		if (card.Pile?.Type != PileType.Hand
			|| oldPileType is PileType.Draw or PileType.Hand or PileType.None)
		{
			return;
		}

		await TryTriggerAsync(card, "gained");
	}

	private async Task TryTriggerAsync(CardModel card, string source)
	{
		if (_generating || card == null || card.Type != CardType.Status)
		{
			return;
		}

		Player? owner = card.Owner;
		if (owner == null || owner.Creature.IsDead)
		{
			return;
		}

		ICombatState? combatState = owner.Creature.CombatState;
		if (combatState == null || combatState != Owner.CombatState)
		{
			return;
		}

		if (!RzdiyEnemyHexShared.IsLeadInstance<RzdiyHex124EnemyPower>(this))
		{
			return;
		}

		int count = Amount;
		if (count <= 0)
		{
			return;
		}

		RunState runState = (RunState)owner.RunState;
		_generating = true;
		try
		{
			for (int i = 0; i < count; i++)
			{
				int index = HextechStableRandom.Index(
					runState,
					5,
					"rzdiy-enemy-124-status",
					HextechStableRandom.PlayerKey(owner),
					combatState.RoundNumber.ToString(),
					_procOrdinal.ToString(),
					source);
				_procOrdinal++;
				CardModel generated = RzdiyEnemyHexShared.CreateRandomStatusCard(combatState, owner, index);
				await HextechCardGeneration.AddGeneratedCardToCombat(
					generated,
					PileType.Discard,
					addedByPlayer: false,
					previewNonHandAdds: false);
			}
		}
		finally
		{
			_generating = false;
		}
	}
}
