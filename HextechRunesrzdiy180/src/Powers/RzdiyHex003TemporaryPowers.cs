namespace HextechRunesrzdiy180;

/// <summary>「最佳队友（猎人）」给予的临时敏捷。</summary>
public sealed class RzdiyHex003TemporaryDexterityPower : TemporaryDexterityPower
{
	public override AbstractModel OriginModel => ModelDb.Relic<RzdiyHex003Rune>();

	/// <remarks>
	/// 原版只在 participants 含持有者时到期，而玩家回合的 participants 不含奥斯提等宠物，
	/// 挂在宠物身上的临时敏捷永远不会消失。宠物改为跟随主人到期。
	/// </remarks>
	public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		return Owner.PetOwner?.Creature is { } petOwner && participants.Contains(petOwner)
			? base.AfterSideTurnEnd(choiceContext, side, participants.Append(Owner))
			: base.AfterSideTurnEnd(choiceContext, side, participants);
	}
}

/// <summary>「最佳队友（猎人）」给予的临时荆棘。</summary>
public sealed class RzdiyHex003TemporaryThornsPower : TemporaryThornsPower
{
	public override AbstractModel OriginModel => ModelDb.Relic<RzdiyHex003Rune>();
}
