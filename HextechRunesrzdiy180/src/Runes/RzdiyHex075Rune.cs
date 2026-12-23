using MegaCrit.Sts2.Core.Localization;

namespace HextechRunesrzdiy180;

/// <summary>你的腐化/幽魂形态/偏差认知可在金卡中出现，本层Boss战结束时，这张卡会额外出现在奖励卡牌中</summary>
public sealed partial class RzdiyHex075Rune : RzdiyHexBatchRune
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Corruption>(),
		HoverTipFactory.FromCard<WraithForm>(),
		HoverTipFactory.FromCard<BiasedCognition>()
	];
	protected override bool IsRoleAllowed(Player player) => IsIroncladPlayer(player) || IsSilentPlayer(player) || IsDefectPlayer(player);

	// 金卡=稀有卡奖励选项。选项池里已有稀有卡时，把本角色的先古稀有度牌作为额外选项加入；
	// 本层 Boss 战后用原版 SpecialCardReward 再把这张牌额外塞进奖励列表。
	private CardModel? GetAncientCard(Player player)
	{
		if (IsIroncladPlayer(player)) return ModelDb.Card<Corruption>();
		if (IsSilentPlayer(player)) return ModelDb.Card<WraithForm>();
		if (IsDefectPlayer(player)) return ModelDb.Card<BiasedCognition>();
		return null;
	}

	public override bool TryModifyCardRewardOptions(Player player, List<CardCreationResult> cardRewardOptions, CardCreationOptions creationOptions)
	{
		if (player != Owner
			|| cardRewardOptions.Count == 0
			|| creationOptions.Source != CardCreationSource.Encounter)
		{
			return false;
		}

		if (!cardRewardOptions.Any(static option => option.Card.Rarity == CardRarity.Rare))
		{
			return false;
		}

		CardModel? ancient = GetAncientCard(player);
		if (ancient == null || cardRewardOptions.Any(option => option.Card.Id == ancient.Id))
		{
			return false;
		}

		cardRewardOptions.Add(new CardCreationResult(Owner.RunState.CreateCard(ancient, Owner)));
		Flash();
		return true;
	}

	public override Task AfterCombatVictory(CombatRoom room)
	{
		if (Owner.Creature.IsDead || room.RoomType != RoomType.Boss)
		{
			return Task.CompletedTask;
		}

		CardModel? ancient = GetAncientCard(Owner);
		if (ancient == null)
		{
			return Task.CompletedTask;
		}

		room.AddExtraReward(Owner, new SpecialCardReward(Owner.RunState.CreateCard(ancient, Owner), Owner));
		Flash();
		return Task.CompletedTask;
	}

	private string? GetCharacterDescriptionKey(Player player)
	{
		if (IsIroncladPlayer(player)) return "RZDIY_HEX075_RUNE.description_ironclad";
		if (IsSilentPlayer(player)) return "RZDIY_HEX075_RUNE.description_silent";
		if (IsDefectPlayer(player)) return "RZDIY_HEX075_RUNE.description_defect";
		return null;
	}

	// 原初回归按角色显示各自的文本（三个角色的三种腐化/幽魂形态/偏差认知）。
	// 选择界面里候选遗物的 Owner 为空，因此先用 Owner，没 Owner 再取本地玩家。
	[HarmonyPatch(typeof(RelicModel), nameof(RelicModel.DynamicDescription), MethodType.Getter)]
	[PackPatch("rzdiy-hex075.per-character-description", "原初回归", Hexes = [typeof(RzdiyHex075Rune)])]
	private static class PerCharacterDescriptionPatch
	{
		[HarmonyPostfix]
		private static void Postfix(RelicModel __instance, ref LocString __result)
		{
			try
			{
				if (__instance is not RzdiyHex075Rune rune)
				{
					return;
				}

				// 图鉴/候选池会读 canonical 的 DynamicDescription；canonical 的 Owner getter 必抛 CanonicalModelException，必须先判 IsCanonical。
				Player? viewer = __instance.IsCanonical ? null : __instance.Owner;
				if (viewer == null)
				{
					viewer = MegaCrit.Sts2.Core.Context.LocalContext.GetMe(
						MegaCrit.Sts2.Core.Runs.RunManager.Instance?.DebugOnlyGetState()?.Players);
				}

				string? key = viewer == null ? null : rune.GetCharacterDescriptionKey(viewer);
				if (key != null && LocString.Exists("relics", key))
				{
					__result = new LocString("relics", key);
				}
			}
			catch (Exception ex)
			{
				PackLog.Warn("Rzdiy075", $"Per-character description patch failed: {ex.GetType().Name}: {ex.Message}");
			}
		}
	}
}
