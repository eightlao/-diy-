using MegaCrit.Sts2.Core.Models.Monsters;

namespace HextechRunesrzdiy180;

/// <summary>「美味排骨汤」（亡灵契约师）：每当你的奥斯提死亡时，获得 2 点最大生命值。</summary>
public sealed class RzdiyHex088Rune : PackHexRune
{
	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new MaxHpVar(2m)
	];

	public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature target, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
	{
		if (!wasRemovalPrevented && Owner.Creature.IsAlive && target.PetOwner == Owner && target.Monster is Osty)
		{
			Flash();
			await CreatureCmd.GainMaxHp(Owner.Creature, DynamicVars.MaxHp.BaseValue);
		}
	}
}
