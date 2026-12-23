using Godot;

namespace HextechRunesrzdiy180;

internal sealed partial class RzdiyDivinityVfx : Node2D
{
	private const string ImageRoot = "res://HextechRunesrzdiy180/images/divinity/";
	private const string EnterSfxPath = "res://HextechRunesrzdiy180/audio/divinity/sts1_divinity_enter.ogg";
	private const string LoopSfxPath = "res://HextechRunesrzdiy180/audio/divinity/sts1_divinity_loop.ogg";
	private const float DivinityBaseHeight = 1080f;

	private sealed class EyeParticle
	{
		public float Age;
		public float StartingDuration;
		public float Scale;
		public float Rotation;
		public Vector2 Center;
		public Color Color;
		public Sprite2D? Sprite;
	}

	private sealed class AuraParticle
	{
		public float Age;
		public const float StartingDuration = 1.5f;
		public float Rotation;
		public float RotationVelocity;
		public Vector2 Center;
		public Color Color;
		public Sprite2D? Sprite;
	}

	private sealed class BurstParticle
	{
		public float Age;
		public float Delay;
		public float Angle;
		public float ScaleOffset;
		public float Distance;
		public Vector2 Origin;
		public Color Color;
		public Sprite2D? Sprite;
	}

	private readonly Texture2D?[] _eyes = new Texture2D?[7];
	private Texture2D? _border;
	private Texture2D? _aura;
	private Texture2D? _strike;
	private readonly List<EyeParticle> _eyeParticles = [];
	private readonly List<AuraParticle> _auraParticles = [];
	private readonly List<BurstParticle> _burstParticles = [];
	private readonly Random _rng = new();
	private CanvasItemMaterial? _additive;
	private Sprite2D? _borderSprite;

	private Vector2 _center = new(320f, 560f);
	private Vector2 _hitbox = new(200f, 300f);
	private Vector2 _viewport = new(1280f, 720f);
	private float _screenScale = 1f;
	private float _elapsed;
	private float _borderAge;
	private float _nextEyeAge;
	private float _nextAuraAge;
	private float _auraToggle;
	private bool _stopped;
	private bool _started;
	private ulong _lastTicks;
	private AudioStreamPlayer? _enterPlayer;
	private AudioStreamPlayer? _loopPlayer;

	public void Configure(Vector2 center, Vector2 hitbox)
	{
		_center = center;
		_hitbox = hitbox;
	}

	/// <summary>由 RzdiyDivinityFeedback.PlayEnter 在 AddChild 之后手动调用（不能依赖引擎自动 _Ready）。</summary>
	public void Begin()
	{
		if (_started) return;
		_started = true;
		try
		{
			_additive = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
			_viewport = GetViewport().GetVisibleRect().Size;
			_screenScale = Mathf.Max(0.1f, _viewport.Y / DivinityBaseHeight);
			for (int i = 0; i < _eyes.Length; i++) _eyes[i] = ResourceLoader.Load<Texture2D>($"{ImageRoot}sts1_divinity_eye{i}.png");
			_border = ResourceLoader.Load<Texture2D>($"{ImageRoot}sts1_divinity_borderGlow2.png");
			_aura = ResourceLoader.Load<Texture2D>($"{ImageRoot}sts1_divinity_bigBlur.png");
			_strike = ResourceLoader.Load<Texture2D>($"{ImageRoot}sts1_divinity_strikeLine2.png");
			if (_border == null || _aura == null || _strike == null || _eyes.Any(static e => e == null))
			{
				HextechRunesrzdiy180.PackLog.Warn("Rzdiy009Divinity", "Some StS1 Divinity vfx textures failed to load.");
			}

			if (_border != null)
			{
				Vector2 texSize = new(_border.GetWidth(), _border.GetHeight());
				_borderSprite = new Sprite2D
				{
					Texture = _border,
					Centered = true,
					Material = _additive,
					Position = _viewport / 2f,
					Scale = _viewport / texSize,
					Modulate = new Color(1f, 0.68f, 0.78f, 0f)
				};
				AddChild(_borderSprite);
			}

			SpawnBurst();
			SetupAudio();
			_lastTicks = Time.GetTicksMsec();
			_ = LoopAsync();
		}
		catch (Exception ex)
		{
			HextechRunesrzdiy180.PackLog.Warn("Rzdiy009Divinity", $"Begin failed: {ex.GetType().Name}: {ex.Message}");
		}
	}

	public void Stop()
	{
		if (_stopped) return;
		_stopped = true;
		if (_loopPlayer != null && GodotObject.IsInstanceValid(_loopPlayer)) _loopPlayer.Stop();
	}

	private async Task LoopAsync()
	{
		try
		{
			while (true)
			{
				if (!GodotObject.IsInstanceValid(this)) return;
				await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
				if (!GodotObject.IsInstanceValid(this)) return;
				ulong now = Time.GetTicksMsec();
				float dt = (now - _lastTicks) / 1000f;
				_lastTicks = now;
				if (dt < 0f) dt = 0f;
				if (dt > 0.1f) dt = 0.1f;
				if (Step(dt))
				{
					QueueFree();
					return;
				}
			}
		}
		catch (Exception ex)
		{
			HextechRunesrzdiy180.PackLog.Warn("Rzdiy009Divinity", $"Loop failed: {ex.GetType().Name}: {ex.Message}");
		}
	}

	private void SetupAudio()
	{
		try
		{
			float volume = Math.Clamp(MegaCrit.Sts2.Core.Saves.SaveManager.Instance?.SettingsSave?.VolumeSfx ?? 1f, 0f, 1f);
			_enterPlayer = new AudioStreamPlayer { Name = "DivinityEnterSfx", Bus = "Master", ProcessMode = Node.ProcessModeEnum.Always, VolumeLinear = volume };
			AddChild(_enterPlayer);
			AudioStream? enter = ResourceLoader.Load<AudioStream>(EnterSfxPath);
			if (enter != null) { _enterPlayer.Stream = enter; _enterPlayer.Play(); }
			else HextechRunesrzdiy180.PackLog.Warn("Rzdiy009Divinity", "Divinity enter SFX failed to load.");

			_loopPlayer = new AudioStreamPlayer { Name = "DivinityLoopSfx", Bus = "Master", ProcessMode = Node.ProcessModeEnum.Always, VolumeLinear = volume };
			AddChild(_loopPlayer);
			AudioStream? loop = ResourceLoader.Load<AudioStream>(LoopSfxPath);
			if (loop is AudioStreamOggVorbis ogg) ogg.Loop = true;
			if (loop != null) { _loopPlayer.Stream = loop; _loopPlayer.Play(); }
			else HextechRunesrzdiy180.PackLog.Warn("Rzdiy009Divinity", "Divinity loop SFX failed to load.");
		}
		catch (Exception ex)
		{
			HextechRunesrzdiy180.PackLog.Warn("Rzdiy009Divinity", $"SetupAudio failed: {ex.GetType().Name}: {ex.Message}");
		}
	}

	private bool Step(float dt)
	{
		_elapsed += dt;
		_borderAge += dt;
		if (_borderSprite != null)
		{
			float alpha = _borderAge < 0.1f ? Ease(_borderAge * 10f) : 1f - EaseIn((_borderAge - 0.1f) / 0.9f);
			_borderSprite.Visible = _borderAge < 1f;
			_borderSprite.Modulate = new Color(1f, 0.68f, 0.78f, Math.Clamp(alpha, 0f, 1f));
		}

		if (!_stopped)
		{
			_nextEyeAge -= dt;
			while (_nextEyeAge <= 0f) { SpawnEye(); _nextEyeAge += 0.2f; }
			_nextAuraAge -= dt;
			while (_nextAuraAge <= 0f) { SpawnAura(); _nextAuraAge += RandomRange(0.45f, 0.55f); }
		}

		for (int i = _eyeParticles.Count - 1; i >= 0; i--)
		{
			EyeParticle e = _eyeParticles[i];
			e.Age += dt;
			if (e.Age >= e.StartingDuration) { FreeSprite(e.Sprite); _eyeParticles.RemoveAt(i); continue; }
			UpdateEye(e);
		}
		for (int i = _auraParticles.Count - 1; i >= 0; i--)
		{
			AuraParticle a = _auraParticles[i];
			a.Age += dt;
			a.Rotation += dt * a.RotationVelocity;
			if (a.Age >= AuraParticle.StartingDuration) { FreeSprite(a.Sprite); _auraParticles.RemoveAt(i); continue; }
			UpdateAura(a);
		}
		for (int i = _burstParticles.Count - 1; i >= 0; i--)
		{
			BurstParticle b = _burstParticles[i];
			b.Age += dt;
			if (b.Age >= b.Delay + 0.5f) { FreeSprite(b.Sprite); _burstParticles.RemoveAt(i); continue; }
			UpdateBurst(b);
		}

		return _stopped && _eyeParticles.Count == 0 && _auraParticles.Count == 0 && _burstParticles.Count == 0 && _borderAge >= 1f;
	}

	private static void FreeSprite(Sprite2D? sprite)
	{
		if (sprite != null && GodotObject.IsInstanceValid(sprite)) sprite.QueueFree();
	}

	private float RandomRange(float min, float max) => min + (float)_rng.NextDouble() * (max - min);

	private void SpawnEye()
	{
		if (_eyes[0] == null) return;
		float s = RandomRange(1.0f, 1.5f);
		float x = _center.X + RandomRange(-_hitbox.X / 2f - 50f * _screenScale, _hitbox.X / 2f + 50f * _screenScale);
		float y = _center.Y + RandomRange(-_hitbox.Y / 2f + 10f * _screenScale, _hitbox.Y / 2f - 20f * _screenScale);
		float rotation = RandomRange(6f, 12f) * (x > _center.X ? -1f : 1f) * Mathf.DegToRad(1f);
		var p = new EyeParticle { Age = 0f, StartingDuration = s + 0.8f, Scale = s * _screenScale, Rotation = rotation, Center = new Vector2(x, y), Color = new Color(RandomRange(0.8f, 1f), RandomRange(0.5f, 0.7f), RandomRange(0.8f, 1f), 0f) };
		p.Sprite = new Sprite2D { Texture = _eyes[0], Centered = true, Material = _additive };
		AddChild(p.Sprite);
		_eyeParticles.Add(p);
	}

	private void SpawnAura()
	{
		if (_aura == null) return;
		_auraToggle = -_auraToggle;
		float rotation = RandomRange(0f, 360f) * Mathf.DegToRad(1f);
		var p = new AuraParticle
		{
			Age = 0f,
			Rotation = rotation,
			RotationVelocity = (_auraToggle > 0f ? RandomRange(0f, 40f) : RandomRange(0f, -40f)) * Mathf.DegToRad(1f),
			Center = new Vector2(_center.X + RandomRange(-_hitbox.X / 16f, _hitbox.X / 16f), _center.Y + RandomRange(-_hitbox.Y / 16f, _hitbox.Y / 12f)),
			Color = new Color(RandomRange(0.6f, 0.7f), RandomRange(0f, 0.1f), RandomRange(0.6f, 0.7f), 0f)
		};
		p.Sprite = new Sprite2D { Texture = _aura, Centered = true, Material = _additive };
		AddChild(p.Sprite);
		_auraParticles.Add(p);
	}

	private void SpawnBurst()
	{
		if (_strike == null) return;
		for (int i = 0; i < 20; i++)
		{
			var p = new BurstParticle
			{
				Age = 0f,
				Delay = RandomRange(0f, 0.4f),
				Angle = RandomRange(0f, 360f) * Mathf.DegToRad(1f),
				ScaleOffset = RandomRange(4f, 5f),
				Distance = RandomRange(800f, 1200f) * _screenScale,
				Origin = new Vector2(_center.X + RandomRange(-10f, 10f) * _screenScale, _center.Y + RandomRange(-10f, 10f) * _screenScale),
				Color = new Color(1f, 0.68f, 0.78f, 1f)
			};
			p.Sprite = new Sprite2D { Texture = _strike, Centered = true, Material = _additive, Visible = false };
			AddChild(p.Sprite);
			_burstParticles.Add(p);
		}
	}

	private void UpdateEye(EyeParticle e)
	{
		if (e.Sprite == null) return;
		Texture2D? tex = EyeTexture(e);
		if (tex == null) { e.Sprite.Visible = false; return; }
		e.Sprite.Visible = true;
		e.Sprite.Texture = tex;
		float remaining = e.StartingDuration - e.Age;
		float half = e.StartingDuration / 2f;
		float alpha = remaining > half ? Fade(1f, 0f, (remaining - half) / half) : Fade(0f, 1f, remaining / half);
		e.Sprite.Position = e.Center + new Vector2(0f, EyeLift(e, remaining));
		e.Sprite.Rotation = e.Rotation;
		e.Sprite.Scale = new Vector2(e.Scale, e.Scale);
		e.Sprite.Modulate = new Color(e.Color.R, e.Color.G, e.Color.B, alpha);
	}

	private void UpdateAura(AuraParticle a)
	{
		if (a.Sprite == null) return;
		float alpha = a.Age < 0.5f ? Fade(0f, 0.3f, a.Age / 0.5f) : Fade(0.3f, 0f, (a.Age - 0.5f) / 1f);
		a.Sprite.Position = a.Center;
		a.Sprite.Rotation = a.Rotation;
		a.Sprite.Scale = new Vector2(_screenScale, _screenScale);
		a.Sprite.Modulate = new Color(a.Color.R, a.Color.G, a.Color.B, Math.Clamp(alpha, 0f, 1f));
	}

	private void UpdateBurst(BurstParticle b)
	{
		if (b.Sprite == null) return;
		float t = b.Age - b.Delay;
		if (t <= 0f || t >= 0.5f) { b.Sprite.Visible = false; return; }
		float remaining = 0.5f - t;
		float factor = Pow2In(0.02f, 0.95f, Math.Clamp(remaining * 2f, 0f, 1f));
		Vector2 position = new(b.Origin.X + Mathf.Cos(b.Angle) * b.Distance * factor, b.Origin.Y + Mathf.Sin(b.Angle) * b.Distance * factor);
		float scale = b.ScaleOffset * (remaining + 0.1f) * _screenScale;
		float alpha = Math.Clamp(Pow3In(remaining * 2f), 0f, 1f);
		b.Sprite.Visible = true;
		b.Sprite.Position = position;
		b.Sprite.Rotation = b.Angle;
		b.Sprite.Scale = new Vector2(scale, scale);
		b.Sprite.Modulate = new Color(b.Color.R, b.Color.G, b.Color.B, alpha);
	}

	private Texture2D? EyeTexture(EyeParticle e)
	{
		float rem = e.StartingDuration - e.Age;
		float d = e.StartingDuration;
		int index;
		if (rem > d * 0.85f) index = 0;
		else if (rem > d * 0.8f) index = 1;
		else if (rem > d * 0.75f) index = 2;
		else if (rem > d * 0.7f) index = 3;
		else if (rem > d * 0.65f) index = 4;
		else if (rem > d * 0.6f) index = 5;
		else if (rem > d * 0.55f) index = 6;
		else if (rem > d * 0.38f) index = 5;
		else if (rem > d * 0.3f) index = 4;
		else if (rem > d * 0.25f) index = 3;
		else if (rem > d * 0.2f) index = 2;
		else if (rem > d * 0.15f) index = 1;
		else index = 0;
		return _eyes[index];
	}

	private float EyeLift(EyeParticle e, float rem)
	{
		float d = e.StartingDuration;
		if (rem > d * 0.85f) return 12f * _screenScale;
		if (rem > d * 0.8f) return 8f * _screenScale;
		if (rem > d * 0.75f) return 4f * _screenScale;
		if (rem > d * 0.7f) return 3f * _screenScale;
		if (rem > d * 0.25f) return 3f * _screenScale;
		if (rem > d * 0.2f) return 4f * _screenScale;
		if (rem > d * 0.15f) return 8f * _screenScale;
		return 12f * _screenScale;
	}

	private static float Fade(float from, float to, float t) => from + (to - from) * InterpolateFade(Math.Clamp(t, 0f, 1f));
	private static float InterpolateFade(float t) => t * t * t * (t * (t * 6f - 15f) + 10f);
	private static float Ease(float t) => InterpolateFade(Math.Clamp(t, 0f, 1f));
	private static float EaseIn(float t) { t = Math.Clamp(t, 0f, 1f); float inv = 1f - t; return 1f - inv * inv; }
	private static float Pow2In(float from, float to, float t) => from + (to - from) * t * t;
	private static float Pow3In(float t) { float x = Math.Clamp(t, 0f, 1f); return x * x * x; }
}
