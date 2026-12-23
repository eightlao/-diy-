using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace HextechRunesrzdiy180;

/// <summary>本机玩家进入和离开「神格」时的画面与音效，素材和节奏取自《杀戮尖塔》观者。</summary>
internal static class RzdiyDivinityFeedback
{
	private static RzdiyDivinityVfx? _vfx;

	/// <summary>只为本机玩家播放；队友进入神格时不影响自己的画面。</summary>
	public static void PlayEnter(Player player)
	{
		if (!LocalContext.IsMe(player) || NGame.Instance is not { } host)
		{
			return;
		}

		StopCurrent();
		try
		{
			_vfx = new RzdiyDivinityVfx
			{
				Name = nameof(RzdiyDivinityVfx),
				TopLevel = true,
				ZIndex = (int)RenderingServer.CanvasItemZMax,
				ProcessMode = Node.ProcessModeEnum.Always
			};
			host.AddChild(_vfx);
			_vfx.GlobalPosition = Vector2.Zero;
			_vfx.Begin(NCombatRoom.Instance?.GetCreatureNode(player.Creature));
		}
		catch (Exception exception)
		{
			PackLog.Warn("Divinity", $"Failed to play the divinity effect: {exception}");
		}
	}

	public static void Stop(Player? player)
	{
		if (LocalContext.IsMe(player))
		{
			StopCurrent();
		}
	}

	private static void StopCurrent()
	{
		if (_vfx != null && GodotObject.IsInstanceValid(_vfx))
		{
			_vfx.Stop();
		}

		_vfx = null;
	}
}
