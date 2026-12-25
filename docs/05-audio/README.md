| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 5. Audio: sounds and music without audio files

The game ships no `.wav` or `.mp3` files. Every sound is **synthesized in code** when the
game starts and handed to MonoGame as a `SoundEffect`.

## How a sound is made

Sound is a list of numbers (*samples*), tens of thousands per second, describing how the
speaker moves. `ToneGenerator` writes those numbers:

1. **Oscillator:** a repeating wave. A *square* wave sounds buzzy (the classic arcade); a
   *triangle* wave sounds soft, closer to a flute.
2. **Pitch slide:** the frequency moves from a start to an end value. Rising sounds happy,
   falling sounds like a loss.
3. **Envelope:** how loud the sound is over time. A 4 ms rise avoids clicks; the linear
   fade-out gives the "blip".
4. **16-bit PCM:** each sample becomes a number between -32768 and 32767, the format
   MonoGame plays.

Worked example: `ToneGenerator.Generate(523f, 1046f, 0.22f, Waveform.Triangle, 0.42f)` is
220 ms long, so it has `44100 x 0.22 = 9702` samples, and its pitch goes up one octave (523 Hz to
1046 Hz): the chime of a paper.

## The sounds of a mission

| Cue | Recipe | Feel |
|---|---|---|
| `PaperTaken` | Triangle, 523 → 1046 Hz, 220 ms | One octave up, and higher with each paper |
| `SearchEmpty` | Triangle, 300 → 240 Hz, 120 ms | A small shrug |
| `Disguise` | Triangle, 360 → 720 Hz, 140 ms | New clothes |
| `Hide` | Soft square, 190 → 130 Hz, 90 ms | A locker door |
| `Knock` | Square, 210 → 120 Hz, 80 ms | Knuckles on a wall |
| `LightSwitch` | Square, 900 → 500 Hz, 30 ms | Click |
| `SafeClick` | Square, 1200 → 700 Hz, 40 ms | A louder click, and everybody hears it |
| `Odd` | Triangle, 260 → 390 Hz, 200 ms | "Hm?": it rises, like a question |
| `Tension` | Triangle, 110 → 80 Hz, 110 ms | A heartbeat, faster as the alarm gets closer |
| `Alarm`, `AlarmEnd` | Square, 700 → 420 Hz; triangle, 440 → 330 Hz | Danger, and relief |
| `Siren` | Triangle, 440 → 740 Hz, 800 ms, repeated | The lockdown |
| `SpyRevealed` | Square, 220 → 110 Hz, 600 ms | Somebody stopped pretending |
| `Elevator` | Triangle, 1046 Hz, 350 ms | "Ding" |
| `Completed`, `Failed` | Long rise, long fall | The end of the mission |
| `Star` | Short rise, pitch up for each star | Stars appearing one by one |

The heartbeat is a warning *before* the penalty: it starts at a suspicion of 65 and speeds up from
one beat every 0.75 s to one every 0.3 s. In the headquarters it also beats while the spy is on the
same floor, so the ears know before the eyes do.

The pitch of a star is set when the sound plays (`AudioService.Play(cue, pitch)`), not
synthesized again: MonoGame shifts the same buffer up to one octave in either direction.

## The music

`Audio/Music/` holds a tiny synthesizer:

- `Song` and `Note` describe music as data (pitch, start, length, instrument).
- `MenuTheme` is the score: 16 bars at 112 BPM in D minor, chords Dm - Dm - Bb - A7, a
  variation over Gm, and a brighter middle section (F - C - Gm - Dm) without drums.
- The **bass walks** in short notes on every beat: root, fifth, octave, fifth. Those are the
  footsteps of somebody in a long coat, crossing an empty lobby.
- `SongRenderer` turns the score into samples: lead with a light vibrato, broken chords,
  bass and a soft kick drum, then a gentle low-pass filter.

### Rules that keep it pleasant for hours

| Rule | Why | Checked by |
|---|---|---|
| Melody only on D F G A C (D minor pentatonic) | No dissonant notes over any chord | `MusicTests` |
| Nothing above G5 (784 Hz) | High pitches tire the ear | `MusicTests` |
| A complete 16-bar loop (64 beats) | The loop never stumbles | `MusicTests` |
| Every note ends inside the loop | No note is cut when the loop restarts | `MusicTests` |
| Triangle waves and a low-pass filter | Soft timbre, no harshness | — |
| Rests and a section without drums | The ear gets breaks | — |
| Peak level 0.55 | Never louder than the game | `MusicTests` (peak) |

`MusicService` loops it with fades: it plays on menus (and in the pause menu), fades out
during missions, and resumes where it stopped.

Previous: [4. Contracts and balance](../04-contracts-and-balance/README.md) · Back to the [README](../../README.md)
