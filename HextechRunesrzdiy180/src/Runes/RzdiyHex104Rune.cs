using System.Runtime.CompilerServices;

namespace HextechRunesrzdiy180;

/// <summary>「空无之魂」（亡灵契约师）：拾起时，随机为牌组中一半的牌添加虚无；每回合额外获得 1 点能量。</summary>
/// <remarks>
/// 原版存档不保存后加的关键词。这里按实例记住被选中的牌，在卡牌存档里写一个整数标记，读档、复制和重建关键词之后再把虚无补回去。
/// </remarks>
public sealed class RzdiyHex104Rune : PackHexRune
{
	private static readonly ConditionalWeakTable<CardModel, object> EtherealCards = new();
	private static readonly object EtherealMark = new();

	public override bool HasUponPickupEffect => true;

	// 自身不存值，只为把卡牌存档用的标记名登记进原版的名称表；没登记的名字在联机发送和计算校验和时会抛异常。
	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	private int SavedRzdiy104Ethereal
	{
		get => 0;
		set { }
	}

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new EnergyVar(1)
	];

	public override Task AfterObtained()
	{
		List<CardModel> picked = HextechStableRandom.PickDistinct(
			Owner.Deck.Cards.Where(static card => !card.Keywords.Contains(CardKeyword.Ethereal)),
			Owner.Deck.Cards.Count / 2,
			(RunState)Owner.RunState,
			HextechStableRandom.CardKey,
			"rdiy-104-ethereal",
			HextechStableRandom.PlayerKey(Owner));
		if (picked.Count > 0)
		{
			foreach (CardModel card in picked)
			{
				EtherealCards.TryAdd(card, EtherealMark);
				CardCmd.ApplyKeyword(card, CardKeyword.Ethereal);
			}

			Flash();
		}

		return Task.CompletedTask;
	}

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return player == Owner ? amount + DynamicVars.Energy.BaseValue : amount;
	}

	public override Task AfterCardEnteredCombat(CardModel card)
	{
		if (card.Owner == Owner && IsMarked(card.DeckVersion))
		{
			MarkEthereal(card);
		}

		return Task.CompletedTask;
	}

	private static bool IsMarked(CardModel? card)
	{
		return card != null && EtherealCards.TryGetValue(card, out _);
	}

	private static void MarkEthereal(CardModel card)
	{
		EtherealCards.TryAdd(card, EtherealMark);
		if (!card.Keywords.Contains(CardKeyword.Ethereal))
		{
			card.AddKeyword(CardKeyword.Ethereal);
		}
	}

	[HarmonyPatch(typeof(CardModel), nameof(CardModel.ToSerializable), new Type[0])]
	[PackPatch("rune.rzdiy-104.ethereal-save", "空无之魂：保留虚无", Hexes = [typeof(RzdiyHex104Rune)])]
	private static class SavePatch
	{
		[HarmonyPostfix]
		private static void Postfix(CardModel __instance, SerializableCard __result)
		{
			if (!IsMarked(__instance))
			{
				return;
			}

			__result.Props ??= new SavedProperties();
			__result.Props.ints ??= [];
			if (__result.Props.ints.All(static property => property.name != nameof(SavedRzdiy104Ethereal)))
			{
				__result.Props.ints.Add(new SavedProperties.SavedProperty<int>(nameof(SavedRzdiy104Ethereal), 1));
			}
		}
	}

	[HarmonyPatch(typeof(CardModel), nameof(CardModel.FromSerializable), typeof(SerializableCard))]
	[PackPatch("rune.rzdiy-104.ethereal-load", "空无之魂：保留虚无", Hexes = [typeof(RzdiyHex104Rune)])]
	private static class LoadPatch
	{
		[HarmonyPostfix]
		private static void Postfix(SerializableCard save, CardModel __result)
		{
			if (save.Props?.ints?.Any(static property => property is { name: nameof(SavedRzdiy104Ethereal), value: not 0 }) == true)
			{
				MarkEthereal(__result);
			}
		}
	}

	[HarmonyPatch(typeof(RunState), nameof(RunState.CloneCard), typeof(CardModel))]
	[PackPatch("rune.rzdiy-104.ethereal-clone-deck", "空无之魂：保留虚无", Hexes = [typeof(RzdiyHex104Rune)])]
	private static class DeckClonePatch
	{
		[HarmonyPostfix]
		private static void Postfix(CardModel mutableCard, CardModel __result)
		{
			if (IsMarked(mutableCard))
			{
				MarkEthereal(__result);
			}
		}
	}

	[HarmonyPatch(typeof(CombatState), nameof(CombatState.CloneCard), typeof(CardModel))]
	[PackPatch("rune.rzdiy-104.ethereal-clone-combat", "空无之魂：保留虚无", Hexes = [typeof(RzdiyHex104Rune)])]
	private static class CombatClonePatch
	{
		[HarmonyPostfix]
		private static void Postfix(CardModel mutableCard, CardModel __result)
		{
			if (IsMarked(mutableCard))
			{
				MarkEthereal(__result);
			}
		}
	}

	/// <remarks>降级会把关键词重置成这张牌的初始状态，回响形态这类牌升级时会去掉虚无；两种情况都会丢掉后加的虚无。</remarks>
	[HarmonyPatch]
	[PackPatch("rune.rzdiy-104.ethereal-rebuild", "空无之魂：保留虚无", Hexes = [typeof(RzdiyHex104Rune)])]
	private static class RebuildPatch
	{
		[HarmonyTargetMethods]
		private static IEnumerable<MethodBase> TargetMethods()
		{
			return new[]
			{
				PackReflection.Method(typeof(CardModel), nameof(CardModel.FinalizeUpgradeInternal)),
				PackReflection.Method(typeof(CardModel), nameof(CardModel.DowngradeInternal), typeof(int))
			}.OfType<MethodBase>();
		}

		[HarmonyPostfix]
		private static void Postfix(CardModel __instance)
		{
			if (IsMarked(__instance))
			{
				MarkEthereal(__instance);
			}
		}
	}
}
