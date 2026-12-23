using MegaCrit.Sts2.Core.Models.Monsters;

namespace HextechRunesrzdiy180;

/// <summary>每当奥斯提死亡时，获得2最大生命值</summary>
public sealed partial class RzdiyHex088Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => IsNecrobinderPlayer(player);

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new MaxHpVar(2m)
	];

#if STS2_113_OR_NEWER
	public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature target, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
#else
	public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature target, bool wasRemovalPrevented, float deathAnimLength)
#endif
	{
		if (wasRemovalPrevented
			|| Owner.Creature.IsDead
			|| target.PetOwner != Owner
			|| target.Monster is not Osty)
		{
			return Task.CompletedTask;
		}

		Flash();
		return CreatureCmd.GainMaxHp(Owner.Creature, DynamicVars.MaxHp.BaseValue);
	}
}
