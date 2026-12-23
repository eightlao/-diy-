namespace HextechRunesrzdiy180;

/// <summary>回合内每当你获得一点能量，抽一张牌</summary>
public sealed partial class RzdiyHex091Rune : RzdiyHexBatchRune
{
	protected override bool IsRoleAllowed(Player player) => true;

	// 原版没有「获得能量后」的模型 Hook（AfterModifyingEnergyGain 只在 ModifyEnergyGain 改了整数部分时才会被调到），
	// 因此用 Harmony Postfix 包住 PlayerCmd.GainEnergy 的返回任务，在原 GainEnergy 完成后按能量实际增量抽牌。
	[HarmonyPatch(typeof(PlayerCmd), nameof(PlayerCmd.GainEnergy), typeof(decimal), typeof(Player))]
	[PackPatch("rzdiy-hex091.energy-draw", "功能饮料", Hexes = [typeof(RzdiyHex091Rune)])]
	private static class EnergyGainDrawPatch
	{
		// 2026-12-22 round127：功能饮料（获得能量→抽等量牌）× 纯粹主义者（回合内抽牌→获得等量能量）会互喂成
		// 递归：GainEnergy→AfterGainAsync→Draw→Purist 拦抽牌→AfterPreventingDraw→GainEnergy→…，无限嵌套卡死。
		// 用 AsyncLocal 记「当前这条获得能量→抽牌」嵌套深度：只有再次进入（depth≥1）才算递归。
		// 递归命中时立刻停止继续抽牌，以受抑制的 GainEnergy 给玩家 99 能量（跳过本符文自己的后续抽牌），
		// 保留能量获得修正/其它监听；抑制标仅包在本次 GainEnergy 外，finally 还原，不泄漏到正常流程。
		private const int MaxEnergyDrawNesting = 1;
		private const decimal RecursionCompensationEnergy = 99m;
		private static readonly AsyncLocal<int> EnergyDrawNesting = new();
		private static readonly AsyncLocal<ulong> EnergyDrawOwnerNetId = new();
		private static readonly AsyncLocal<bool> SuppressEnergyDraw = new();

		private sealed class GainState
		{
			public Player Player = null!;
			public int EnergyBefore;
		}

		[HarmonyPrefix]
		private static void Prefix(Player player, out GainState? __state)
		{
			__state = null;
			if (SuppressEnergyDraw.Value
				|| player.Creature.IsDead
				|| player.PlayerCombatState == null
				|| player.Creature.CombatState == null
				|| player.Creature.CombatState.CurrentSide != CombatSide.Player
				|| CombatManager.Instance?.IsInProgress != true
				|| player.GetRelic<RzdiyHex091Rune>() is not { } rune
				|| rune.Owner != player)
			{
				return;
			}

			__state = new GainState { Player = player, EnergyBefore = player.PlayerCombatState.Energy };
		}

		[HarmonyPostfix]
		private static void Postfix(GainState? __state, ref Task __result)
		{
			if (__state != null)
			{
				__result = AfterGainAsync(__result, __state);
			}
		}

		private static async Task AfterGainAsync(Task original, GainState state)
		{
			await original;
			Player player = state.Player;
			if (player.Creature.IsDead || player.PlayerCombatState == null)
			{
				return;
			}

			int gained = player.PlayerCombatState.Energy - state.EnergyBefore;
			if (gained <= 0)
			{
				return;
			}

			// 按玩家 NetId 分桶：同一异步流里若另一名玩家合法获得能量，不应继承 A 的嵌套深度。
			int nesting = EnergyDrawOwnerNetId.Value == player.NetId ? EnergyDrawNesting.Value : 0;
			if (nesting >= MaxEnergyDrawNesting)
			{
				PackLog.Warn("RzdiyHex091", $"energy->draw recursion detected: nesting={nesting} player={player.NetId} gained={gained}; stop recursion and grant +{RecursionCompensationEnergy} energy.");
				await GrantRecursionCompensationAsync(player);
				return;
			}

			ulong previousOwner = EnergyDrawOwnerNetId.Value;
			int previousNesting = EnergyDrawNesting.Value;
			EnergyDrawOwnerNetId.Value = player.NetId;
			EnergyDrawNesting.Value = nesting + 1;
			try
			{
				await CardPileCmd.Draw(new BlockingPlayerChoiceContext(), gained, player, fromHandDraw: false);
			}
			finally
			{
				EnergyDrawNesting.Value = previousNesting;
				EnergyDrawOwnerNetId.Value = previousOwner;
			}
		}

		private static async Task GrantRecursionCompensationAsync(Player player)
		{
			bool previous = SuppressEnergyDraw.Value;
			SuppressEnergyDraw.Value = true;
			try
			{
				await PlayerCmd.GainEnergy(RecursionCompensationEnergy, player);
				PackLog.Info("RzdiyHex091", $"recursion stopped; granted +{RecursionCompensationEnergy} energy to player={player.NetId}; energyNow={player.PlayerCombatState?.Energy}");
			}
			catch (Exception ex)
			{
				PackLog.Warn("RzdiyHex091", $"recursion compensation grant failed: {ex.GetType().Name}: {ex.Message}");
			}
			finally
			{
				SuppressEnergyDraw.Value = previous;
			}
		}
	}
}
