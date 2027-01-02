using MegaCrit.Sts2.Core.Entities.Cards;

namespace HextechRunesrzdiy220.Tests;

internal static partial class Program
{
	/// <summary>
	/// round257 回归：
	/// ① 一代卡图层序在 UpdatePortrait 多次刷新后必须保持稳定：背景在 PortraitCanvasGroup 之前（卡图可见）、
	/// 边框在 OverlayContainer 之前、丝带在 TitleLabel 之前（标题可见）；
	/// ② 机械降神抽到时先消耗自身、再生成奇迹，避免自己占位把手牌 8～9 张时放得下的奇迹挤进弃牌堆。
	/// </summary>
	private static IEnumerable<string> CheckRound257Rules()
	{
		List<string> errors = [];
		void Check(bool ok, string label, string detail = "")
		{
			if (!ok)
			{
				errors.Add("round257: " + label + (detail.Length > 0 ? " :: " + detail : ""));
			}
		}

		string root = FindPackageDirectory();
		string Read(string relative) => File.ReadAllText(Path.Combine(root, relative));
		string overlay = Read(Path.Combine("src", "Visual", "Gen1CardArtOverlay.cs"));
		string deus = Read(Path.Combine("src", "Cards", "DeusExMachinaCard.cs"));

		// 1) 与 Godot MoveChild 实测语义一致的索引计算：已经在锚点前时必须原地不动，不能在两次刷新间来回翻面。
		Check(Gen1CardArtOverlay.MoveBeforeTargetIndex(2, 3) == 2, "layer directly before anchor is a no-op");
		Check(Gen1CardArtOverlay.MoveBeforeTargetIndex(0, 3) == 2, "layer before anchor with gap targets post-removal anchorIndex-1");
		Check(Gen1CardArtOverlay.MoveBeforeTargetIndex(9, 8) == 8, "layer after anchor targets anchorIndex");
		Check(Gen1CardArtOverlay.MoveBeforeTargetIndex(10, 2) == 2, "layer at end moves before an early anchor");
		List<string> gap = ["a", "LayerGap", "b", "c", "AnchorGap"];
		int gapTarget = Gen1CardArtOverlay.MoveBeforeTargetIndex(gap.IndexOf("LayerGap"), gap.IndexOf("AnchorGap"));
		if (gapTarget >= 0 && gapTarget < gap.Count)
		{
			gap.RemoveAt(gap.IndexOf("LayerGap"));
			gap.Insert(gapTarget, "LayerGap");
		}
		Check(string.Join(",", gap) == "a,b,c,LayerGap,AnchorGap", "moving a layer with a gap lands directly before the anchor", string.Join(",", gap));
		Check(overlay.Contains("int targetIndex = MoveBeforeTargetIndex(layerIndex, anchor.GetIndex());", StringComparison.Ordinal) && !overlay.Contains("body.MoveChild(layer, anchor.GetIndex())", StringComparison.Ordinal), "MoveBefore uses the idempotent target index instead of raw anchor index");
		Check(overlay.Contains("return layerIndex < anchorIndex ? anchorIndex - 1 : anchorIndex;", StringComparison.Ordinal), "MoveBeforeTargetIndex documents post-removal target semantics");

		// 2) 按真实 card.tscn 的 CardContainer 子节点顺序模拟多轮 Refresh，检查背景/边框/丝带的相对位置始终正确。
		string[] sceneChildren =
		[
			"Shadow", "Highlight", "PortraitCanvasGroup", "AncientBorder", "AncientTextBg", "Lock", "Frame", "DescriptionLabel",
			"PortraitBorder", "OverlayContainer", "TitleBanner", "AncientBanner", "TitleLabel", "TypePlaque", "CardVfxContainer",
			"EnergyIcon", "StarIcon", "Enchantment"
		];
		List<string> order = [.. sceneChildren, Gen1CardArtOverlay.BackgroundNodeName, Gen1CardArtOverlay.FrameNodeName, Gen1CardArtOverlay.BannerNodeName];
		void MoveBefore(string layer, string anchor)
		{
			int layerIndex = order.IndexOf(layer);
			int targetIndex = Gen1CardArtOverlay.MoveBeforeTargetIndex(layerIndex, order.IndexOf(anchor));
			if (targetIndex < 0 || targetIndex > order.Count - 1)
			{
				return;
			}
			if (layerIndex != targetIndex)
			{
				order.RemoveAt(layerIndex);
				order.Insert(targetIndex, layer);
			}
		}
		string firstOrder = "";
		for (int refresh = 1; refresh <= 6; refresh++)
		{
			MoveBefore(Gen1CardArtOverlay.BackgroundNodeName, "PortraitCanvasGroup");
			MoveBefore(Gen1CardArtOverlay.FrameNodeName, "OverlayContainer");
			MoveBefore(Gen1CardArtOverlay.BannerNodeName, "TitleLabel");
			string current = string.Join(",", order);
			if (refresh == 1)
			{
				firstOrder = current;
			}
			Check(current == firstOrder, $"gen1 layer order stable at refresh {refresh}", current);
			Check(order.IndexOf(Gen1CardArtOverlay.BackgroundNodeName) == order.IndexOf("PortraitCanvasGroup") - 1, $"refresh {refresh}: background is directly before PortraitCanvasGroup so card art draws above it");
			Check(order.IndexOf(Gen1CardArtOverlay.FrameNodeName) == order.IndexOf("OverlayContainer") - 1, $"refresh {refresh}: frame is directly before OverlayContainer");
			Check(order.IndexOf(Gen1CardArtOverlay.BannerNodeName) == order.IndexOf("TitleLabel") - 1, $"refresh {refresh}: ribbon is directly before TitleLabel so title draws above it");
			Check(order.IndexOf(Gen1CardArtOverlay.BackgroundNodeName) < order.IndexOf("PortraitCanvasGroup") && order.IndexOf(Gen1CardArtOverlay.BannerNodeName) < order.IndexOf("TitleLabel"), $"refresh {refresh}: draw order keeps art and title visible");
		}

		// 3) 截图卡幻影杀手的映射/素材仍在，且覆盖层仍按原要求只隐藏原版外框/矩形肖像框/标题横幅、保留类型文字。
		Check(Gen1CardArtCatalog.TryGetStyle(typeof(RzdiyPhantomKillerCard), out Gen1CardStyle phantom) && phantom.Color == Gen1CardColor.Silent && phantom.Rarity == Gen1CardRarity.Rare, "RzdiyPhantomKillerCard keeps Silent Rare gen1 style");
		Check(File.Exists(Path.Combine(root, "assets", "images", "gen1", "bg", "BgSkillGreen.png")) && File.Exists(Path.Combine(root, "assets", "images", "gen1", "frame", "FrameSkillRare.png")) && File.Exists(Path.Combine(root, "assets", "images", "gen1", "banner", "BannerRare.png")), "gen1 Phantom Killer assets exist");
		Check(overlay.Contains("originalFrame.Visible = false;", StringComparison.Ordinal) && overlay.Contains("portraitBorder.Visible = false;", StringComparison.Ordinal) && overlay.Contains("titleBanner.Visible = false;", StringComparison.Ordinal) && overlay.Contains("typePlaque.SelfModulate = new Color(1f, 1f, 1f, 0f);", StringComparison.Ordinal), "gen1 overlay still hides original frame/portrait border/title ribbon and keeps type label");
		Check(overlay.Contains("MoveBefore(body, background, BackgroundAnchorNode, \"Highlight\");", StringComparison.Ordinal) && overlay.Contains("MoveBefore(body, frameLayer, FrameAnchorNode, TitleBannerNode, TypePlaqueNode);", StringComparison.Ordinal) && overlay.Contains("MoveBefore(body, bannerLayer, TitleLabelNode, TypePlaqueNode);", StringComparison.Ordinal), "gen1 layer anchors unchanged");

		// 4) 机械降神：只在实际抽入手牌时触发；先消耗自身，再生成并加入奇迹；手牌仍满时记录诊断日志。
		int handGuard = deus.IndexOf("Pile?.Type != PileType.Hand", StringComparison.Ordinal);
		int exhaust = deus.IndexOf("CardPileAddResult? exhaustResult = await CardCmd.Exhaust(choiceContext, this);", StringComparison.Ordinal);
		int create = deus.IndexOf("combatState.CreateCard<MiracleCard>(Owner)", StringComparison.Ordinal);
		int add = deus.IndexOf("HextechCardGeneration.AddGeneratedCardsToCombat(miracles, PileType.Hand, addedByPlayer: true)", StringComparison.Ordinal);
		Check(handGuard >= 0 && exhaust > handGuard && create > exhaust && add > create, "Deus guards hand draw, exhausts itself first, then creates and adds Miracles", $"{handGuard}/{exhaust}/{create}/{add}");
		Check(deus.Contains("exhaustResult is not { success: true }", StringComparison.Ordinal) && deus.Contains("CombatManager.Instance.IsOverOrEnding", StringComparison.Ordinal), "Deus stops if exhaust fails or combat is ending");
		Check(deus.Contains("DynamicVars.Cards.IntValue", StringComparison.Ordinal) && deus.Contains("MiracleCard", StringComparison.Ordinal), "Deus still creates its canonical Miracles count");
		Check(deus.Contains("sentToDiscard", StringComparison.Ordinal) && deus.Contains("CardPile.MaxCardsInHand", StringComparison.Ordinal), "Deus logs hand-full overflow for diagnostics");
		Check(deus.Contains("CanonicalKeywords => [CardKeyword.Unplayable, CardKeyword.Exhaust]", StringComparison.Ordinal), "Deus keywords Unplayable/Exhaust unchanged");

		// 5) 手牌上限 10：旧顺序（先加后消耗）在抽到后 9 张时只能进 1 张、10 张时 0 张；新顺序改为 2 张 / 1 张。
		int limit = CardPile.MaxCardsInHand;
		Check(limit == 10, "vanilla hand limit is 10", limit.ToString());
		int MiraclesThatFit(int handAfterDraw, bool exhaustFirst, int miracles = 2)
		{
			int hand = exhaustFirst ? Math.Max(0, handAfterDraw - 1) : handAfterDraw;
			return Math.Clamp(limit - hand, 0, miracles);
		}
		(int HandAfterDraw, int OldFit, int NewFit)[] handCases = [(5, 2, 2), (6, 2, 2), (7, 2, 2), (8, 2, 2), (9, 1, 2), (10, 0, 1)];
		foreach ((int handAfterDraw, int oldFit, int newFit) in handCases)
		{
			Check(MiraclesThatFit(handAfterDraw, exhaustFirst: false) == oldFit, $"old order fits {oldFit} Miracle(s) at hand {handAfterDraw}");
			Check(MiraclesThatFit(handAfterDraw, exhaustFirst: true) == newFit, $"new order fits {newFit} Miracle(s) at hand {handAfterDraw}");
		}
		Check(MiraclesThatFit(9, exhaustFirst: true) == 2, "8 cards before drawing Deus (no other hand-filling effects): both Miracles now stay in hand");
		Check(MiraclesThatFit(10, exhaustFirst: true) == 1, "full hand after drawing Deus: only one Miracle remains subject to vanilla hand-full limit");

		foreach (string error in errors)
		{
			yield return error;
		}
	}
}
