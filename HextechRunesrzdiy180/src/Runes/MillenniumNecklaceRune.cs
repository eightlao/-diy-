using MegaCrit.Sts2.Core.Models.Potions;

namespace HextechRunesrzdiy180;

/// <summary>
/// 千年首饰（通用，白银）：战斗胜利后，额外获得一瓶预知之滴。
/// 与其他战斗胜利奖励一致，走共享胜利入口：联机由 Mayhem 按玩家顺序统一调用，单机由符文自身 AfterCombatVictory 调用。
/// </summary>
public sealed class MillenniumNecklaceRune : HextechSharedCombatVictoryRuneBase
{
	public override bool IsAvailableForPlayer(Player player)
	{
		return true;
	}


	public override Task ApplySharedCombatVictory(CombatRoom room)
	{
		if (Owner.Creature.IsDead)
		{
			return Task.CompletedTask;
		}

		Flash(Array.Empty<Creature>());
		room.AddExtraReward(Owner, new PotionReward(ModelDb.Potion<DropletOfPrecognition>().ToMutable(), Owner));
		return Task.CompletedTask;
	}
}
