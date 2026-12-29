using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Potions;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;

namespace HextechRunesrzdiy220;

/// <summary>
/// 本包用到的原版非公开成员，按 0.115.0 核对。只在这里按名字取，升级游戏版本时对照启动摘要的缺失清单逐个核实。
/// </summary>
internal static class VanillaMembers
{
	// ---- 地图 ----
	internal static readonly FieldInfo? MapScreenRunState = PackReflection.Field(typeof(NMapScreen), "_runState");
	internal static readonly FieldInfo? MapScreenPoints = PackReflection.Field(typeof(NMapScreen), "_mapPointDictionary");
	internal static readonly MethodInfo? MapScreenRecalculateTravelability = PackReflection.Method(typeof(NMapScreen), "RecalculateTravelability");
	internal static readonly FieldInfo? MapPointRunState = PackReflection.Field(typeof(NMapPoint), "_runState");
	internal static readonly FieldInfo? MapPointScreen = PackReflection.Field(typeof(NMapPoint), "_screen");
	internal static readonly FieldInfo? MapPointIcon = PackReflection.Field(typeof(NNormalMapPoint), "_icon");
	internal static readonly FieldInfo? MapPointOutline = PackReflection.Field(typeof(NNormalMapPoint), "_outline");
	internal static readonly FieldInfo? VisitedMapCoords = PackReflection.Field(typeof(RunState), "_visitedMapCoords");
	internal static readonly PropertyInfo? NextRoomId = PackReflection.Property(typeof(RunState), "NextRoomId");

	// ---- 休息处 ----
	internal static readonly FieldInfo? RestSites = PackReflection.Field(typeof(RestSiteSynchronizer), "_restSites");
	internal static readonly FieldInfo? PlayerRestSiteOptions = NestedField(typeof(RestSiteSynchronizer), "PlayerRestSite", "options");
	internal static readonly FieldInfo? PlayerRestSiteCompletion = NestedField(typeof(RestSiteSynchronizer), "PlayerRestSite", "completionTaskSource");
	internal static readonly PropertyInfo? RestSiteOptionOwner = PackReflection.Property(typeof(RestSiteOption), "Owner");
	internal static readonly MethodInfo? ShowRestSiteProceedButton = PackReflection.Method(typeof(NRestSiteRoom), "ShowProceedButton");

	// ---- 商店 ----
	internal static readonly FieldInfo? MerchantEntryCost = PackReflection.Field(typeof(MerchantEntry), "_cost");
	internal static readonly MethodInfo? SetMerchantRelic = PackReflection.Method(typeof(MerchantRelicEntry), "SetModel", typeof(RelicModel));
	internal static readonly MethodInfo? SetCardRemovalEntry = PackReflection.Setter(typeof(MerchantInventory), nameof(MerchantInventory.CardRemovalEntry));
	internal static readonly FieldInfo? ShopCardRemovalNode = PackReflection.Field(typeof(NMerchantInventory), "_cardRemovalNode");
	internal static readonly FieldInfo?[] ShopSlotContainers =
	[
		PackReflection.Field(typeof(NMerchantInventory), "_characterCardContainer"),
		PackReflection.Field(typeof(NMerchantInventory), "_colorlessCardContainer"),
		PackReflection.Field(typeof(NMerchantInventory), "_relicContainer"),
		PackReflection.Field(typeof(NMerchantInventory), "_potionContainer"),
		PackReflection.Field(typeof(NMerchantInventory), "_blitzContainer")
	];

	// ---- 奖励与药水 ----
	internal static readonly FieldInfo? RewardsScreenRewards = PackReflection.Field(typeof(NRewardsScreen), "_rewardsSet");
	internal static readonly FieldInfo? RewardsScreenProceedButton = PackReflection.Field(typeof(NRewardsScreen), "_proceedButton");
	internal static readonly FieldInfo? PotionPopupHolder = PackReflection.Field(typeof(NPotionPopup), "_holder");
	internal static readonly MethodInfo? PotionOnUse = PackReflection.Method(typeof(PotionModel), "OnUse", typeof(PlayerChoiceContext), typeof(Creature));
	internal static readonly MethodInfo? SetMerchantPotion = PackReflection.Setter(typeof(MerchantPotionEntry), nameof(MerchantPotionEntry.Model));

	// ---- 战斗 ----
	internal static readonly MethodInfo? PositionEnemies = PackReflection.Method(typeof(NCombatRoom), "PositionEnemies", typeof(List<NCreature>), typeof(float));
	internal static readonly MethodInfo? AdjustCreatureScale = PackReflection.Method(typeof(NCombatRoom), "AdjustCreatureScaleForAspectRatio");
	internal static readonly FieldInfo? IntentHolder = PackReflection.Field(typeof(NIntent), "_intentHolder");

	// ---- 卡牌 ----
	internal static readonly MethodInfo? GetKeywordCardText = InternalMethod("MegaCrit.Sts2.Core.Entities.Cards.CardKeywordExtensions", "GetCardText", typeof(CardKeyword));
	// 登神长阶：负费 UI 与卡牌费用升级
	internal static readonly FieldInfo? EnergyCostCard = PackReflection.Field(typeof(CardEnergyCost), "_card");
	internal static readonly FieldInfo? EnergyCostBase = PackReflection.Field(typeof(CardEnergyCost), "_base");
	internal static readonly FieldInfo? CardEnergyLabel = PackReflection.Field(typeof(NCard), "_energyLabel");
	internal static readonly FieldInfo? CardEnergyIcon = PackReflection.Field(typeof(NCard), "_energyIcon");

	// ---- 遗物 ----
	internal static readonly MethodInfo? RefreshRelicCounter = PackReflection.Method(typeof(RelicModel), "InvokeDisplayAmountChanged");
	internal static readonly MethodInfo? SetPenNibAttacksPlayed = PackReflection.Setter(typeof(PenNib), nameof(PenNib.AttacksPlayed));
	internal static readonly FieldInfo? PocketwatchCardsPlayed = PackReflection.Field(typeof(Pocketwatch), "_cardsPlayedThisTurn");

	/// <summary>遗物类型 → 显示在图标上的计数属性。写入走属性，原版才会同步刷新图标状态。</summary>
	internal static readonly IReadOnlyDictionary<Type, PropertyInfo> RelicCounters = CounterProperties(
		(typeof(BookOfFiveRings), nameof(BookOfFiveRings.CardsAdded)),
		(typeof(BrilliantScarf), "CardsPlayedThisTurn"),
		(typeof(MegaCrit.Sts2.Core.Models.Relics.Byrdpip), nameof(MegaCrit.Sts2.Core.Models.Relics.Byrdpip.SwoopsPlayed)),
		(typeof(EmberTea), nameof(EmberTea.CombatsLeft)),
		(typeof(FakeHappyFlower), nameof(FakeHappyFlower.TurnsSeen)),
		(typeof(FishingRod), nameof(FishingRod.CombatsSeen)),
		(typeof(GalacticDust), nameof(GalacticDust.StarsSpent)),
		(typeof(Girya), nameof(Girya.TimesLifted)),
		(typeof(HappyFlower), nameof(HappyFlower.TurnsSeen)),
		(typeof(IronClub), nameof(IronClub.CardsPlayed)),
		(typeof(JossPaper), nameof(JossPaper.CardsExhausted)),
		(typeof(Kunai), "AttacksPlayedThisTurn"),
		(typeof(Kusarigama), "AttacksPlayedThisTurn"),
		(typeof(LastingCandy), nameof(LastingCandy.CombatRewardsSeen)),
		(typeof(LetterOpener), "SkillsPlayedThisTurn"),
		(typeof(Metronome), "OrbsChanneled"),
		(typeof(Nunchaku), nameof(Nunchaku.AttacksPlayed)),
		(typeof(OrnamentalFan), "AttacksPlayedThisTurn"),
		(typeof(PaelsWing), nameof(PaelsWing.RewardsSacrificed)),
		(typeof(Pendulum), nameof(Pendulum.TurnsSeen)),
		(typeof(PenNib), nameof(PenNib.AttacksPlayed)),
		(typeof(PollinousCore), nameof(PollinousCore.TurnsSeen)),
		(typeof(PumpkinCandle), nameof(PumpkinCandle.KindleCount)),
		(typeof(Shuriken), "AttacksPlayedThisTurn"),
		(typeof(SilverCrucible), nameof(SilverCrucible.TimesUsed)),
		(typeof(SwordOfStone), nameof(SwordOfStone.ElitesDefeated)),
		(typeof(ToyBox), nameof(ToyBox.CombatsSeen)),
		(typeof(TuningFork), nameof(TuningFork.SkillsPlayed)),
		(typeof(WingedBoots), nameof(WingedBoots.TimesUsed)),
		(typeof(WongosMysteryTicket), nameof(WongosMysteryTicket.CombatsFinished)));

	private static Dictionary<Type, PropertyInfo> CounterProperties(params (Type Relic, string Property)[] entries)
	{
		Dictionary<Type, PropertyInfo> counters = [];
		foreach ((Type relic, string name) in entries)
		{
			if (PackReflection.Property(relic, name) is { } property && PackReflection.Setter(relic, name) != null)
			{
				counters.Add(relic, property);
			}
		}

		return counters;
	}

	private static MethodInfo? InternalMethod(string typeName, string name, params Type[] parameterTypes)
	{
		if (typeof(CardModel).Assembly.GetType(typeName) is { } type)
		{
			return PackReflection.Method(type, name, parameterTypes);
		}

		PackReflection.ReportMissing(typeName);
		return null;
	}

	private static FieldInfo? NestedField(Type type, string nestedType, string name)
	{
		if (type.GetNestedType(nestedType, BindingFlags.Public | BindingFlags.NonPublic) is { } nested)
		{
			return PackReflection.Field(nested, name);
		}

		PackReflection.ReportMissing($"{type.FullName}+{nestedType}");
		return null;
	}
}
