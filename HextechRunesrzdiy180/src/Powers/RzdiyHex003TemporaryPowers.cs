namespace HextechRunesrzdiy180;

/// <summary>「最佳队友（猎人）」给所有人的 1 点临时敏捷（来源显示为本海克斯）。</summary>
public sealed class RzdiyHex003TemporaryDexterityPower : TemporaryDexterityPower
{
	public override AbstractModel OriginModel => ModelDb.Relic<RzdiyHex003Rune>();

	// 原版 TemporaryDexterityPower 只在 participants.Contains(Owner) 时清除；玩家侧回合结束的 participants 只有玩家本体，
	// 不含奥斯提等宠物，因此给宠物挂的临时敏捷永远不会过期。宠物以主人的参与为准，在主人参与的玩家侧回合末清除。
	public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (participants.Contains(Owner))
		{
			await base.AfterSideTurnEnd(choiceContext, side, participants);
			return;
		}

		if (Owner.PetOwner?.Creature is not { } petOwnerCreature
			|| !participants.Contains(petOwnerCreature))
		{
			return;
		}

		Flash();
		await PowerCmd.Remove(this);
		await PowerCmd.Apply<DexterityPower>(choiceContext, Owner, -Amount, Owner, null);
	}
}

/// <summary>「最佳队友（猎人）」给所有人的 1 点临时荆棘（来源显示为本海克斯）。</summary>
public sealed class RzdiyHex003TemporaryThornsPower : TemporaryThornsPower
{
	public override AbstractModel OriginModel => ModelDb.Relic<RzdiyHex003Rune>();
}
