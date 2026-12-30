using Godot;
using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunesrzdiy220;

/// <summary>本包能力的图标。</summary>
/// <remarks>
/// 原版按能力 ID 从自己的图集取图，路径不可覆写；图集里没有时先写一条缺图警告，再返回占位图。
/// 后缀只能换掉结果，警告仍会在每次刷新时重复写入日志，因此对本包能力用跳过型前缀，其他能力交还原版。
/// </remarks>
internal static class PowerIconPatches
{
	private const string DivinityIconPath = PackAssets.PowerImages + "rzdiyDivinityPower.png";

	private static readonly Dictionary<Type, string> IconPaths = new()
	{
		[typeof(MetenoloneTemporaryStrengthPower)] = PackAssets.PowerImages + "metenoloneTemporaryStrengthPower.png",
		[typeof(OralMetenoloneTemporaryStrengthPower)] = PackAssets.PowerImages + "oralMetenoloneTemporaryStrengthPower.png",
		[typeof(OxymetholoneTemporaryStrengthPower)] = PackAssets.PowerImages + "oxymetholoneTemporaryStrengthPower.png",
		[typeof(WinstrolTemporaryStrengthPower)] = PackAssets.PowerImages + "winstrolTemporaryStrengthPower.png",
		[typeof(RzdiyMantraPower)] = PackAssets.PowerImages + "rzdiyMantraPower.png",
		[typeof(RzdiyDivinityPower)] = DivinityIconPath,
		[typeof(RzdiyHex129Power)] = PackAssets.CardImages + "sts1_heatsinks_art.png",
		[typeof(RzdiyHex135Power)] = PackAssets.PowerImages + "rzdiyFastingPower.png",
		[typeof(RzdiyPhantomKillerPower)] = PackAssets.PowerImages + "rzdiyPhantomKillerPower.png",
		// 一代「残暴」「研习」的能力图标（slaythespire.wiki.gg Icon_Brutality.png / Icon_Study.png，128×128）
		[typeof(RzdiyBrutalityPower)] = PackAssets.PowerImages + "rzdiyBrutalityPower.png",
		[typeof(RzdiyStudyPower)] = PackAssets.PowerImages + "rzdiyStudyPower.png",
		[typeof(RzdiyHex186EnemyPower)] = PackAssets.PowerImages + "rzdiyHex186LifeLinkPower.png",
		[typeof(RzdiyMarkPower)] = PackAssets.PowerImages + "rzdiyMarkPower.png",
	};

	// 保留引用，避免贴图在界面切换时被释放后反复载入。
	private static readonly Dictionary<string, Texture2D> Textures = new(StringComparer.Ordinal);

	/// <summary>供离线回归核对能力 → 图标路径映射（仅本包能力）。</summary>
	internal static string? IconPathFor(Type powerType)
	{
		return IconPaths.GetValueOrDefault(powerType);
	}

	/// <summary>本包能力的图标；其他能力返回 null。</summary>
	private static Texture2D? GetIcon(PowerModel power, bool big)
	{
		if (power.GetType().Assembly != typeof(PowerIconPatches).Assembly)
		{
			return null;
		}

		if (IconPaths.TryGetValue(power.GetType(), out string? path))
		{
			return Load(path);
		}

		return power switch
		{
			RzdiyPenNibPower => ModelDb.Relic<PenNib>().BigIcon,
			RzdiyLastingCandyPower => ModelDb.Relic<LastingCandy>().BigIcon,
			ITemporaryPower { InternallyAppliedPower: { } applied } => big ? applied.BigIcon : applied.Icon,

			// 其余都是只承载效果、不显示的能力，给一张现成的图，避免写缺图警告。
			_ => Load(DivinityIconPath)
		};
	}

	private static Texture2D? Load(string path)
	{
		if (!Textures.TryGetValue(path, out Texture2D? texture))
		{
			texture = ResourceLoader.Load<Texture2D>(path, null, ResourceLoader.CacheMode.Reuse);
			if (texture != null)
			{
				Textures[path] = texture;
			}
		}

		return texture;
	}

	[HarmonyPatch(typeof(PowerModel), nameof(PowerModel.Icon), MethodType.Getter)]
	[PackPatch("ui.power-icon", "本包能力的图标", Optional = true)]
	private static class IconPatch
	{
		[HarmonyPrefix]
		[HarmonyPriority(Priority.Low)]
		private static bool Prefix(PowerModel __instance, ref Texture2D __result)
		{
			if (GetIcon(__instance, big: false) is not { } icon)
			{
				return true;
			}

			__result = icon;
			return false;
		}
	}

	[HarmonyPatch(typeof(PowerModel), nameof(PowerModel.BigIcon), MethodType.Getter)]
	[PackPatch("ui.power-big-icon", "本包能力的图标", Optional = true)]
	private static class BigIconPatch
	{
		[HarmonyPrefix]
		[HarmonyPriority(Priority.Low)]
		private static bool Prefix(PowerModel __instance, ref Texture2D __result)
		{
			if (GetIcon(__instance, big: true) is not { } icon)
			{
				return true;
			}

			__result = icon;
			return false;
		}
	}
}
