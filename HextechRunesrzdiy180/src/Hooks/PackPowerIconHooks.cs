using Godot;
using MegaCrit.Sts2.Core.Models;

namespace HextechRunes;

internal static class PackPowerIconCache
{
	private static readonly System.Collections.Generic.Dictionary<string, Texture2D> Cache = new();

	/// <summary>PowerModel.Icon/BigIcon 是高频 getter；同一个路径只真正 ResourceLoader.Load 一次。</summary>
	internal static Texture2D? Load(string path)
	{
		if (Cache.TryGetValue(path, out Texture2D? cached)) return cached;
		Texture2D loaded = ResourceLoader.Load<Texture2D>(path, null, ResourceLoader.CacheMode.Reuse);
		if (loaded != null) Cache[path] = loaded;
		return loaded;
	}
}

/// <summary>
/// 2026-12-21 round107：原版 PowerModel.Icon 固定先 ResourceLoader.Load(PackedIconPath)，
/// 自定义 Power 的 PackedIconPath 不存在时会先打 "Missing sprite ... in power_atlas" 告警并返回占位图。
/// 原来的 postfix 替换来得太晚（告警已打印、占位图已加载）。改为 HarmonyPrefix（对齐本体 HextechAssetHooks
/// assets.power-icon 的做法）：本包自己的 Power 直接返回自带/复用贴图并跳过原 getter，避免整份手机日志被
/// atlas 缺图告警刷屏，也避免 UI 取到占位图或依赖已卸载的缓存贴图。其它 Power 一律交还原版。
/// </summary>
internal static class PackPowerIconCatalog
{
	private const string HeatsinkCardArtPath = "res://HextechRunesrzdiy180/images/cards/sts1_heatsinks_art.png";

	internal static Texture2D? Resolve(PowerModel power, bool big)
	{
		string? path = power switch
		{
			MetenoloneTemporaryStrengthPower => HextechAssets.MetenoloneTemporaryStrengthPowerIconPath,
			OralMetenoloneTemporaryStrengthPower => HextechAssets.OralMetenoloneTemporaryStrengthPowerIconPath,
			OxymetholoneTemporaryStrengthPower => HextechAssets.OxymetholoneTemporaryStrengthPowerIconPath,
			WinstrolTemporaryStrengthPower => HextechAssets.WinstrolTemporaryStrengthPowerIconPath,
			RzdiyMantraPower => HextechAssets.MantraPowerIconPath,
			RzdiyDivinityPower => HextechAssets.DivinityPowerIconPath,
			RzdiyHex135Power => HextechAssets.FastingPowerIconPath,
			RzdiyHex129Power => HeatsinkCardArtPath,
			_ => null
		};
		if (path != null)
		{
			Texture2D? loaded = PackPowerIconCache.Load(path);
			if (loaded != null) return loaded;
		}

		return power switch
		{
			RzdiyHex003TemporaryDexterityPower or RzdiyHex060TemporaryDexterityPower => VanillaIcon<TemporaryDexterityPower>(big),
			RzdiyHex003TemporaryThornsPower => VanillaIcon<TemporaryThornsPower>(big),
			RzdiyHex060TemporaryStrengthPower or RzdiyHex127TemporaryStrengthPower => VanillaIcon<TemporaryStrengthPower>(big),
			RzdiyPenNibPower => ModelDb.Relic<MegaCrit.Sts2.Core.Models.Relics.PenNib>().BigIcon,
			RzdiyLastingCandyPower => ModelDb.Relic<MegaCrit.Sts2.Core.Models.Relics.LastingCandy>().BigIcon,
			_ when power.GetType().Assembly == typeof(PackPowerIconCatalog).Assembly => PackPowerIconCache.Load(HextechAssets.DivinityPowerIconPath),
			_ => null
		};
	}

	private static Texture2D VanillaIcon<T>(bool big) where T : PowerModel => big ? ModelDb.Power<T>().BigIcon : ModelDb.Power<T>().Icon;
}

/// <summary>本包自建 Power 的小图标。其它 Power 原样交给原版 getter。</summary>
[HarmonyPatch(typeof(PowerModel), "Icon", MethodType.Getter)]
internal static class PackPowerIconPatch
{
	[HarmonyPrefix]
	[HarmonyPriority(Priority.Low)]
	private static bool Prefix(PowerModel __instance, ref Texture2D __result)
	{
		try
		{
			Texture2D? texture = PackPowerIconCatalog.Resolve(__instance, big: false);
			if (texture == null) return true;
			__result = texture;
			return false;
		}
		catch (Exception ex)
		{
			HextechRunesrzdiy180.PackLog.Warn("PowerIcon", $"prefix icon resolve failed: {ex.GetType().Name}: {ex.Message}");
			return true;
		}
	}
}

[HarmonyPatch(typeof(PowerModel), nameof(PowerModel.BigIcon), MethodType.Getter)]
internal static class PackPowerBigIconPatch
{
	[HarmonyPrefix]
	[HarmonyPriority(Priority.Low)]
	private static bool Prefix(PowerModel __instance, ref Texture2D __result)
	{
		try
		{
			Texture2D? texture = PackPowerIconCatalog.Resolve(__instance, big: true);
			if (texture == null) return true;
			__result = texture;
			return false;
		}
		catch (Exception ex)
		{
			HextechRunesrzdiy180.PackLog.Warn("PowerIcon", $"prefix big icon resolve failed: {ex.GetType().Name}: {ex.Message}");
			return true;
		}
	}
}
