using Godot;

namespace HextechRunesrzdiy180;

/// <summary>
/// 009「神格」进入时的原版反馈（StS1 观者 Divinity）。
/// 音效直接使用 StS1 原文件：STANCE_ENTER_DIVINITY = STS_SFX_Watcher-Divinity_v3.ogg；
/// STANCE_LOOP_DIVINITY = STS_SFX_Watcher-DivinityLoop_v2.ogg。
/// 视觉直接使用 StS1 vfx.atlas 的原始贴图：borderGlow2、combat/stance/eye0..6、exhaust/bigBlur、combat/strikeLine2。
/// 行为镜像 StS1 DivinityStance.onEnterStance：enter 音效 + 循环音效 + BorderFlashEffect(PINK) + 20 枚 StanceChangeParticle + 每 0.2s/Eye + 0.45-0.55s/Aura。
///
/// 注意：本工程由 csc 直接编译，没有 Godot C# source generator，Node 的 _Ready/_Process/_Draw 虚方法不会被引擎回调。
/// 因此 VFX 在 Begin() 里手动初始化，用 async ToSignal(ProcessFrame) 自己驱动每帧更新，
/// 全部视觉使用 Sprite2D 子节点（不再依赖 _Draw）。
/// </summary>
internal static class RzdiyDivinityFeedback
{
	private static RzdiyDivinityVfx? _vfx;

	public static void PlayEnter(Player? player)
	{
		if (player == null || !MegaCrit.Sts2.Core.Context.LocalContext.IsMe(player))
		{
			return;
		}

		try
		{
			if (_vfx != null && GodotObject.IsInstanceValid(_vfx))
			{
				_vfx.Stop();
			}

			var creatureNode = MegaCrit.Sts2.Core.Nodes.Rooms.NCombatRoom.Instance?.GetCreatureNode(player.Creature);
			Vector2 center = creatureNode?.VfxSpawnPosition ?? new Vector2(320f, 560f);
			Vector2 hitbox = creatureNode?.Hitbox?.Size ?? new Vector2(200f, 300f);

			RzdiyDivinityVfx vfx = new()
			{
				Name = "RzdiyDivinityFeedbackVfx",
				TopLevel = true,
				ZIndex = 4096,
				ProcessMode = Node.ProcessModeEnum.Always
			};
			vfx.Configure(center, hitbox);

			Node? host = MegaCrit.Sts2.Core.Nodes.NGame.Instance ?? (Node?)MegaCrit.Sts2.Core.Nodes.Rooms.NCombatRoom.Instance;
			if (host == null)
			{
				vfx.QueueFree();
				return;
			}

			host.AddChild(vfx);
			vfx.GlobalPosition = Vector2.Zero;
			_vfx = vfx;
			vfx.Begin();
			HextechRunesrzdiy180.PackLog.Info("Rzdiy009Divinity", "StS1 divinity feedback started.");
		}
		catch (Exception ex)
		{
			HextechRunesrzdiy180.PackLog.Warn("Rzdiy009Divinity", $"PlayEnter failed: {ex.GetType().Name}: {ex.Message}");
		}
	}

	public static void Stop()
	{
		try
		{
			if (_vfx != null && GodotObject.IsInstanceValid(_vfx))
			{
				_vfx.Stop();
			}
		}
		catch (Exception ex)
		{
			HextechRunesrzdiy180.PackLog.Warn("Rzdiy009Divinity", $"Stop failed: {ex.GetType().Name}: {ex.Message}");
		}
		_vfx = null;
	}
}
