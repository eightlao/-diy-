namespace HextechRunesrzdiy220;

/// <summary>按展示遗物查询本包敌方海克斯是否生效。</summary>
internal static class EnemyHexState
{
	private static Dictionary<Type, int>? _kindsByDisplayRelic;

	/// <summary>本局当前是否有 <typeparamref name="TDisplayRelic"/> 对应的敌方海克斯。</summary>
	internal static bool IsActive<TDisplayRelic>(IRunState? runState) where TDisplayRelic : RelicModel
	{
		return runState != null
			&& FindKind<TDisplayRelic>() is { } kind
			&& HextechInternals.GetActiveEnemyHexes(runState).Contains(kind);
	}

	/// <summary>编号对应的敌方海克斯是否由本包登记。</summary>
	internal static bool IsPackEnemyHex(int kind) => GetKinds().ContainsValue(kind);

	internal static int? FindKind<TDisplayRelic>() where TDisplayRelic : RelicModel
	{
		return GetKinds().TryGetValue(typeof(TDisplayRelic), out int kind) ? kind : null;
	}

	// 开局时登记早已结束，对应关系不再变化，只读一次。
	private static Dictionary<Type, int> GetKinds()
	{
		return _kindsByDisplayRelic ??= HextechInternals.GetEnemyHexDisplayRelics()
			.Where(static hex => hex.DisplayRelic.Assembly == typeof(EnemyHexState).Assembly)
			.ToDictionary(static hex => hex.DisplayRelic, static hex => hex.Kind);
	}
}
