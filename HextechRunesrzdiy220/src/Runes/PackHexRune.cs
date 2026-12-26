namespace HextechRunesrzdiy220;

/// <summary>本包玩家海克斯的基类。</summary>
/// <remarks>角色限制只在 <see cref="PackCatalog"/> 的登记表里声明，这里据此过滤；其他候选条件由子类覆写 <see cref="IsSelectable"/>。</remarks>
public abstract class PackHexRune : HextechRelicBase
{
	/// <summary>除角色和联机以外的候选条件，例如幕次、牌组内容。</summary>
	protected virtual bool IsSelectable(Player player) => true;

	public sealed override bool IsAvailableForPlayer(Player player)
	{
		return (PackCatalog.GetCharacterPool(GetType()) is not { } pool || pool == PackCatalog.GetCharacterPool(player))
			&& (this is not IMultiplayerOnlyHex || IsNetworkMultiplayer())
			&& IsSelectable(player);
	}
}

/// <summary>只在联机时出现的海克斯。</summary>
internal interface IMultiplayerOnlyHex;
