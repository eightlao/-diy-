namespace HextechRunesrzdiy220;

/// <summary>带“已持有剔除”的均匀无放回抽取。</summary>
/// <remarks>
/// 每次抽取前先从剩余池里剔除当前已持有的候选，再在剩余候选中按稳定随机等概率取一个。
/// 不设任何固定优先级或兜底顺序；若某件遗物在两次抽取之间被其他效果提前发放，它会被剔除，下一次仍从剩余候选里均匀补位。
/// 同一个池子顺序与同样的随机输入在各端得到相同结果（池子由调用方按 Id 排序）。
/// </remarks>
internal sealed class UniformDraw<T> where T : class
{
	private readonly List<T> _remaining;
	private readonly Func<int, int, int> _pickIndex;
	private int _picks;

	/// <param name="candidates">候选（调用方负责去重并固定顺序）。</param>
	/// <param name="pickIndex">给定（当前剩余数量, 已抽次数）返回下标；生产代码用稳定随机，测试可注入可控实现。</param>
	internal UniformDraw(IEnumerable<T> candidates, Func<int, int, int> pickIndex)
	{
		ArgumentNullException.ThrowIfNull(candidates);
		_remaining = candidates.ToList();
		_pickIndex = pickIndex ?? throw new ArgumentNullException(nameof(pickIndex));
	}

	internal int RemainingCount => _remaining.Count;

	internal int PickCount => _picks;

	/// <summary>剔除当前已持有项后，从剩余池里等概率抽一件；没有剩余项时返回 false。</summary>
	internal bool TryPick(Func<T, bool> isOwned, out T item)
	{
		ArgumentNullException.ThrowIfNull(isOwned);
		_remaining.RemoveAll(candidate => isOwned(candidate));
		if (_remaining.Count == 0)
		{
			item = default!;
			return false;
		}

		int index = _pickIndex(_remaining.Count, _picks);
		if ((uint)index >= (uint)_remaining.Count)
		{
			throw new InvalidOperationException($"UniformDraw picker returned {index} for {_remaining.Count} candidates.");
		}

		item = _remaining[index];
		_remaining.RemoveAt(index);
		_picks++;
		return true;
	}
}
