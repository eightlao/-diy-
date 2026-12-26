namespace HextechRunesrzdiy220;

internal static class ModInfo
{
	public const string Id = "HextechRunesrzdiy220";

	public static string TargetGameVersion { get; } =
		typeof(ModInfo).Assembly
			.GetCustomAttributes<AssemblyMetadataAttribute>()
			.FirstOrDefault(static attribute => attribute.Key == "HextechRzdiy220CompatibilityTarget")
			?.Value
		?? "unknown";
}
