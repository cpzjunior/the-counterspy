using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TheCounterspy.Audio;
using TheCounterspy.Core;
using TheCounterspy.Core.Building;
using TheCounterspy.Core.Contracts;
using TheCounterspy.Core.Events;
using TheCounterspy.Core.People;
using TheCounterspy.Input;
using TheCounterspy.Rendering;
using TheCounterspy.UI;

namespace TheCounterspy.Scenes;

/// <summary>What to play and where to go afterwards.</summary>
/// <param name="Contract">Contract (building and look).</param>
/// <param name="Rules">Rules (the contract's own, or changed by the quick mission screen).</param>
/// <param name="IsCampaign">True for campaign missions: only these record stars.</param>
/// <param name="Seed">Seed of the mission.</param>
/// <param name="ReturnTo">Scene the result screen goes back to.</param>
public sealed record MissionSetup(ContractId Contract, MissionRules Rules, bool IsCampaign, int Seed, IScene ReturnTo);

/// <summary>
/// Hosts one <see cref="Mission"/>: feeds it the player's commands, listens to its events for
/// sound and visual feedback, and draws it. The rules live in Core, not here.
/// </summary>
public sealed class MissionScene : Scene
{
    /// <summary>Different lines guards have for each moment.</summary>
    internal const int BarkVariations = 3;

    private const float EndDelaySeconds = 1.8f;
    private const float BannerSeconds = 2.6f;
    private const float SirenSeconds = 1.7f;
    private const float BarkSeconds = 1.8f;
    private const float Darkness = 0.88f;
    private const float AgentGlow = 125f;
    private const float StrideSpeed = 11f;

    /// <summary>Suspicion from which the heartbeat warns that the alarm is close.</summary>
    private const float TensionLevel = 65f;

    private readonly MissionSetup _setup;
    private readonly EventBus _events = new();
    private readonly Mission _mission;
    private readonly BuildingLayout _layout;
    private readonly BuildingPalette _palette;
    private readonly PlayerController _controller;
    private readonly Menu _pauseMenu;
    private readonly MissionEffects _effects = new();
    private readonly Random _barkRandom = new();
    private readonly List<IDisposable> _subscriptions = new();
    private readonly List<VertexPositionColor> _guardCones = new();
    private readonly List<VertexPositionColor> _cameraCones = new();
    private readonly List<LightSpot> _lights = new();

    private bool _paused;
    private float _time;
    private float _endTimer;
    private float _tensionTimer;
    private float _sirenTimer;
    private string _banner = string.Empty;
    private Color _bannerColor;
    private float _bannerTimer;
    private string _bark = string.Empty;
    private float _barkTimer;
    private MissionResult? _result;

    /// <summary>Creates the mission described by the setup.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="setup">What to play.</param>
    public MissionScene(GameServices services, MissionSetup setup)
        : base(services)
    {
        _setup = setup;
        _mission = new Mission(ContractCatalog.Get(setup.Contract).CreateMap(), setup.Rules, _events, setup.Seed);
        _layout = new BuildingLayout(_mission.Map.Floors);
        _palette = BuildingPalettes.Get(setup.Contract);
        _controller = new PlayerController(services.Input);
        _pauseMenu = new Menu { Top = 300f, OnBack = Resume }
            .Add(new ButtonItem(() => Text.Get("pause.resume"), Resume))
            .Add(new ButtonItem(() => Text.Get("pause.restart"), Restart))
            .Add(new ButtonItem(() => Text.Get("pause.options"), () => Services.Scenes.Switch(new OptionsScene(Services, this))))
            .Add(new ButtonItem(() => Text.Get("pause.quit"), () => Services.Scenes.Switch(_setup.ReturnTo)));
    }

    /// <inheritdoc />
    public override bool PlaysMenuMusic => _paused;

    /// <inheritdoc />
    public override void Enter()
    {
        _effects.MotionEnabled = Services.Settings.VisualEffects;
        var theme = Services.Renderer.Theme;

        Listen<PaperTaken>(paper =>
        {
            Services.Audio.Play(SoundCue.PaperTaken, pitch: 0.2f * paper.Taken);
            _effects.Burst(Above(paper.Place), Color.White, 18, 140f);
            if (paper.Taken < paper.Total)
            {
                ShowBanner(Text.Get($"mission.paper.{Math.Min(paper.Taken, 2)}"), theme.Accent);
            }
        });
        Listen<LockdownStarted>(_ =>
        {
            _effects.Shake(12f);
            _sirenTimer = 0f;
            ShowBanner(Text.Get("mission.lockdown"), theme.Bad);
        });
        Listen<WitnessCalled>(witness =>
        {
            Services.Audio.Play(SoundCue.Odd, pitch: 0.4f);
            ShowBanner(Text.Format("mission.witness", _mission.Staff[witness.Index].Name), theme.Bad);
        });
        Listen<NoiseMade>(noise =>
        {
            Services.Audio.Play(noise.IsSafe ? SoundCue.SafeClick : SoundCue.Knock);
            _effects.Burst(Above(noise.Place), theme.Accent, noise.IsSafe ? 6 : 14, noise.IsSafe ? 120f : 220f);
        });
        Listen<SpyRevealed>(spy =>
        {
            Services.Audio.Play(SoundCue.SpyRevealed);
            ShowBanner(Text.Format("mission.spy", _mission.Staff[spy.Index].Name), theme.Bad);
        });
        Listen<LightChanged>(_ => Services.Audio.Play(SoundCue.LightSwitch));
        Listen<SearchedNothing>(search =>
        {
            Services.Audio.Play(SoundCue.SearchEmpty);
            _effects.Float(Above(search.Place), Text.Get("mission.nothing"), theme.Text);
        });
        Listen<OutfitChanged>(change =>
        {
            Services.Audio.Play(SoundCue.Disguise);
            _effects.Burst(Above(change.Place), Color.White, 12, 110f);
            ShowBanner(Text.Get($"outfit.{change.Outfit}.help"), theme.Good);
        });
        Listen<HidingChanged>(_ => Services.Audio.Play(SoundCue.Hide));
        Listen<SuspicionStarted>(_ =>
        {
            Services.Audio.Play(SoundCue.Odd);
            Bark("odd");
        });
        Listen<AlarmRaised>(_ =>
        {
            Services.Audio.Play(SoundCue.Alarm);
            _effects.Shake(8f);
            Bark("alarm");
            ShowBanner(Text.Get("mission.alarm"), theme.Bad);
        });
        Listen<AlarmEnded>(_ =>
        {
            Services.Audio.Play(SoundCue.AlarmEnd);
            Bark("lost");
        });
        Listen<ElevatorArrived>(_ => Services.Audio.Play(SoundCue.Elevator));
        Listen<MissionEnded>(ended =>
        {
            _result = ended.Result;
            Services.Audio.Play(ended.Result.IsCompleted ? SoundCue.Completed : SoundCue.Failed);
            _effects.Shake(ended.Result.IsCompleted ? 0f : 10f);
        });
    }

    /// <inheritdoc />
    public override void Exit()
    {
        foreach (var subscription in _subscriptions)
        {
            subscription.Dispose();
        }

        _subscriptions.Clear();
        Services.SetMouseVisible(true);
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        var dt = MathF.Min(deltaSeconds, Mission.MaxStepSeconds);
        Services.SetMouseVisible(_paused);
        if (_paused)
        {
            _pauseMenu.Update(Input, Services.Audio);
            return;
        }

        _time += dt;
        if (_result is null && (Input.Pause || PauseButtonTapped()))
        {
            Pause();
            return;
        }

        if (GameInfo.IsDebugBuild && (Input.DebugForceWin || Input.DebugForceLoss))
        {
            _mission.ForceEnd(Input.DebugForceWin);
        }

        _mission.Update(dt, _controller.GetCommand(_mission, dt));
        _effects.Update(dt);
        _bannerTimer = MathF.Max(0f, _bannerTimer - dt);
        _barkTimer = MathF.Max(0f, _barkTimer - dt);
        BeatHeart(dt);

        if (_result is { } result)
        {
            _endTimer += dt;
            if (_endTimer > EndDelaySeconds)
            {
                Services.Scenes.Switch(new ResultScene(Services, _setup, result));
            }
        }
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        BuildingArt.DrawSky(renderer, _palette, _layout.RoofY, _time);
        BuildingArt.DrawRooms(renderer, _mission.Map, _layout, _palette, Text);
        BuildingArt.DrawFixtures(renderer, _mission, _layout, _palette, _time);
        _effects.DrawParticles(renderer);
        CollectCones();
        if (!_mission.Rules.IsDark)
        {
            // Cones turn red during an alarm, when nobody can walk past a guard any more.
            renderer.DrawCones(_guardCones, _mission.IsAlarm ? new Color(170, 30, 30) : new Color(120, 100, 40));
        }

        renderer.DrawCones(_cameraCones, new Color(130, 36, 40));
        DrawPeople(renderer);
        BuildingArt.DrawDarkRooms(renderer, _mission, _layout);
        if (_mission.Rules.IsDark)
        {
            DrawDarkness(renderer);
        }

        DrawMarkers(renderer);
        DrawPrompt(renderer);
        _effects.DrawTexts(renderer);
        DrawLockdown(renderer);
        MissionHud.Draw(renderer, Text, _mission, _setup.Contract, _time, Input.UsingTouch ? null : Input.PrefersGamePad ? "B" : "R");
        DrawTouchControls(renderer);
        DrawMessages(renderer);
        DrawDebugHint(renderer);

        if (_paused)
        {
            ScreenDrawing.Dim(renderer);
            renderer.DrawText(renderer.TitleFont, Text.Get("pause.title"), new Vector2(640f, 170f), Color.White, TextAlign.Center, 0.8f);
            renderer.FillRect(340f, 280f, 600f, 260f, renderer.Theme.Panel);
            _pauseMenu.Draw(renderer);
        }
    }

    /// <summary>Opens the pause menu, unless the mission is over or already paused.</summary>
    public void Pause()
    {
        if (_paused || _result is not null)
        {
            return;
        }

        _paused = true;
        _pauseMenu.Select(0);
        Services.Audio.Play(SoundCue.MenuBack);
    }

    /// <summary>True on the frame a finger taps the pause button.</summary>
    private bool PauseButtonTapped() => Input.Touches.Any(touch => touch.Started && TouchLayout.IsOnPause(touch.Position));

    /// <summary>The pause button and, only while a finger is down, the stick: the building needs all the room.</summary>
    private void DrawTouchControls(Renderer renderer)
    {
        if (!Input.UsingTouch)
        {
            return;
        }

        if (!_paused && _controller.Touch.Stick is { IsHeld: true } stick)
        {
            renderer.DrawRing(stick.Center, TouchStick.Radius, 4f, Color.White * 0.25f);
            renderer.FillCircle(stick.Finger, 24f, Color.White * 0.25f);
        }

        var theme = renderer.Theme;
        renderer.FillCircle(TouchLayout.Pause, TouchLayout.PauseRadius, theme.Line);
        renderer.FillRect(TouchLayout.Pause.X - 10f, TouchLayout.Pause.Y - 11f, 7f, 22f, theme.Text);
        renderer.FillRect(TouchLayout.Pause.X + 3f, TouchLayout.Pause.Y - 11f, 7f, 22f, theme.Text);
    }

    private void Listen<TEvent>(Action<TEvent> handler) => _subscriptions.Add(_events.Subscribe(handler));

    private void CollectCones()
    {
        _guardCones.Clear();
        _cameraCones.Clear();
        foreach (var guard in _mission.Guards.Where(guard => !guard.Body.IsOnStairs))
        {
            BuildingArt.AddGuardCone(_guardCones, _mission, guard, _layout);
        }

        foreach (var camera in _mission.Cameras)
        {
            BuildingArt.AddCameraCone(_cameraCones, _mission, camera, _layout);
        }
    }

    private void DrawPeople(Renderer renderer)
    {
        for (var i = 0; i < _mission.Staff.Count; i++)
        {
            var person = _mission.Staff[i];
            if (person.Body.IsOnStairs)
            {
                continue;
            }

            var feet = Feet(person.Body);
            PeopleArt.Draw(renderer, feet, person.Body.Facing, PeopleArt.Employee(i, person.Traits), Stride(person.Body, i));
            if (person.ShowsHabit)
            {
                PeopleArt.DrawHabit(renderer, feet + new Vector2(person.Body.Facing * 22f, -56f), person.Traits.Habit, _time, 0.85f);
            }

            if (person.IsHunting)
            {
                // Red eyes and a red aura: no more pretending.
                renderer.DrawRing(feet + new Vector2(0f, -32f), 36f + MathF.Sin(_time * 8f) * 2f, 3f, new Color(255, 40, 50) * 0.8f);
                renderer.FillCircle(feet + new Vector2(person.Body.Facing * 5f, -53f), 2.6f, new Color(255, 40, 50));
            }
        }

        foreach (var guard in _mission.Guards)
        {
            if (!guard.Body.IsOnStairs)
            {
                PeopleArt.Draw(renderer, Feet(guard.Body), guard.Body.Facing, PeopleArt.Guard, Stride(guard.Body, 7));
            }
        }

        var agent = _mission.Agent;
        if (agent.IsVisible)
        {
            PeopleArt.Draw(renderer, Feet(agent.Body), agent.Body.Facing, PeopleArt.Agent(agent.Outfit), Stride(agent.Body, 0, agent.IsRunning ? 1.7f : 1f));
        }
    }

    /// <summary>
    /// The dark building: a glow around the agent, the lit elevators and the guards' flashlights.
    /// Darkness only hides things from the player; guards see as far as always.
    /// </summary>
    private void DrawDarkness(Renderer renderer)
    {
        _lights.Clear();
        _lights.Add(new LightSpot(AgentScreen() + new Vector2(0f, -30f), AgentGlow));
        _lights.Add(new LightSpot(_layout.ToScreen(_mission.Map.Exit) + new Vector2(0f, -40f), 70f));
        foreach (var elevator in _mission.Elevators)
        {
            _lights.Add(new LightSpot(new Vector2(elevator.X, _layout.FloorY(elevator.Level) - 36f), 55f));
        }

        foreach (var guard in _mission.Guards.Where(guard => !guard.Body.IsOnStairs))
        {
            _lights.Add(new LightSpot(Feet(guard.Body) + new Vector2(0f, -30f), 50f));
        }

        if (_mission.Hunter is { Body.IsOnStairs: false } hunter)
        {
            // The spy carries a lamp; otherwise the hunt would be blind luck.
            _lights.Add(new LightSpot(Feet(hunter.Body) + new Vector2(0f, -30f), 85f));
        }

        renderer.DrawDarkness(BuildingLayout.Bounds, Darkness, _lights, _guardCones);
    }

    /// <summary>Small signs over heads: who is alert, who is about to call a guard, where the agent is.</summary>
    private void DrawMarkers(Renderer renderer)
    {
        var theme = renderer.Theme;
        foreach (var guard in _mission.Guards.Where(guard => !guard.Body.IsOnStairs && guard.State != GuardState.Patrol))
        {
            var sign = guard.State == GuardState.Chase ? "!" : "?";
            var color = guard.State == GuardState.Chase ? new Color(255, 80, 80) : new Color(255, 210, 90);
            var at = Feet(guard.Body) + new Vector2(0f, -80f);
            renderer.DrawTextCentered(renderer.UiFont, sign, at + new Vector2(2f, 2f), Color.Black, 1.1f);
            renderer.DrawTextCentered(renderer.UiFont, sign, at, color, 1.1f);
        }

        for (var i = 0; i < _mission.Staff.Count; i++)
        {
            // An employee about to call, or calling, a guard. The warning comes before the call.
            var body = _mission.Staff[i].Body;
            var isWatching = _mission.Agent.Action != AgentAction.None && _mission.IsWitness(i);
            if (!body.IsOnStairs && !_mission.Staff[i].IsHunting && IsLit(body.Place) && (isWatching || _mission.Staff[i].AlarmedLeft > 5f))
            {
                var at = Feet(body) + new Vector2(0f, -80f);
                renderer.DrawTextCentered(renderer.UiFont, "!", at + new Vector2(2f, 2f), Color.Black, 1.1f);
                renderer.DrawTextCentered(renderer.UiFont, "!", at, new Color(255, 210, 90), 1.1f);
            }
        }

        var agent = AgentScreen();
        var bounce = MathF.Sin(_time * 5f) * 2f;
        renderer.DrawLine(agent + new Vector2(-7f, -90f + bounce), agent + new Vector2(0f, -83f + bounce), 4f, Color.White);
        renderer.DrawLine(agent + new Vector2(7f, -90f + bounce), agent + new Vector2(0f, -83f + bounce), 4f, Color.White);

        if (_mission.Agent.Action != AgentAction.None)
        {
            renderer.FillRect(agent.X - 27f, agent.Y - 78f, 54f, 10f, Color.Black);
            renderer.FillRect(agent.X - 25f, agent.Y - 76f, 50f * _mission.Agent.ActionProgress, 6f, theme.Accent);
        }

        if (_barkTimer > 0f && _mission.Guards.Count > 0)
        {
            var speaker = _mission.Guards.Where(guard => !guard.Body.IsOnStairs).OrderByDescending(guard => guard.SeesAgent).ThenByDescending(guard => guard.State).FirstOrDefault();
            if (speaker is not null)
            {
                DrawLabel(renderer, _bark, Feet(speaker.Body) + new Vector2(0f, -104f), Color.White, 0.5f, MathF.Min(1f, _barkTimer * 3f));
            }
        }
    }

    /// <summary>The lockdown: a countdown for the head start, and red light pulsing at the edges.</summary>
    private void DrawLockdown(Renderer renderer)
    {
        if (_mission.Phase != MissionPhase.Leaving || !_mission.IsAlarm || _result is not null)
        {
            return;
        }

        // Steady instead of pulsing when the player turned the visual effects off.
        var pulse = Services.Settings.VisualEffects ? 0.3f + 0.2f * MathF.Sin(_time * 4f) : 0.3f;
        var red = new Color(220, 20, 30);
        for (var i = 0; i < 6; i++)
        {
            var strip = red * (pulse * (1f - i / 6f));
            renderer.FillRect(i * 10f, 80f, 10f, 640f, strip);
            renderer.FillRect(1270f - i * 10f, 80f, 10f, 640f, strip);
        }

        if (_mission.HeadStartLeft > 0f)
        {
            var number = ((int)MathF.Ceiling(_mission.HeadStartLeft)).ToString(Text.Culture);
            renderer.DrawTextCentered(renderer.TitleFont, number, new Vector2(643f, 183f), Color.Black, 1.2f);
            renderer.DrawTextCentered(renderer.TitleFont, number, new Vector2(640f, 180f), new Color(255, 90, 90), 1.2f);
        }
    }

    /// <summary>What the buttons would do right here.</summary>
    private void DrawPrompt(Renderer renderer)
    {
        if (_result is not null || _mission.Agent.Action != AgentAction.None || _mission.Agent.Body.IsOnStairs)
        {
            return;
        }

        var (interact, up, down) = Input.UsingTouch ? (Text.Get("prompt.tap"), "", "") : Input.PrefersGamePad ? ("A", "+", "+") : ("E", "W", "S");
        var prompts = new List<string>();
        var here = _mission.Agent.Body.Place;
        if (_mission.Agent.HidingIn is not null)
        {
            prompts.Add(Text.Format("prompt.leave", interact));
        }
        else if (_mission.SpotInReach is { } spot)
        {
            prompts.Add(Text.Format(spot.Kind == SpotKind.Switch && _mission.IsDark(spot.Place) ? "prompt.Switch.on" : $"prompt.{spot.Kind}", interact, Text.Get($"outfit.{spot.Outfit}")));
        }

        if (_mission.Elevators.Any(car => MathF.Abs(car.X - here.X) <= Mission.ReachDistance && here.Floor >= car.Lowest && here.Floor <= car.Highest))
        {
            prompts.Add(string.Format(Text.Culture, Services.Hint("prompt.elevator"), up, down));
        }
        else if (_mission.Map.Stairs.Any(landing => landing.Floor == here.Floor && MathF.Abs(landing.X - here.X) <= Mission.ReachDistance))
        {
            prompts.Add(string.Format(Text.Culture, Services.Hint("prompt.stairs"), up, down));
        }

        var y = AgentScreen().Y - 108f;
        foreach (var prompt in prompts)
        {
            DrawLabel(renderer, prompt, new Vector2(AgentScreen().X, y), renderer.Theme.Accent, 0.5f, 1f);
            y -= 26f;
        }
    }

    private void DrawMessages(Renderer renderer)
    {
        var theme = renderer.Theme;
        if (_result is { } result)
        {
            renderer.FillRect(0f, 330f, 1280f, 100f, Color.Black * 0.7f);
            renderer.DrawTextCentered(renderer.TitleFont, Text.Get($"end.{result.Cause}"), new Vector2(640f, 380f), result.IsCompleted ? new Color(110, 230, 130) : new Color(255, 100, 100), 0.8f);
            return;
        }

        if (_bannerTimer > 0f)
        {
            // Dark box whatever the theme: it lies over the building, not over the menu background.
            var alpha = MathF.Min(1f, _bannerTimer * 2f);
            var width = renderer.MeasureWidth(renderer.UiFont, _banner, 0.62f);
            var scale = 0.62f * MathF.Min(1f, 1200f / width);
            width = MathF.Min(width, 1200f) + 40f;
            renderer.FillRect(640f - width / 2f, 90f, width, 38f, new Color(12, 14, 22) * 0.92f * alpha);
            renderer.FillRect(640f - width / 2f, 90f, 5f, 38f, _bannerColor * alpha);
            renderer.DrawTextCentered(renderer.UiFont, _banner, new Vector2(640f, 109f), Color.White * alpha, scale);
        }
    }

    private void DrawDebugHint(Renderer renderer)
    {
        if (!GameInfo.IsDebugBuild)
        {
            return;
        }

        const float scale = 0.4f;
        var hint = Text.Get("debug.hint");
        renderer.DrawText(renderer.UiFont, hint, new Vector2(1272f, 703f), new Color(150, 150, 160), TextAlign.Right, scale);
    }

    /// <summary>A small text in a dark box, kept inside the screen.</summary>
    private static void DrawLabel(Renderer renderer, string text, Vector2 center, Color color, float scale, float opacity)
    {
        var half = renderer.MeasureWidth(renderer.UiFont, text, scale) / 2f + 8f;
        var x = Math.Clamp(center.X, half + 4f, 1276f - half);
        var y = MathF.Max(center.Y, BuildingLayout.HudHeight + 14f);
        renderer.FillRect(x - half, y - 12f, half * 2f, 24f, new Color(12, 14, 22) * 0.92f * opacity);
        renderer.DrawTextCentered(renderer.UiFont, text, new Vector2(x, y), color * opacity, scale);
    }

    /// <summary>In a dark building, signs only show over people the light reaches.</summary>
    private bool IsLit(Place place) =>
        !_mission.Rules.IsDark || (place.Floor == _mission.Agent.Body.Place.Floor && MathF.Abs(place.X - _mission.Agent.Body.Place.X) < AgentGlow);

    private Vector2 Feet(Walker body) => _layout.ToScreen(body.Place) + _effects.ShakeOffset;

    /// <summary>Screen position of the agent, following the elevator between floors.</summary>
    private Vector2 AgentScreen() => _mission.Agent.Riding is { } car
        ? new Vector2(car.X, _layout.FloorY(car.Level)) + _effects.ShakeOffset
        : Feet(_mission.Agent.Body);

    private Vector2 Above(Place place) => _layout.ToScreen(place) + new Vector2(0f, -60f);

    private float? Stride(Walker body, int offset, float pace = 1f) => body.IsMoving ? _time * StrideSpeed * pace + offset : null;

    private void BeatHeart(float dt)
    {
        _tensionTimer -= dt;
        _sirenTimer -= dt;
        if (_mission.Phase == MissionPhase.Leaving && _mission.IsAlarm && _sirenTimer <= 0f && _result is null)
        {
            _sirenTimer = SirenSeconds;
            Services.Audio.Play(SoundCue.Siren);
        }

        if (_tensionTimer > 0f)
        {
            return;
        }

        if (_mission.Hunter is { Body.IsOnStairs: false } hunter && hunter.Body.Place.Floor == _mission.Agent.Body.Place.Floor)
        {
            // The spy is on this floor: the heart says it before the eyes do.
            _tensionTimer = 0.35f;
            Services.Audio.Play(SoundCue.Tension);
            return;
        }

        if (_mission.Suspicion < TensionLevel || _mission.IsAlarm)
        {
            return;
        }

        // The closer to the alarm, the faster it beats.
        _tensionTimer = MathHelper.Lerp(0.75f, 0.3f, (_mission.Suspicion - TensionLevel) / (SuspicionRules.AlarmLevel - TensionLevel));
        Services.Audio.Play(SoundCue.Tension);
    }

    /// <summary>A guard says one of the lines for a moment. Picked once here, not in every Draw.</summary>
    private void Bark(string moment)
    {
        var key = _bark;
        while (key == _bark)
        {
            key = Text.Get($"bark.{moment}.{_barkRandom.Next(BarkVariations) + 1}");
        }

        _bark = key;
        _barkTimer = BarkSeconds;
    }

    private void ShowBanner(string text, Color color)
    {
        _banner = text;
        _bannerColor = color;
        _bannerTimer = BannerSeconds;
    }

    private void Resume()
    {
        _paused = false;
        Services.Audio.Play(SoundCue.MenuConfirm);
    }

    private void Restart() =>
        Services.Scenes.Switch(new MissionScene(Services, _setup with { Seed = GameServices.NewSeed() }));
}
