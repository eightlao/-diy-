namespace HextechRunesrzdiy180;

/// <summary>在可以打出的情况下，你必须优先打出稀有度更高的牌，回合开始时额外获得一点能量</summary>
public sealed partial class RzdiyHex103Rune : RzdiyHexBatchRune
{
	[ThreadStatic]
	private static bool _evaluatingPriority;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new EnergyVar(1)
	];

	protected override bool IsRoleAllowed(Player player) => IsRegentPlayer(player);

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return player == Owner ? amount + DynamicVars.Energy.BaseValue : amount;
	}

	// "在可以打出的情况下" 用原版 CanPlay() 判断（它本身也走 ShouldPlay 钩子，用静态递归守卫避免自递归）。
	public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType)
	{
		// 只约束玩家手动选牌（CanPlay 用 AutoPlayType.None 询问）；自动打出不受"优先"限制。
		if (_evaluatingPriority
			|| autoPlayType != AutoPlayType.None
			|| card.Owner != Owner
			|| Owner.Creature.IsDead
			|| card.Pile is not { Type: PileType.Hand })
		{
			return true;
		}

		_evaluatingPriority = true;
		try
		{
			int rank = (int)card.Rarity;
			foreach (CardModel other in PileType.Hand.GetPile(Owner).Cards)
			{
				if (ReferenceEquals(other, card) || (int)other.Rarity <= rank)
				{
					continue;
				}

				if (other.CanPlay())
				{
					return false;
				}
			}

			return true;
		}
		finally
		{
			_evaluatingPriority = false;
		}
	}

}
