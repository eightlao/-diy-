using System.Reflection;

namespace HextechRunesrzdiy180;

internal static class ModInfo
{
	public const string Id = "HextechRunesrzdiy180";

	public static string TargetGameVersion { get; } =
		typeof(ModInfo).Assembly
			.GetCustomAttributes<AssemblyMetadataAttribute>()
			.FirstOrDefault(static attribute => attribute.Key == "HextechRzdiy180CompatibilityTarget")
			?.Value
		?? "unknown";
}
