namespace HextechRunesrzdiy220;

/// <summary>本包玩家海克斯的基类。</summary>
/// <remarks>角色限制只在 <see cref="PackCatalog"/> 的登记表里声明，这里据此过滤；其他候选条件由子类覆写 <see cref="IsSelectable"/>。</remarks>
public abstract class PackHexRune : HextechRelicBase
{
	/// <summary>除角色和联机以外的候选条件，例如幕次、牌组内容。</summary>
	protected virtual bool IsSelectable(Player player) => true;

	public sealed override bool IsAvailableForPlayer(Player player)
	{
		return IsCharacterAllowed(GetType(), player) && IsSelectable(player);
	}

	/// <summary>
	/// 跨角色解锁只绕过角色限制；牌组、幕次、联机等非角色条件仍按 <see cref="IsSelectable"/> 检查。
	/// 供跨角色可用性补丁复用，避免把角色不符以外“本来不可选”的海克斯放出来。
	/// </summary>
	internal bool IsSelectableForCrossCharacter(Player player)
	{
		return IsSelectable(player);
	}

	/// <summary>角色池 + 联机专属的通用可用性判断；<see cref="CardUpgradeRuneBase{TCard}"/> 子类复用它。</summary>
	internal static bool IsCharacterAllowed(Type hexType, Player player)
	{
		return (PackCatalog.GetCharacterPool(hexType) is not { } pool || pool == PackCatalog.GetCharacterPool(player))
			&& (!typeof(IMultiplayerOnlyHex).IsAssignableFrom(hexType) || IsNetworkMultiplayer());
	}
}

/// <summary>只在联机时出现的海克斯。</summary>
internal interface IMultiplayerOnlyHex;
