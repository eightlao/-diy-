using MegaCrit.Sts2.Core.Entities.Players;

namespace HextechRunes;

/// <summary>149 条新海克斯批次的通用基类（数据档 + 角色资�格过滤）。</summary>
public abstract class RzdiyHexBatchRune : HextechRelicBase
{
	protected abstract bool IsRoleAllowed(Player player);

	public override bool IsAvailableForPlayer(Player player) => IsRoleAllowed(player);
}
