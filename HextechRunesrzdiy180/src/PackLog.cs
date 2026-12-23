using MegaCrit.Sts2.Core.Logging;

namespace HextechRunesrzdiy180;

internal static class PackLog
{
	private const int CallerSkipFrames = 3;

	internal static void Info(string tag, string message) => Log.Info(Format(tag, message), CallerSkipFrames);
	internal static void Warn(string tag, string message) => Log.Warn(Format(tag, message), CallerSkipFrames);
	internal static void Error(string tag, string message) => Log.Error(Format(tag, message), CallerSkipFrames);
	internal static string Format(string tag, string message) => $"[{ModInfo.Id}][{tag}] {message}";
}
