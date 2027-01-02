using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Cards;

namespace HextechRunesrzdiy220;

/// <summary>
/// 「是否启用一代卡图」开启后，把 <see cref="Gen1CardArtCatalog"/> 列出的第一代移植卡换成真正的一代卡面外观：
/// 一代角色底色背景 + 一代类型/稀有度边框（含底部类型牌）+ 一代稀有度标题丝带，全部使用 slaythespire.wiki.gg 的一代分层原图。
/// </summary>
/// <remarks>
/// <para>为什么不用 StS2 原版框：StS2 的卡框/横幅与一代的造型、配色逻辑都不同。上一版只是把 StS2 的 PortraitBorder 复制一份并用
/// 原版横幅材质染色 + 画一圈圆角描边，看起来仍是「StS2 卡加彩色边」，不是一代卡。本版改为叠放真正的一代素材：</para>
/// <list type="bullet">
/// <item><c>RzdiyGen1Background</c>：<c>Bg&lt;Type&gt;&lt;Color&gt;.png</c> 裁切为 300×422，放在原版 Highlight 之后、PortraitCanvasGroup 之前；
/// 替换原版 Frame（原 Frame 在启用时隐藏），露出的元素只剩 StS2 卡图、费用、标题、类型与描述文字。</item>
/// <item><c>RzdiyGen1Frame</c>：<c>Frame&lt;Type&gt;&lt;Rarity&gt;.png</c> 300×422，放在 OverlayContainer 之前；提供一代技能/攻击/能力的窗口形状、
/// 底部类型牌和稀有度边框；原版 PortraitBorder 隐藏，避免 StS2 矩形框从一代轮廓边缘露出。</item>
/// <item><c>RzdiyGen1Banner</c>：<c>Banner&lt;Rarity&gt;.png</c> 324×76（保留伸出卡边的丝带尾），放在 TitleLabel 之前；原版 TitleBanner 隐藏。
/// 标题文字仍用 <c>TitleLabel</c>，启用时整体下移 <see cref="TitleLabelShiftY"/> 像素，落在下一代丝带中央；类型文字仍用 <c>TypeLabel</c>，
/// 原版 TypePlaque 仅通过 <c>SelfModulate.A=0</c> 隐藏底板（保留子节点 TypeLabel），让一代边框自带的类型牌露出。</item>
/// </list>
/// <para>只改动 19 张表内卡的展示节点；非一代卡、Ancient、开关关闭或素材加载失败时恢复原版节点显示，不改卡牌模型、数值、文字或交互。</para>
/// <para>刷新时机沿用 <c>NCard.UpdatePortrait</c> 后缀（初始化/换 Model/UpdateVisuals 全覆盖），<c>NCard.OnReturnedFromPool</c> 后缀隐藏并恢复原版节点。
/// 原节点的可见性/位置/自调制在首次启用时保存，关闭、换卡或回池时精确还原；失败只记一次警告并保持原版外观。</para>
/// </remarks>
internal static class Gen1CardArtOverlay
{
	private const string LogTag = Gen1CardArtCatalog.LogTag;
	internal const string BackgroundNodeName = "RzdiyGen1Background";
	internal const string FrameNodeName = "RzdiyGen1Frame";
	internal const string BannerNodeName = "RzdiyGen1Banner";
	internal const float TitleLabelShiftY = 12f;
	private const string FrameNode = "Frame";
	private const string PortraitBorderNode = "PortraitBorder";
	private const string TitleBannerNode = "TitleBanner";
	private const string TitleLabelNode = "TitleLabel";
	private const string TypePlaqueNode = "TypePlaque";
	private const string BackgroundAnchorNode = "PortraitCanvasGroup";
	private const string FrameAnchorNode = "OverlayContainer";

	private static readonly Dictionary<string, Texture2D?> Textures = new(StringComparer.Ordinal);
	private static readonly object CacheGate = new();
	private static readonly ConditionalWeakTable<Control, SavedState> SavedStates = new();
	private static int _warned;

	/// <summary>首次启用时记录的原版节点状态；还原后清除，避免对象池复用污染下一张卡。</summary>
	private sealed class SavedState
	{
		internal bool Captured;
		internal bool FrameVisible;
		internal bool PortraitBorderVisible;
		internal bool TitleBannerVisible;
		internal Color TypePlaqueSelfModulate;
		internal Vector2 TitleLabelPosition;
	}

	/// <summary>按当前卡牌模型与设置同步一代外观；由 <c>NCard.UpdatePortrait</c> 后缀调用。</summary>
	internal static void Refresh(NCard card)
	{
		try
		{
			if (!GodotObject.IsInstanceValid(card) || card.IsQueuedForDeletion() || card.Model is not { } model || card.Body is not { } body || body.IsQueuedForDeletion())
			{
				return;
			}

			Gen1CardStyle style = default;
			bool wantGen1 = model.Rarity != CardRarity.Ancient
				&& FireCurseSettings.Gen1CardArtEnabled
				&& Gen1CardArtCatalog.TryGetStyle(model, out style);
			if (!wantGen1)
			{
				Deactivate(body);
				return;
			}

			if (!TryGetRequiredNodes(body, out TextureRect? originalFrame, out TextureRect? portraitBorder, out TextureRect? titleBanner, out Label? titleLabel, out NinePatchRect? typePlaque))
			{
				WarnOnce("card scene layout not recognized (Frame/PortraitBorder/TitleBanner/TitleLabel/TypePlaque); keeping original frame.");
				Deactivate(body);
				return;
			}

			string backgroundPath = Gen1CardArtCatalog.BackgroundPath(model.Type, style.Color);
			string framePath = Gen1CardArtCatalog.FramePath(model.Type, style.Rarity);
			string bannerPath = Gen1CardArtCatalog.BannerPath(style.Rarity);
			Texture2D? backgroundTexture = LoadTexture(backgroundPath);
			Texture2D? frameTexture = LoadTexture(framePath);
			Texture2D? bannerTexture = LoadTexture(bannerPath);
			if (backgroundTexture == null || frameTexture == null || bannerTexture == null)
			{
				Deactivate(body);
				return;
			}

			TextureRect background = EnsureLayer(body, BackgroundNodeName, -150f, -211f, 150f, 211f, 150f, 211f);
			TextureRect frameLayer = EnsureLayer(body, FrameNodeName, -150f, -211f, 150f, 211f, 150f, 211f);
			TextureRect bannerLayer = EnsureLayer(body, BannerNodeName, -162f, -200f, 162f, -124f, 162f, 38f);
			MoveBefore(body, background, BackgroundAnchorNode, "Highlight");
			MoveBefore(body, frameLayer, FrameAnchorNode, TitleBannerNode, TypePlaqueNode);
			MoveBefore(body, bannerLayer, TitleLabelNode, TypePlaqueNode);

			SavedState state = GetOrCaptureState(body, originalFrame, portraitBorder, titleBanner, titleLabel, typePlaque);
			background.Texture = backgroundTexture;
			frameLayer.Texture = frameTexture;
			bannerLayer.Texture = bannerTexture;
			background.Visible = true;
			frameLayer.Visible = true;
			bannerLayer.Visible = true;

			// 用一代素材替换对应装饰节点：原版外框/矩形肖像框/标题横幅隐藏；类型底板透明但保留 TypeLabel。
			originalFrame.Visible = false;
			portraitBorder.Visible = false;
			titleBanner.Visible = false;
			typePlaque.SelfModulate = new Color(1f, 1f, 1f, 0f);
			titleLabel.Position = state.TitleLabelPosition + new Vector2(0f, TitleLabelShiftY);
		}
		catch (Exception ex)
		{
			WarnOnce($"gen1 frame refresh failed; keeping original card frame: {ex.GetType().Name}: {ex.Message}");
		}
	}

	/// <summary>卡牌回收进对象池时隐藏一代层并恢复原版节点；<c>NCard.OnReturnedFromPool</c> 后缀调用。</summary>
	internal static void Hide(NCard card)
	{
		try
		{
			if (!GodotObject.IsInstanceValid(card) || card.IsQueuedForDeletion() || card.Body is not { } body || body.IsQueuedForDeletion())
			{
				return;
			}

			Deactivate(body);
		}
		catch (Exception ex)
		{
			WarnOnce($"gen1 frame hide failed: {ex.GetType().Name}: {ex.Message}");
		}
	}

	private static bool TryGetRequiredNodes(
		Control body,
		[NotNullWhen(true)] out TextureRect? originalFrame,
		[NotNullWhen(true)] out TextureRect? portraitBorder,
		[NotNullWhen(true)] out TextureRect? titleBanner,
		[NotNullWhen(true)] out Label? titleLabel,
		[NotNullWhen(true)] out NinePatchRect? typePlaque)
	{
		originalFrame = body.GetNodeOrNull<TextureRect>(FrameNode);
		portraitBorder = body.GetNodeOrNull<TextureRect>(PortraitBorderNode);
		titleBanner = body.GetNodeOrNull<TextureRect>(TitleBannerNode);
		titleLabel = body.GetNodeOrNull<Label>(TitleLabelNode);
		typePlaque = body.GetNodeOrNull<NinePatchRect>(TypePlaqueNode);
		return originalFrame != null && portraitBorder != null && titleBanner != null && titleLabel != null && typePlaque != null;
	}

	private static TextureRect EnsureLayer(Control body, string name, float left, float top, float right, float bottom, float pivotX, float pivotY)
	{
		TextureRect? existing = body.GetNodeOrNull<TextureRect>(name);
		if (existing != null && GodotObject.IsInstanceValid(existing) && !existing.IsQueuedForDeletion())
		{
			return existing;
		}

		TextureRect layer = new()
		{
			Name = name,
			MouseFilter = Control.MouseFilterEnum.Ignore,
			AnchorLeft = 0.5f,
			AnchorTop = 0.5f,
			AnchorRight = 0.5f,
			AnchorBottom = 0.5f,
			OffsetLeft = left,
			OffsetTop = top,
			OffsetRight = right,
			OffsetBottom = bottom,
			GrowHorizontal = Control.GrowDirection.Both,
			GrowVertical = Control.GrowDirection.Both,
			PivotOffset = new Vector2(pivotX, pivotY),
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.Scale,
		};
		body.AddChild(layer);
		return layer;
	}

	private static void MoveBefore(Control body, Node layer, params string[] anchorNames)
	{
		foreach (string anchorName in anchorNames)
		{
			if (body.GetNodeOrNull(anchorName) is { } anchor && GodotObject.IsInstanceValid(anchor) && !anchor.IsQueuedForDeletion())
			{
				int layerIndex = layer.GetIndex();
				int targetIndex = MoveBeforeTargetIndex(layerIndex, anchor.GetIndex());
				if (layerIndex != targetIndex)
				{
					body.MoveChild(layer, targetIndex);
				}

				return;
			}
		}
	}

	/// <summary>
	/// 计算把 <paramref name="layerIndex"/> 处的层移到 <paramref name="anchorIndex"/> 的节点之前时，传给 <see cref="Node.MoveChild"/> 的目标索引。
	/// </summary>
	/// <remarks>
	/// Godot 的 MoveChild 按「先移除、再按给定索引插入」解释目标索引，不会为旧索引小于目标索引的情况自动减一。
	/// 初版直接传 anchor.GetIndex()：层已紧挨锚点前时，再一次移动会把它翻到锚点之后，下一次刷新又翻回来。
	/// UpdatePortrait 在 _Ready、Model 赋值、UpdateVisuals 等路径会多次调用，层序必须在任意次数刷新后保持不变：
	/// 背景始终在 PortraitCanvasGroup 前（卡图可见）、边框在 OverlayContainer 前、丝带在 TitleLabel 前（标题可见）。
	/// </remarks>
	internal static int MoveBeforeTargetIndex(int layerIndex, int anchorIndex)
	{
		// 层已在锚点前：移除层后锚点下标减一，只有插到 anchorIndex - 1 才仍在锚点前；紧邻时该值等于 layerIndex，即不动。
		// 层在锚点后：移除层不影响锚点下标，插到 anchorIndex 即回到锚点前。
		return layerIndex < anchorIndex ? anchorIndex - 1 : anchorIndex;
	}

	private static SavedState GetOrCaptureState(Control body, TextureRect frame, TextureRect portraitBorder, TextureRect titleBanner, Label titleLabel, NinePatchRect typePlaque)
	{
		if (!SavedStates.TryGetValue(body, out SavedState? state))
		{
			state = new SavedState();
			SavedStates.Add(body, state);
		}

		if (!state.Captured)
		{
			state.FrameVisible = frame.Visible;
			state.PortraitBorderVisible = portraitBorder.Visible;
			state.TitleBannerVisible = titleBanner.Visible;
			state.TypePlaqueSelfModulate = typePlaque.SelfModulate;
			state.TitleLabelPosition = titleLabel.Position;
			state.Captured = true;
		}

		return state;
	}

	private static void Deactivate(Control body)
	{
		SetVisible(body.GetNodeOrNull<TextureRect>(BackgroundNodeName), false);
		SetVisible(body.GetNodeOrNull<TextureRect>(FrameNodeName), false);
		SetVisible(body.GetNodeOrNull<TextureRect>(BannerNodeName), false);
		RestoreOriginals(body);
	}

	private static void RestoreOriginals(Control body)
	{
		if (body.IsQueuedForDeletion() || !SavedStates.TryGetValue(body, out SavedState? state) || !state.Captured)
		{
			return;
		}

		if (body.GetNodeOrNull<TextureRect>(FrameNode) is { } frame && GodotObject.IsInstanceValid(frame) && !frame.IsQueuedForDeletion())
		{
			frame.Visible = state.FrameVisible;
		}

		if (body.GetNodeOrNull<TextureRect>(PortraitBorderNode) is { } portraitBorder && GodotObject.IsInstanceValid(portraitBorder) && !portraitBorder.IsQueuedForDeletion())
		{
			portraitBorder.Visible = state.PortraitBorderVisible;
		}

		if (body.GetNodeOrNull<TextureRect>(TitleBannerNode) is { } titleBanner && GodotObject.IsInstanceValid(titleBanner) && !titleBanner.IsQueuedForDeletion())
		{
			titleBanner.Visible = state.TitleBannerVisible;
		}

		if (body.GetNodeOrNull<NinePatchRect>(TypePlaqueNode) is { } typePlaque && GodotObject.IsInstanceValid(typePlaque) && !typePlaque.IsQueuedForDeletion())
		{
			typePlaque.SelfModulate = state.TypePlaqueSelfModulate;
		}

		if (body.GetNodeOrNull<Label>(TitleLabelNode) is { } titleLabel && GodotObject.IsInstanceValid(titleLabel) && !titleLabel.IsQueuedForDeletion())
		{
			titleLabel.Position = state.TitleLabelPosition;
		}

		state.Captured = false;
		SavedStates.Remove(body);
	}

	private static Texture2D? LoadTexture(string path)
	{
		lock (CacheGate)
		{
			if (Textures.TryGetValue(path, out Texture2D? cached))
			{
				return cached;
			}

			Texture2D? texture = null;
			try
			{
				texture = ResourceLoader.Load<Texture2D>(path, null, ResourceLoader.CacheMode.Reuse);
			}
			catch (Exception ex)
			{
				WarnOnce($"could not load gen1 texture {path}: {ex.GetType().Name}: {ex.Message}");
			}

			if (texture == null)
			{
				WarnOnce($"gen1 texture missing or unreadable: {path}");
			}

			Textures[path] = texture;
			return texture;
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
	[PackPatch("ui.gen1-card-art.overlay", "一代卡图：一代角色底色/类型边框/稀有度横幅", Optional = true)]
	private static class UpdatePortraitPatch
	{
		[HarmonyPostfix]
		private static void Postfix(NCard __instance)
		{
			Refresh(__instance);
		}
	}

	// 回收进对象池时先隐藏并恢复原版节点，等下一次 Model 赋值触发 Reload/UpdatePortrait 再按新卡决定。
	[HarmonyPatch(typeof(NCard), nameof(NCard.OnReturnedFromPool))]
	[PackPatch("ui.gen1-card-art.pool", "一代卡图外框：卡牌回收进池时隐藏并恢复原版", Optional = true)]
	private static class ReturnedFromPoolPatch
	{
		[HarmonyPostfix]
		private static void Postfix(NCard __instance)
		{
			Hide(__instance);
		}
	}
}
