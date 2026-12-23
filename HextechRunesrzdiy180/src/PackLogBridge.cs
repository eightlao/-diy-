using MegaCrit.Sts2.Core.Logging;

namespace HextechRunes;

internal static class HextechLog
{
	internal static void Info(string tag, string message) => Log.Info($"[HextechRunesrzdiy180][{tag}] {message}");
	internal static void Warn(string tag, string message) => Log.Warn($"[HextechRunesrzdiy180][{tag}] {message}");
	internal static void Error(string tag, string message) => Log.Error($"[HextechRunesrzdiy180][{tag}] {message}");
}
