using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Audio;
using TheCounterspy.Settings;

namespace TheCounterspy.Audio;

/// <summary>Every sound effect of the game.</summary>
public enum SoundCue
{
    /// <summary>A paper is stolen: a bright rising chime, higher each time.</summary>
    PaperTaken,

    /// <summary>Nothing in this desk.</summary>
    SearchEmpty,

    /// <summary>New clothes: a quick rustle.</summary>
    Disguise,

    /// <summary>A locker opens or closes.</summary>
    Hide,

    /// <summary>Somebody finds the agent odd: "hm?".</summary>
    Odd,

    /// <summary>Heartbeat while the suspicion is close to the alarm.</summary>
    Tension,

    /// <summary>The alarm goes off.</summary>
    Alarm,

    /// <summary>The guards give up.</summary>
    AlarmEnd,

    /// <summary>The spy stops pretending.</summary>
    SpyRevealed,

    /// <summary>One click of a safe being opened.</summary>
    SafeClick,

    /// <summary>The elevator arrives: "ding".</summary>
    Elevator,

    /// <summary>The contract is fulfilled.</summary>
    Completed,

    /// <summary>The mission failed.</summary>
    Failed,

    /// <summary>A knock on the wall to lure a guard.</summary>
    Knock,

    /// <summary>A light switch.</summary>
    LightSwitch,

    /// <summary>One wail of the lockdown siren.</summary>
    Siren,

    /// <summary>A star appears on the result screen.</summary>
    Star,

    /// <summary>Menu selection moved or value changed.</summary>
    MenuMove,

    /// <summary>Menu item activated.</summary>
    MenuConfirm,

    /// <summary>Going back, or a disabled item.</summary>
    MenuBack,
}

/// <summary>
/// Plays the synthesized sound effects. Master volume goes to MonoGame's global
/// <c>SoundEffect.MasterVolume</c> (shared with the music); the effects volume is applied per sound.
/// </summary>
public sealed class AudioService : IDisposable
{
    private readonly Dictionary<SoundCue, SoundEffect> _effects = new();
    private float _sfxVolume = 1f;

    /// <summary>Synthesizes every effect. On machines without audio, the service stays silent.</summary>
    public AudioService()
    {
        try
        {
            Add(SoundCue.PaperTaken, ToneGenerator.Generate(523f, 1046f, 0.22f, Waveform.Triangle, 0.42f));
            Add(SoundCue.SearchEmpty, ToneGenerator.Generate(300f, 240f, 0.12f, Waveform.Triangle, 0.35f));
            Add(SoundCue.Disguise, ToneGenerator.Generate(360f, 720f, 0.14f, Waveform.Triangle, 0.38f));
            Add(SoundCue.Hide, ToneGenerator.Generate(190f, 130f, 0.09f, Waveform.Square, 0.16f));
            Add(SoundCue.Odd, ToneGenerator.Generate(260f, 390f, 0.2f, Waveform.Triangle, 0.42f));
            Add(SoundCue.Tension, ToneGenerator.Generate(110f, 80f, 0.11f, Waveform.Triangle, 0.6f));
            Add(SoundCue.Alarm, ToneGenerator.Generate(700f, 420f, 0.45f, Waveform.Square, 0.2f));
            Add(SoundCue.AlarmEnd, ToneGenerator.Generate(440f, 330f, 0.3f, Waveform.Triangle, 0.35f));
            Add(SoundCue.SpyRevealed, ToneGenerator.Generate(220f, 110f, 0.6f, Waveform.Square, 0.2f));
            Add(SoundCue.SafeClick, ToneGenerator.Generate(1200f, 700f, 0.04f, Waveform.Square, 0.2f));
            Add(SoundCue.Elevator, ToneGenerator.Generate(1046f, 1040f, 0.35f, Waveform.Triangle, 0.24f));
            Add(SoundCue.Completed, ToneGenerator.Generate(523f, 1568f, 0.7f, Waveform.Triangle, 0.4f));
            Add(SoundCue.Failed, ToneGenerator.Generate(330f, 110f, 0.7f, Waveform.Triangle, 0.45f));
            Add(SoundCue.Knock, ToneGenerator.Generate(210f, 120f, 0.08f, Waveform.Square, 0.3f));
            Add(SoundCue.LightSwitch, ToneGenerator.Generate(900f, 500f, 0.03f, Waveform.Square, 0.16f));
            Add(SoundCue.Siren, ToneGenerator.Generate(440f, 740f, 0.8f, Waveform.Triangle, 0.36f));
            Add(SoundCue.Star, ToneGenerator.Generate(988f, 1480f, 0.14f, Waveform.Triangle, 0.35f));
            Add(SoundCue.MenuMove, ToneGenerator.Generate(520f, 520f, 0.03f, Waveform.Triangle, 0.35f));
            Add(SoundCue.MenuConfirm, ToneGenerator.Generate(660f, 990f, 0.09f, Waveform.Triangle, 0.35f));
            Add(SoundCue.MenuBack, ToneGenerator.Generate(440f, 300f, 0.08f, Waveform.Triangle, 0.35f));
        }
        catch (Exception)
        {
            // No audio device (e.g. OpenAL missing): run silently instead of crashing.
            Dispose();
        }
    }

    /// <summary>Applies the volumes chosen in the options.</summary>
    /// <param name="settings">Current settings.</param>
    public void ApplySettings(GameSettings settings)
    {
        if (_effects.Count == 0)
        {
            return;
        }

        SoundEffect.MasterVolume = settings.MasterVolume / (float)GameSettings.MaxVolume;
        _sfxVolume = settings.SfxVolume / (float)GameSettings.MaxVolume;
    }

    /// <summary>Plays an effect.</summary>
    /// <param name="cue">Which effect.</param>
    /// <param name="pitch">-1 (one octave down) to 1 (one octave up).</param>
    /// <param name="pan">-1 (left speaker) to 1 (right speaker).</param>
    public void Play(SoundCue cue, float pitch = 0f, float pan = 0f)
    {
        if (_sfxVolume <= 0f || !_effects.TryGetValue(cue, out var effect))
        {
            return;
        }

        effect.Play(_sfxVolume, Math.Clamp(pitch, -1f, 1f), Math.Clamp(pan, -1f, 1f));
    }

    /// <summary>Releases the sound buffers.</summary>
    public void Dispose()
    {
        foreach (var effect in _effects.Values)
        {
            effect.Dispose();
        }

        _effects.Clear();
    }

    /// <summary>Wraps PCM bytes into a MonoGame sound.</summary>
    private void Add(SoundCue cue, byte[] pcm) =>
        _effects[cue] = new SoundEffect(pcm, ToneGenerator.SampleRate, AudioChannels.Mono);
}
