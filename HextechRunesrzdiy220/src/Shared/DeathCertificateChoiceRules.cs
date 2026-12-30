using System.Text.Json.Nodes;

namespace HextechRunesrzdiy220;

/// <summary>死亡证明（010）选到替代海克斯后，修正上游 ChoiceHistory 的固定选择记录。</summary>
/// <remarks>
/// 上游在 RelicCmd.Obtain 之前先 RecordRuneChoice(selected=010)；010 会移除自己再发放 B，
/// 若记录仍写 010，ActRecovery/选择日志会把本幕当作未决（二/三幕 count 兜底也到不了当前幕），
/// 读档时可能重开选择或重发 010。这里把本幕当前玩家最后一条 selected=010 的记录改为 selected=B，
/// 并把 B 补进选项列表（RuneSelectionJournal 回退要求 Selected ∈ Options，且已见的候选由 options 派生）。
/// 纯 JSON 变换，便于离线单测；调用方只在“本幕选择进行中”时使用。
/// </remarks>
internal static class DeathCertificateChoiceRules
{
	internal const string RuneEntry = "RZDIY_HEX010_RUNE";

	internal static bool TryRewriteSelectedChoice(string? json, int actIndex, int playerSlot, string fromEntry, string toEntry, out string updated)
	{
		updated = json ?? string.Empty;
		if (string.IsNullOrWhiteSpace(json) || string.IsNullOrWhiteSpace(fromEntry) || string.IsNullOrWhiteSpace(toEntry))
		{
			return false;
		}

		JsonNode? root;
		try
		{
			root = JsonNode.Parse(json);
		}
		catch
		{
			return false;
		}

		if (root is not JsonArray records)
		{
			return false;
		}

		JsonObject? target = null;
		for (int i = records.Count - 1; i >= 0; i--)
		{
			if (records[i] is JsonObject record
				&& TryGetInt(record["actIndex"], out int recordAct) && recordAct == actIndex
				&& TryGetInt(record["playerSlot"], out int recordSlot) && recordSlot == playerSlot
				&& TryGetString(record["selected"], out string? selected) && selected == fromEntry)
			{
				target = record;
				break;
			}
		}

		if (target == null)
		{
			return false;
		}

		if (target["options"] is not JsonArray options)
		{
			options = [];
			target["options"] = options;
		}

		bool alreadyListed = false;
		foreach (JsonNode? option in options)
		{
			if (TryGetString(option, out string? entry) && entry == toEntry)
			{
				alreadyListed = true;
				break;
			}
		}

		if (!alreadyListed)
		{
			options.Add(toEntry);
		}

		target["selected"] = toEntry;
		updated = root.ToJsonString();
		return true;
	}

	private static bool TryGetInt(JsonNode? node, out int value)
	{
		value = 0;
		return node is JsonValue jsonValue && jsonValue.TryGetValue(out value);
	}

	private static bool TryGetString(JsonNode? node, out string? value)
	{
		value = null;
		return node is JsonValue jsonValue && jsonValue.TryGetValue(out value);
	}
}
