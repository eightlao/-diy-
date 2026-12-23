using System.Runtime.CompilerServices;

namespace HextechRunesrzdiy180;

/// <summary>拾起时，随机为你的一半卡牌添加虚无，回合开始时额外获得一点能量</summary>
public sealed partial class RzdiyHex104Rune : RzdiyHexBatchRune
{
	// 原版运行期追加的关键词不进入 SerializableCard，也没有公共的持久化入口。
	// 仿 HextechRunes 的 KeywordPersistenceTracker：用 CardModel 存档 Props 里的整数标记把"拾起时选中的牌"
	// 持久化，并同步克隆/升级路径，使读档、战斗副本与升级后都保留虚无。
	private const string EtherealMarkerName = "SavedRzdiy104Ethereal";
	private static readonly ConditionalWeakTable<CardModel, object> TrackedCards = new();

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new EnergyVar(1)
	];

	protected override bool IsRoleAllowed(Player player) => IsNecrobinderPlayer(player);

	public override bool HasUponPickupEffect => true;

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return player == Owner ? amount + DynamicVars.Energy.BaseValue : amount;
	}

	public override Task AfterObtained()
	{
		List<CardModel> allCards = Owner.Deck.Cards.ToList();
		int half = allCards.Count / 2;
		if (half <= 0)
		{
			return Task.CompletedTask;
		}

		List<CardModel> candidates = allCards
			.Where(static card => !card.Keywords.Contains(CardKeyword.Ethereal))
			.ToList();
		List<CardModel> picked = HextechStableRandom.PickDistinct(
			candidates,
			Math.Min(half, candidates.Count),
			(RunState)Owner.RunState,
			HextechStableRandom.CardKey,
			"rdiy-104-ethereal",
			HextechStableRandom.PlayerKey(Owner));
		foreach (CardModel card in picked)
		{
			Track(card);
			CardCmd.ApplyKeyword(card, CardKeyword.Ethereal);
		}

		if (picked.Count > 0)
		{
			Flash();
		}

		return Task.CompletedTask;
	}

	public override Task AfterCardEnteredCombat(CardModel card)
	{
		if (card.Owner == Owner
			&& IsTracked(card.DeckVersion)
			&& !card.Keywords.Contains(CardKeyword.Ethereal))
		{
			Track(card);
			card.AddKeyword(CardKeyword.Ethereal);
		}

		return Task.CompletedTask;
	}

	private static void Track(CardModel card)
	{
		TrackedCards.GetValue(card, static _ => new object());
	}

	private static bool IsTracked(CardModel? card)
	{
		return card != null && TrackedCards.TryGetValue(card, out _);
	}

	private static void WriteMarker(SerializableCard save)
	{
		save.Props ??= new SavedProperties();
		save.Props.ints ??= new List<SavedProperties.SavedProperty<int>>();
		if (save.Props.ints.Any(static property => property.name == EtherealMarkerName))
		{
			return;
		}

		save.Props.ints.Add(new SavedProperties.SavedProperty<int>(EtherealMarkerName, 1));
	}

	private static bool HasMarker(SerializableCard save)
	{
		return save.Props?.ints?.Any(static property => property.name == EtherealMarkerName && property.value != 0) == true;
	}

	[HarmonyPatch(typeof(CardModel), nameof(CardModel.ToSerializable), new Type[0])]
	[PackPatch("rune.rdiy-104.ethereal-save", "空无之魂：虚无关键词持久化", Hexes = [typeof(RzdiyHex104Rune)])]
	private static class SaveEtherealMarkerPatch
	{
		[HarmonyPostfix]
		private static void Postfix(CardModel __instance, SerializableCard __result)
		{
			if (IsTracked(__instance))
			{
				WriteMarker(__result);
			}
		}
	}

	[HarmonyPatch(typeof(CardModel), nameof(CardModel.FromSerializable), new[] { typeof(SerializableCard) })]
	[PackPatch("rune.rdiy-104.ethereal-load", "空无之魂：虚无关键词持久化", Hexes = [typeof(RzdiyHex104Rune)])]
	private static class LoadEtherealMarkerPatch
	{
		[HarmonyPostfix]
		private static void Postfix(SerializableCard save, CardModel __result)
		{
			if (!HasMarker(save))
			{
				return;
			}

			Track(__result);
			if (!__result.Keywords.Contains(CardKeyword.Ethereal))
			{
				__result.AddKeyword(CardKeyword.Ethereal);
			}
		}
	}

	[HarmonyPatch(typeof(RunState), nameof(RunState.CloneCard), typeof(CardModel))]
	[PackPatch("rune.rdiy-104.ethereal-clone-deck", "空无之魂：虚无关键词持久化", Hexes = [typeof(RzdiyHex104Rune)])]
	private static class DeckCloneEtherealPatch
	{
		[HarmonyPostfix]
		private static void Postfix(CardModel mutableCard, CardModel __result)
		{
			if (!IsTracked(mutableCard))
			{
				return;
			}

			Track(__result);
			if (!__result.Keywords.Contains(CardKeyword.Ethereal))
			{
				__result.AddKeyword(CardKeyword.Ethereal);
			}
		}
	}

	[HarmonyPatch(typeof(CombatState), nameof(CombatState.CloneCard), typeof(CardModel))]
	[PackPatch("rune.rdiy-104.ethereal-clone-combat", "空无之魂：虚无关键词持久化", Hexes = [typeof(RzdiyHex104Rune)])]
	private static class CombatCloneEtherealPatch
	{
		[HarmonyPostfix]
		private static void Postfix(CardModel mutableCard, CardModel __result)
		{
			if (!IsTracked(mutableCard))
			{
				return;
			}

			Track(__result);
			if (!__result.Keywords.Contains(CardKeyword.Ethereal))
			{
				__result.AddKeyword(CardKeyword.Ethereal);
			}
		}
	}

	[HarmonyPatch]
	[PackPatch("rune.rdiy-104.ethereal-rebuild", "空无之魂：虚无关键词持久化", Hexes = [typeof(RzdiyHex104Rune)])]
	private static class EtherealRebuildPatch
	{
		[HarmonyTargetMethods]
		private static IEnumerable<MethodBase> TargetMethods()
		{
			yield return AccessTools.Method(typeof(CardModel), "FinalizeUpgradeInternal", Type.EmptyTypes);
#if STS2_114_OR_NEWER
			yield return AccessTools.Method(typeof(CardModel), "DowngradeInternal", [typeof(int)]);
#else
			yield return AccessTools.Method(typeof(CardModel), "DowngradeInternal", Type.EmptyTypes);
#endif
		}

		[HarmonyPrefix]
		private static void Prefix(CardModel __instance, out bool __state)
		{
			__state = IsTracked(__instance);
		}

		[HarmonyPostfix]
		private static void Postfix(CardModel __instance, bool __state)
		{
			if (!__state)
			{
				return;
			}

			Track(__instance);
			if (!__instance.Keywords.Contains(CardKeyword.Ethereal))
			{
				__instance.AddKeyword(CardKeyword.Ethereal);
			}
		}
	}
}
