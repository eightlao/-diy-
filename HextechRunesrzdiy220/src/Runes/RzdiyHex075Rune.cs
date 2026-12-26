using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Localization;

namespace HextechRunesrzdiy220;

/// <summary>「原初回归」（战士、猎人、故障机器人）：战斗卡牌奖励里有稀有牌时，额外多一张腐化、幽魂形态或偏差认知；首领战的奖励里再单独给一张。</summary>
public sealed class RzdiyHex075Rune : PackHexRune
{
	// 单个角色只展示自己对应的先古卡牌；没有角色上下文（图鉴等）时三张都展示。
	protected override IEnumerable<IHoverTip> ExtraHoverTips
	{
		get
		{
			Player? viewer = GetViewer();
			if (viewer != null && GetAncientCard(viewer) is { } ancient)
			{
				return [HoverTipFactory.FromCard(ancient)];
			}

			return
			[
				HoverTipFactory.FromCard<Corruption>(),
				HoverTipFactory.FromCard<WraithForm>(),
				HoverTipFactory.FromCard<BiasedCognition>()
			];
		}
	}

	/// <summary>当前视角的玩家：已持有则为持有者，选择界面等规范模型则取本局本地玩家；图鉴没有则 null。</summary>
	private Player? GetViewer()
	{
		Player? viewer = IsCanonical ? null : Owner;
		if (viewer == null && RunManager.Instance.DebugOnlyGetState() is { } runState)
		{
			viewer = LocalContext.GetMe(runState.Players);
		}

		return viewer;
	}

	protected override bool IsSelectable(Player player)
	{
		return GetAncientCard(player) != null;
	}

	public override bool TryModifyCardRewardOptions(Player player, List<CardCreationResult> cardRewardOptions, CardCreationOptions creationOptions)
	{
		if (player != Owner
			|| creationOptions.Source != CardCreationSource.Encounter
			|| GetAncientCard(player) is not { } ancient
			|| !cardRewardOptions.Any(static option => option.Card.Rarity == CardRarity.Rare)
			|| cardRewardOptions.Any(option => option.Card.Id == ancient.Id))
		{
			return false;
		}

		cardRewardOptions.Add(new CardCreationResult(Owner.RunState.CreateCard(ancient, Owner)));
		return true;
	}

	public override Task AfterModifyingCardRewardOptions()
	{
		Flash();
		return Task.CompletedTask;
	}

	public override Task AfterCombatVictory(CombatRoom room)
	{
		if (Owner.Creature.IsAlive && room.RoomType == RoomType.Boss && GetAncientCard(Owner) is { } ancient)
		{
			room.AddExtraReward(Owner, new SpecialCardReward(Owner.RunState.CreateCard(ancient, Owner), Owner));
			Flash();
		}

		return Task.CompletedTask;
	}

	private CardModel? GetAncientCard(Player player)
	{
		return IsIroncladPlayer(player) ? ModelDb.Card<Corruption>()
			: IsSilentPlayer(player) ? ModelDb.Card<WraithForm>()
			: IsDefectPlayer(player) ? ModelDb.Card<BiasedCognition>()
			: null;
	}

	private string? GetDescriptionKey(Player player)
	{
		return IsIroncladPlayer(player) ? "RZDIY_HEX075_RUNE.description_ironclad"
			: IsSilentPlayer(player) ? "RZDIY_HEX075_RUNE.description_silent"
			: IsDefectPlayer(player) ? "RZDIY_HEX075_RUNE.description_defect"
			: null;
	}

	/// <remarks>
	/// 三个角色各有一段说明，而描述属性不是虚成员。选择界面里的海克斯还没有持有者，按本地玩家的角色显示；
	/// 不在一局游戏里（图鉴）时两者都没有，显示原来的完整说明。
	/// </remarks>
	[HarmonyPatch(typeof(RelicModel), nameof(RelicModel.DynamicDescription), MethodType.Getter)]
	[PackPatch("rune.rzdiy-075.per-character-description", "原初回归", Hexes = [typeof(RzdiyHex075Rune)], Optional = true)]
	private static class PerCharacterDescriptionPatch
	{
		[HarmonyPostfix]
		private static void Postfix(RelicModel __instance, ref LocString __result)
		{
			if (__instance is not RzdiyHex075Rune rune)
			{
				return;
			}

			Player? viewer = rune.GetViewer();
			if (viewer != null && rune.GetDescriptionKey(viewer) is { } key)
			{
				__result = new LocString("relics", key);
			}
		}
	}
}
