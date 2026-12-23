using MegaCrit.Sts2.Core.Models.Potions;

namespace HextechRunesrzdiy180;

/// <summary>「千年首饰」（通用）：战斗胜利后，额外获得一瓶预知之滴。</summary>
public sealed class MillenniumNecklaceRune : HextechSharedCombatVictoryRuneBase
{
	public override Task ApplySharedCombatVictory(CombatRoom room)
	{
		if (!Owner.Creature.IsDead)
		{
			Flash([]);
			room.AddExtraReward(Owner, new PotionReward(ModelDb.Potion<DropletOfPrecognition>().ToMutable(), Owner));
		}

		return Task.CompletedTask;
	}
}
