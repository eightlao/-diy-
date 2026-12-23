namespace HextechRunesrzdiy180;

/// <summary>
/// 097 生不如死 与 098 死期将至 同时持有时的转换防环：
/// 097 把 Doom 转成 Poison，098 又把 Poison 转回 Doom；若各自 AfterModifying 不加隔离，会无限嵌套。
/// 在“由本转换触发的 Apply”期间置 AsyncLocal 标记，另一端 TryModify 直接放行原样数值（不转换），
/// 使每次玩家施加的原始 power 只转换一次：Doom→一半 Poison；Poison→3 倍 Doom。
/// </summary>
internal static class RzdiyHex097098Compatibility
{
	private static readonly System.Threading.AsyncLocal<bool> InConversion = new();

	internal static bool IsConverting => InConversion.Value;

	internal static IDisposable BeginConversion()
	{
		bool previous = InConversion.Value;
		InConversion.Value = true;
		return new ConversionScope(previous);
	}

	private sealed class ConversionScope(bool previous) : IDisposable
	{
		public void Dispose() => InConversion.Value = previous;
	}
}
