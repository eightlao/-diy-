using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Nodes.Cards;

namespace HextechRunesrzdiy220;

/// <summary>
/// 「是否启用一代卡图」开启后，给 <see cref="Gen1CardArtCatalog"/> 列出的第一代移植卡额外叠加一代稀有度外框。
/// </summary>
/// <remarks>
/// <para>只做两层纯展示叠加，不改卡牌模型、原卡框、文字与能量图标：</para>
/// <list type="bullet">
/// <item>卡图外框：以原版 <c>%PortraitBorder</c> 为模板复制一个 275×210 的 <see cref="TextureRect"/> 盖在原图框上，
/// 使用原版横幅/边框材质（<c>card_banner_common/uncommon/rare_mat</c>，即普通灰 / 罕见青 / 稀有金）着色。
/// 插入位置紧跟原 <c>PortraitBorder</c>、位于 <c>OverlayContainer</c>（附魔/异常覆盖层）与 <c>TitleBanner</c> 之前，
/// 因此不会盖住标题、费用、类型牌、附魔/异常覆盖层，也不影响悬停/选中/缩放动画（都是 <c>CardContainer</c> 的子节点，随卡牌一起变换）。</item>
/// <item>整卡外缘描边：一个 <see cref="Panel"/> + <see cref="StyleBoxFlat"/> 圆角描边（5px，取自一代 Wiki Frame*/Banner* 的采样色），
/// 与卡框同尺寸（300×422，圆角 12）并带同色柔光，作为「额外添加的外框」；同样插在 <c>PortraitBorder</c> 之后、
/// <c>OverlayContainer</c>/<c>TitleBanner</c> 之前，标题横幅、费用球、类型牌仍在其上层。</item>
/// </list>
/// <para>刷新时机：后缀 <c>NCard.UpdatePortrait</c>。原版 <c>Reload</c>（初始化 / Model 或 Visibility 变化）与
/// <c>UpdateVisuals</c>（手牌/牌组/奖励/卡牌库/悬停/详情等所有 NCard 共用路径）都会调用它，所以上述场景一并覆盖；
/// 卡牌回收进池时由 <c>NCard.OnReturnedFromPool</c> 后缀隐藏叠加层，避免池复用前闪出上一张牌的外框。</para>
/// <para>安全降级：开关关闭、非一代卡、Ancient 卡、材质加载失败或节点结构不符时只隐藏/不添加叠加层，
/// 保留原版卡框与原版 <c>_portraitBorder.Material</c>；失败只记一次警告。开关只在主菜单配置页「保存并关闭」后变化，
/// 对局/卡牌库里的 NCard 重新构建时会读到新值，因此不需要订阅设置变更。</para>
/// </remarks>
internal static class Gen1CardArtOverlay
{
	private const string LogTag = Gen1CardArtCatalog.LogTag;
	private const string ArtFrameNodeName = "RzdiyGen1ArtFrame";
	private const string RimNodeName = "RzdiyGen1ArtRim";
	private const string PortraitBorderNodeName = "PortraitBorder";
	private const int DuplicateAll = 15;
	private const int RimBorderWidth = 5;
	private const int RimCornerRadius = 12;
	private const int RimCornerDetail = 12;
	private const int RimShadowSize = 6;

	private static readonly Dictionary<Gen1CardRarity, Material?> Materials = [];
	private static readonly Dictionary<Gen1CardRarity, StyleBoxFlat> RimStyles = [];
	private static readonly object CacheGate = new();
	private static int _warned;

	/// <summary>按当前卡牌模型与设置同步叠加层；由 <c>NCard.UpdatePortrait</c> 后缀调用。</summary>
	internal static void Refresh(NCard card)
	{
		try
		{
			if (!GodotObject.IsInstanceValid(card) || card.Model is not { } model || card.Body is not { } body)
			{
				return;
			}

			// 场景里 PortraitBorder 直接挂在 %CardContainer 下（card.tscn: parent="CardContainer"），且带 unique_name_in_owner；
			// 两种取法互为兜底，节点结构变了也不会静默套错层。
			TextureRect? border = body.GetNodeOrNull<TextureRect>(PortraitBorderNodeName)
				?? card.GetNodeOrNull<TextureRect>("%" + PortraitBorderNodeName);
			if (border == null)
			{
				return;
			}

			Gen1CardRarity? rarity = model.Rarity != CardRarity.Ancient
				&& FireCurseSettings.Gen1CardArtEnabled
				&& Gen1CardArtCatalog.TryGetRarity(model, out Gen1CardRarity known)
				? known
				: null;

			TextureRect? overlay = body.GetNodeOrNull<TextureRect>(ArtFrameNodeName);
			Panel? rim = body.GetNodeOrNull<Panel>(RimNodeName);
			if (rarity is not { } targetRarity)
			{
				SetVisible(overlay, false);
				SetVisible(rim, false);
				return;
			}

			Material? material = GetArtFrameMaterial(targetRarity);
			if (material == null)
			{
				SetVisible(overlay, false);
				SetVisible(rim, false);
				return;
			}

			if (overlay == null)
			{
				overlay = CreateOverlay(border, body);
			}

			CopyLayout(overlay, border);
			overlay.Texture = border.Texture;
			overlay.Material = material;
			overlay.Visible = border.Visible;

			if (rim == null)
			{
				rim = CreateRim();
				body.AddChild(rim);
				body.MoveChild(rim, Math.Min(overlay.GetIndex() + 1, body.GetChildCount() - 1));
			}

			rim.Visible = border.Visible;
			StyleBoxFlat style = GetRimStyle(targetRarity);
			if (!ReferenceEquals(rim.GetThemeStylebox("panel", ""), style))
			{
				rim.AddThemeStyleboxOverride("panel", style);
			}
		}
		catch (Exception ex)
		{
			WarnOnce($"overlay refresh failed; keeping original card frame: {ex.GetType().Name}: {ex.Message}");
		}
	}

	/// <summary>卡牌回收进池时隐藏叠加层（<c>NCard.OnReturnedFromPool</c> 后缀调用）。</summary>
	internal static void Hide(NCard card)
	{
		try
		{
			if (!GodotObject.IsInstanceValid(card) || card.Body is not { } body)
			{
				return;
			}

			SetVisible(body.GetNodeOrNull<TextureRect>(ArtFrameNodeName), false);
			SetVisible(body.GetNodeOrNull<Panel>(RimNodeName), false);
		}
		catch (Exception ex)
		{
			WarnOnce($"overlay hide failed: {ex.GetType().Name}: {ex.Message}");
		}
	}

	private static TextureRect CreateOverlay(TextureRect border, Control body)
	{
		TextureRect overlay = (TextureRect)border.Duplicate(DuplicateAll);
		overlay.Name = ArtFrameNodeName;
		overlay.UniqueNameInOwner = false;
		overlay.MouseFilter = Control.MouseFilterEnum.Ignore;
		body.AddChild(overlay);
		body.MoveChild(overlay, Math.Min(border.GetIndex() + 1, body.GetChildCount() - 1));
		return overlay;
	}

	private static void CopyLayout(TextureRect target, TextureRect source)
	{
		target.AnchorLeft = source.AnchorLeft;
		target.AnchorTop = source.AnchorTop;
		target.AnchorRight = source.AnchorRight;
		target.AnchorBottom = source.AnchorBottom;
		target.OffsetLeft = source.OffsetLeft;
		target.OffsetTop = source.OffsetTop;
		target.OffsetRight = source.OffsetRight;
		target.OffsetBottom = source.OffsetBottom;
		target.GrowHorizontal = source.GrowHorizontal;
		target.GrowVertical = source.GrowVertical;
		target.PivotOffset = source.PivotOffset;
		target.ExpandMode = source.ExpandMode;
		target.StretchMode = source.StretchMode;
		target.TextureFilter = source.TextureFilter;
		target.Modulate = source.Modulate;
		target.SelfModulate = source.SelfModulate;
	}

	/// <summary>整卡外缘描边：与 <c>Frame</c> 同尺寸/同圆角，默认位于其上方、标题与覆盖层下方。</summary>
	private static Panel CreateRim()
	{
		float halfWidth = NCard.defaultSize.X * 0.5f;
		float halfHeight = NCard.defaultSize.Y * 0.5f;
		return new Panel
		{
			Name = RimNodeName,
			MouseFilter = Control.MouseFilterEnum.Ignore,
			AnchorLeft = 0.5f,
			AnchorTop = 0.5f,
			AnchorRight = 0.5f,
			AnchorBottom = 0.5f,
			OffsetLeft = -halfWidth,
			OffsetTop = -halfHeight,
			OffsetRight = halfWidth,
			OffsetBottom = halfHeight,
			GrowHorizontal = Control.GrowDirection.Both,
			GrowVertical = Control.GrowDirection.Both,
			PivotOffset = new Vector2(halfWidth, halfHeight),
		};
	}

	private static Material? GetArtFrameMaterial(Gen1CardRarity rarity)
	{
		lock (CacheGate)
		{
			if (Materials.TryGetValue(rarity, out Material? cached))
			{
				return cached;
			}

			string path = Gen1CardArtCatalog.ArtFrameMaterialPath(rarity);
			Material? material = null;
			try
			{
				material = PreloadManager.Cache.GetMaterial(path);
			}
			catch (Exception ex)
			{
				WarnOnce($"could not load art frame material {path}: {ex.GetType().Name}: {ex.Message}");
			}

			Materials[rarity] = material;
			return material;
		}
	}

	private static StyleBoxFlat GetRimStyle(Gen1CardRarity rarity)
	{
		lock (CacheGate)
		{
			if (RimStyles.TryGetValue(rarity, out StyleBoxFlat? cached))
			{
				return cached;
			}

			Color color = new(Gen1CardArtCatalog.RimColorHex(rarity));
			StyleBoxFlat style = new()
			{
				BgColor = new Color(0f, 0f, 0f, 0f),
				DrawCenter = false,
				BorderColor = color,
				BorderWidthLeft = RimBorderWidth,
				BorderWidthTop = RimBorderWidth,
				BorderWidthRight = RimBorderWidth,
				BorderWidthBottom = RimBorderWidth,
				CornerRadiusTopLeft = RimCornerRadius,
				CornerRadiusTopRight = RimCornerRadius,
				CornerRadiusBottomRight = RimCornerRadius,
				CornerRadiusBottomLeft = RimCornerRadius,
				CornerDetail = RimCornerDetail,
				AntiAliasing = true,
				AntiAliasingSize = 1f,
				ShadowColor = new Color(color, 0.32f),
				ShadowSize = RimShadowSize,
				ShadowOffset = Vector2.Zero,
			};
			RimStyles[rarity] = style;
			return style;
		}
	}

	private static void SetVisible(CanvasItem? item, bool visible)
	{
		if (item != null && GodotObject.IsInstanceValid(item))
		{
			item.Visible = visible;
		}
	}

	private static void WarnOnce(string message)
	{
		if (Interlocked.Exchange(ref _warned, 1) == 0)
		{
			PackLog.Warn(LogTag, message);
		}
	}

	// 每次 Reload（Model/Visibility 变化、_Ready 初始化）与 UpdateVisuals（手牌/牌组/奖励/卡牌库/悬停/详情）都会经过 UpdatePortrait。
	[HarmonyPatch(typeof(NCard), "UpdatePortrait")]
	[PackPatch("ui.gen1-card-art.overlay", "一代卡图：叠加一代稀有度外框", Optional = true)]
	private static class UpdatePortraitPatch
	{
		[HarmonyPostfix]
		private static void Postfix(NCard __instance)
		{
			Refresh(__instance);
		}
	}

	// 回收进对象池时先隐藏，等下一次 Model 赋值触发 Reload/UpdatePortrait 再按新卡决定是否显示。
	[HarmonyPatch(typeof(NCard), nameof(NCard.OnReturnedFromPool))]
	[PackPatch("ui.gen1-card-art.pool", "一代卡图外框：卡牌回收进池时隐藏", Optional = true)]
	private static class ReturnedFromPoolPatch
	{
		[HarmonyPostfix]
		private static void Postfix(NCard __instance)
		{
			Hide(__instance);
		}
	}
}
