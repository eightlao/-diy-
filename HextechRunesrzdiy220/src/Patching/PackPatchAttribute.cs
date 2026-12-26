namespace HextechRunesrzdiy220;

/// <summary>补丁类元数据，供 <see cref="PackPatcher"/> 应用与汇报。</summary>
/// <remarks>
/// <list type="bullet">
/// <item>目标由 <c>[HarmonyPatch]</c> 声明，或由类内 <c>static void Apply(Harmony)</c> 动态安装（失败必须抛异常）。</item>
/// <item><see cref="Id"/> 稳定且唯一，日志与补丁清单都按它定位。</item>
/// <item><see cref="Feature"/> 是玩家看得到的功能名，失败时日志按它归因。</item>
/// </list>
/// </remarks>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
internal sealed class PackPatchAttribute : Attribute
{
	public PackPatchAttribute(string id, string feature)
	{
		Id = id;
		Feature = feature;
	}

	public string Id { get; }

	public string Feature { get; }

	/// <summary>依赖本补丁的海克斯；补丁失败时逐个点名。</summary>
	public Type[] Hexes { get; init; } = [];

	/// <summary>目标可能不存在，或失败只影响显示；未能安装时记 Info。</summary>
	public bool Optional { get; init; }

	/// <summary>补丁照抄了原版方法的内部步骤，目标的 IL 由离线检查冻结，原版改动时要重新核对。</summary>
	public bool CopiesVanillaLogic { get; init; }
}
