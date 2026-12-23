using Godot;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Saves;

namespace HextechRunesrzdiy180;

/// <summary>「神格」的画面：进入时屏幕边缘闪光并射出光线，持续期间角色周围浮现眼睛和光晕。</summary>
/// <remarks>
/// 本工程不使用 Godot 的 C# 源生成器，引擎不会回调这个节点的 _Ready、_Process、_Draw，
/// 所以由 <see cref="Begin"/> 手动初始化，再等待每帧信号自己推进，画面全部用 Sprite2D 子节点。
/// 数值照《杀戮尖塔》的 DivinityStance 及其四种粒子。
/// </remarks>
internal sealed partial class RzdiyDivinityVfx : Node2D
{
	private const string LogScope = "Divinity";
	private const float BaseViewportHeight = 1080f;
	private const float MaxFrameSeconds = 0.1f;

	private const float BorderFadeInSeconds = 0.1f;
	private const float BorderSeconds = 1f;
	private const float EyeIntervalSeconds = 0.2f;
	private const float AuraSeconds = 1.5f;
	private const float AuraFadeInSeconds = 0.5f;
	private const float AuraMaxAlpha = 0.3f;
	private const int RayCount = 20;
	private const float RaySeconds = 0.5f;

	private static readonly Color Pink = new(1f, 0.68f, 0.78f);

	/// <summary>眼睛睁开再闭上的过程：剩余时间比例高于 Above 时用第 Frame 张图，并向下偏移 Drop。</summary>
	private static readonly (float Above, int Frame, float Drop)[] EyeFrames =
	[
		(0.85f, 0, 12f),
		(0.8f, 1, 8f),
		(0.75f, 2, 4f),
		(0.7f, 3, 3f),
		(0.65f, 4, 3f),
		(0.6f, 5, 3f),
		(0.55f, 6, 3f),
		(0.38f, 5, 3f),
		(0.3f, 4, 3f),
		(0.25f, 3, 3f),
		(0.2f, 2, 4f),
		(0.15f, 1, 8f),
		(float.NegativeInfinity, 0, 12f)
	];

	private abstract class Particle(Sprite2D sprite, float seconds)
	{
		public Sprite2D Sprite { get; } = sprite;
		public float Seconds { get; } = seconds;
		public float Age { get; set; }
		public float Remaining => Seconds - Age;
	}

	private sealed class Eye(Sprite2D sprite, float seconds, Vector2 center) : Particle(sprite, seconds)
	{
		public Vector2 Center { get; } = center;
	}

	private sealed class Aura(Sprite2D sprite, float spin) : Particle(sprite, AuraSeconds)
	{
		public float Spin { get; } = spin;
	}

	private sealed class Ray(Sprite2D sprite, float delay, Vector2 origin, Vector2 travel, float scale) : Particle(sprite, delay + RaySeconds)
	{
		public Vector2 Origin { get; } = origin;
		public Vector2 Travel { get; } = travel;
		public float Scale { get; } = scale;
	}

	// 只影响画面，不能动用对局的随机数。
	private readonly Random _random = new();
	private readonly CanvasItemMaterial _additive = new() { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
	private readonly List<Particle> _particles = [];
	private readonly List<Texture2D> _eyeTextures = [];

	private Texture2D? _auraTexture;
	private Sprite2D? _border;
	private AudioStreamPlayer? _loopPlayer;
	private Vector2 _center = new(320f, 560f);
	private Vector2 _bodySize = new(200f, 300f);
	private float _scale = 1f;
	private float _age;
	private float _nextEye;
	private float _nextAura;
	private bool _auraClockwise;
	private bool _stopping;

	/// <summary>加入场景树之后调用一次。</summary>
	public void Begin(NCreature? creature)
	{
		if (creature != null)
		{
			_center = creature.VfxSpawnPosition;
			_bodySize = creature.Hitbox.Size;
		}

		Vector2 viewport = GetViewport().GetVisibleRect().Size;
		_scale = Mathf.Max(0.1f, viewport.Y / BaseViewportHeight);
		_auraTexture = LoadTexture("bigBlur");
		for (int i = 0; i < 7; i++)
		{
			if (LoadTexture($"eye{i}") is { } eye)
			{
				_eyeTextures.Add(eye);
			}
		}

		if (LoadTexture("borderGlow2") is { } border)
		{
			_border = AddSprite(border, viewport / 2f);
			_border.Scale = viewport / border.GetSize();
			_border.Modulate = Colors.Transparent;
		}

		if (LoadTexture("strikeLine2") is { } ray)
		{
			AddRays(ray);
		}

		float volume = Math.Clamp(SaveManager.Instance.SettingsSave.VolumeSfx, 0f, 1f);
		PlaySound("sts1_divinity_enter.ogg", volume, loop: false);
		_loopPlayer = PlaySound("sts1_divinity_loop.ogg", volume, loop: true);
		_ = RunAsync();
	}

	/// <summary>停止循环音效和新的粒子；已有的粒子播完后节点自行释放。</summary>
	public void Stop()
	{
		_stopping = true;
		_loopPlayer?.Stop();
	}

	private async Task RunAsync()
	{
		try
		{
			ulong last = Time.GetTicksMsec();
			while (true)
			{
				await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
				if (!IsInstanceValid(this) || !IsInsideTree())
				{
					return;
				}

				ulong now = Time.GetTicksMsec();
				float delta = Math.Min((now - last) / 1000f, MaxFrameSeconds);
				last = now;
				if (!Advance(delta))
				{
					QueueFree();
					return;
				}
			}
		}
		catch (Exception exception)
		{
			// 没有人等待这个循环，异常只能在这里记录。
			PackLog.Warn(LogScope, $"The divinity effect stopped early: {exception}");
			if (IsInstanceValid(this))
			{
				QueueFree();
			}
		}
	}

	/// <returns>还有内容要播放时返回 true。</returns>
	private bool Advance(float delta)
	{
		_age += delta;
		UpdateBorder();
		if (!_stopping)
		{
			SpawnParticles(delta);
		}

		for (int i = _particles.Count - 1; i >= 0; i--)
		{
			Particle particle = _particles[i];
			particle.Age += delta;
			if (particle.Remaining <= 0f)
			{
				particle.Sprite.QueueFree();
				_particles.RemoveAt(i);
				continue;
			}

			switch (particle)
			{
				case Eye eye:
					UpdateEye(eye);
					break;
				case Aura aura:
					UpdateAura(aura, delta);
					break;
				case Ray ray:
					UpdateRay(ray);
					break;
			}
		}

		return !_stopping || _particles.Count > 0 || _age < BorderSeconds;
	}

	private void SpawnParticles(float delta)
	{
		_nextEye -= delta;
		while (_nextEye <= 0f)
		{
			AddEye();
			_nextEye += EyeIntervalSeconds;
		}

		_nextAura -= delta;
		while (_nextAura <= 0f)
		{
			AddAura();
			_nextAura += RandomRange(0.45f, 0.55f);
		}
	}

	private void AddEye()
	{
		if (_eyeTextures.Count != 7)
		{
			return;
		}

		float size = RandomRange(1f, 1.5f);
		Vector2 center = _center + new Vector2(
			RandomRange(-_bodySize.X / 2f - 50f * _scale, _bodySize.X / 2f + 50f * _scale),
			RandomRange(-_bodySize.Y / 2f + 10f * _scale, _bodySize.Y / 2f - 20f * _scale));
		Sprite2D sprite = AddSprite(_eyeTextures[0], center);
		sprite.RotationDegrees = RandomRange(6f, 12f) * (center.X > _center.X ? -1f : 1f);
		sprite.Scale = Vector2.One * size * _scale;
		sprite.Modulate = new Color(RandomRange(0.8f, 1f), RandomRange(0.5f, 0.7f), RandomRange(0.8f, 1f), 0f);
		_particles.Add(new Eye(sprite, size + 0.8f, center));
	}

	private void AddAura()
	{
		if (_auraTexture == null)
		{
			return;
		}

		Vector2 center = _center + new Vector2(
			RandomRange(-_bodySize.X / 16f, _bodySize.X / 16f),
			RandomRange(-_bodySize.Y / 16f, _bodySize.Y / 12f));
		Sprite2D sprite = AddSprite(_auraTexture, center);
		sprite.RotationDegrees = RandomRange(0f, 360f);
		sprite.Scale = Vector2.One * _scale;
		sprite.Modulate = new Color(RandomRange(0.6f, 0.7f), RandomRange(0f, 0.1f), RandomRange(0.6f, 0.7f), 0f);

		// 相邻两团光晕反向旋转。
		_auraClockwise = !_auraClockwise;
		_particles.Add(new Aura(sprite, RandomRange(0f, 40f) * (_auraClockwise ? 1f : -1f)));
	}

	private void AddRays(Texture2D texture)
	{
		for (int i = 0; i < RayCount; i++)
		{
			float angle = RandomRange(0f, Mathf.Tau);
			Vector2 origin = _center + new Vector2(RandomRange(-10f, 10f), RandomRange(-10f, 10f)) * _scale;
			Vector2 travel = Vector2.FromAngle(angle) * RandomRange(800f, 1200f) * _scale;
			Sprite2D sprite = AddSprite(texture, origin);
			sprite.Rotation = angle;
			sprite.Visible = false;
			_particles.Add(new Ray(sprite, RandomRange(0f, 0.4f), origin, travel, RandomRange(4f, 5f) * _scale));
		}
	}

	private void UpdateBorder()
	{
		if (_border == null)
		{
			return;
		}

		float fadeOut = 1f - Math.Clamp((_age - BorderFadeInSeconds) / (BorderSeconds - BorderFadeInSeconds), 0f, 1f);
		float alpha = _age < BorderFadeInSeconds ? Smooth(_age / BorderFadeInSeconds) : fadeOut * fadeOut;
		_border.Visible = _age < BorderSeconds;
		_border.Modulate = new Color(Pink, alpha);
	}

	private void UpdateEye(Eye eye)
	{
		float ratio = eye.Remaining / eye.Seconds;
		(_, int frame, float drop) = EyeFrames.First(step => ratio > step.Above);
		eye.Sprite.Texture = _eyeTextures[frame];
		eye.Sprite.Position = eye.Center + new Vector2(0f, drop * _scale);

		// 前半段淡入，后半段淡出。
		SetAlpha(eye.Sprite, Smooth(1f - Math.Abs(ratio * 2f - 1f)));
	}

	private static void UpdateAura(Aura aura, float delta)
	{
		aura.Sprite.RotationDegrees += aura.Spin * delta;
		float progress = aura.Age < AuraFadeInSeconds
			? aura.Age / AuraFadeInSeconds
			: aura.Remaining / (AuraSeconds - AuraFadeInSeconds);
		SetAlpha(aura.Sprite, AuraMaxAlpha * Smooth(progress));
	}

	/// <summary>光线从远处收向角色，同时缩小、变淡。</summary>
	private static void UpdateRay(Ray ray)
	{
		ray.Sprite.Visible = ray.Remaining < RaySeconds;
		float remaining = Math.Clamp(ray.Remaining / RaySeconds, 0f, 1f);
		ray.Sprite.Position = ray.Origin + ray.Travel * Mathf.Lerp(0.02f, 0.95f, remaining * remaining);
		ray.Sprite.Scale = Vector2.One * ray.Scale * (ray.Remaining + 0.1f);
		ray.Sprite.Modulate = new Color(Pink, remaining * remaining * remaining);
	}

	private Sprite2D AddSprite(Texture2D texture, Vector2 position)
	{
		Sprite2D sprite = new() { Texture = texture, Material = _additive, Position = position };
		AddChild(sprite);
		return sprite;
	}

	private AudioStreamPlayer? PlaySound(string file, float volume, bool loop)
	{
		if (ResourceLoader.Load<AudioStream>(PackAssets.DivinityAudio + file) is not { } stream)
		{
			PackLog.Warn(LogScope, $"Missing sound: {file}");
			return null;
		}

		if (stream is AudioStreamOggVorbis ogg)
		{
			ogg.Loop = loop;
		}

		AudioStreamPlayer player = new() { Stream = stream, Bus = "Master", VolumeLinear = volume };
		AddChild(player);
		player.Play();
		return player;
	}

	private static Texture2D? LoadTexture(string name)
	{
		Texture2D? texture = ResourceLoader.Load<Texture2D>($"{PackAssets.DivinityImages}sts1_divinity_{name}.png");
		if (texture == null)
		{
			PackLog.Warn(LogScope, $"Missing texture: {name}");
		}

		return texture;
	}

	private static void SetAlpha(Sprite2D sprite, float alpha)
	{
		sprite.Modulate = new Color(sprite.Modulate, alpha);
	}

	private float RandomRange(float min, float max)
	{
		return min + (float)_random.NextDouble() * (max - min);
	}

	/// <summary>五次平滑曲线，与《杀戮尖塔》粒子的淡入淡出相同。</summary>
	private static float Smooth(float value)
	{
		float t = Math.Clamp(value, 0f, 1f);
		return t * t * t * (t * (t * 6f - 15f) + 10f);
	}
}
