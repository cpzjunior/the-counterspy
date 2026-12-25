using System.Collections.Generic;

namespace TheCounterspy.Audio.Music;

/// <summary>
/// The menu music: an original 16-bar loop composed for this game, with the feel of somebody in
/// a long coat walking through an empty lobby at night.
/// </summary>
/// <remarks>
/// Choices that keep it pleasant for hours:
/// <list type="bullet">
/// <item>Walking tempo (112 BPM) and a D minor progression: Dm - Bb - Gm - A7, with a brighter
/// F - C contrast in the third section.</item>
/// <item>Melody only on the D minor pentatonic scale (D F G A C): no clashing notes.</item>
/// <item>Nothing above G5 (784 Hz): no piercing highs.</item>
/// <item>A walking, staccato bass (root, fifth, octave, fifth) gives the "footsteps";
/// the contrast section drops the drum to give the ear a break.</item>
/// </list>
/// </remarks>
public static class MenuTheme
{
    /// <summary>Highest MIDI note any instrument may use (G5).</summary>
    public const int HighestNote = 79;

    /// <summary>Pitch classes of the D minor pentatonic scale (D=2, F=5, G=7, A=9, C=0).</summary>
    public static readonly int[] MelodyScale = { 0, 2, 5, 7, 9 };

    private const int BeatsPerBar = 4;

    // Chords as (bass root, arpeggio notes); MIDI numbers.
    private static readonly (int Bass, int[] Arp) Dm = (38, new[] { 50, 53, 57, 62 });
    private static readonly (int Bass, int[] Arp) Bb = (34, new[] { 46, 50, 53, 58 });
    private static readonly (int Bass, int[] Arp) Gm = (43, new[] { 55, 58, 62, 67 });
    private static readonly (int Bass, int[] Arp) A7 = (45, new[] { 57, 61, 64, 67 });
    private static readonly (int Bass, int[] Arp) F = (41, new[] { 53, 57, 60, 65 });
    private static readonly (int Bass, int[] Arp) C = (36, new[] { 48, 52, 55, 60 });

    /// <summary>Builds the song.</summary>
    public static Song Create()
    {
        var chords = new[]
        {
            Dm, Dm, Bb, A7, // A
            Dm, Gm, Bb, A7, // A'
            F, C, Gm, Dm, // B: contrast, no kick drum
            Dm, Gm, A7, Dm, // A''
        };

        // Melody per bar: (MIDI note or 0 for a rest, length in beats). Each bar sums to 4 beats.
        var melody = new (int Midi, float Beats)[][]
        {
            new[] { (0, 0.5f), (69, 0.5f), (74, 1f), (72, 0.5f), (69, 1f), (67, 0.5f) },
            new[] { (69, 1.5f), (65, 0.5f), (62, 1f), (0, 1f) },
            new[] { (0, 0.5f), (65, 0.5f), (69, 1f), (67, 0.5f), (65, 1.5f) },
            new[] { (67, 1f), (69, 2f), (0, 1f) },

            new[] { (0, 0.5f), (69, 0.5f), (74, 1f), (77, 0.5f), (74, 1f), (72, 0.5f) },
            new[] { (74, 1.5f), (72, 0.5f), (67, 1f), (0, 1f) },
            new[] { (0, 0.5f), (74, 0.5f), (72, 1f), (69, 0.5f), (65, 1.5f) },
            new[] { (67, 0.5f), (65, 0.5f), (69, 2f), (0, 1f) },

            new[] { (72, 2f), (69, 1f), (72, 1f) },
            new[] { (67, 3f), (0, 1f) },
            new[] { (74, 2f), (72, 1f), (67, 1f) },
            new[] { (69, 3f), (0, 1f) },

            new[] { (0, 0.5f), (69, 0.5f), (74, 1f), (72, 0.5f), (74, 1f), (77, 0.5f) },
            new[] { (79, 1f), (77, 0.5f), (74, 1.5f), (0, 1f) },
            new[] { (69, 0.5f), (72, 0.5f), (69, 1f), (67, 1f), (65, 1f) },
            new[] { (62, 3f), (0, 1f) },
        };

        var notes = new List<Note>();
        for (var bar = 0; bar < chords.Length; bar++)
        {
            var start = bar * BeatsPerBar;
            var chord = chords[bar];
            var isContrastSection = bar is >= 8 and < 12;

            AddBass(notes, chord.Bass, start);
            AddArpeggio(notes, chord.Arp, start);
            if (!isContrastSection)
            {
                notes.Add(new Note(Instrument.Kick, 0, start, 0.5f));
                notes.Add(new Note(Instrument.Kick, 0, start + 2.5f, 0.5f));
            }

            var beat = (float)start;
            foreach (var (midi, length) in melody[bar])
            {
                if (midi > 0)
                {
                    notes.Add(new Note(Instrument.Lead, midi, beat, length));
                }

                beat += length;
            }
        }

        return new Song(112f, chords.Length * BeatsPerBar, notes);
    }

    /// <summary>A walking bass, short notes on every beat: root, fifth, octave, fifth.</summary>
    private static void AddBass(List<Note> notes, int root, int barStart)
    {
        notes.Add(new Note(Instrument.Bass, root, barStart, 0.45f));
        notes.Add(new Note(Instrument.Bass, root + 7, barStart + 1f, 0.45f));
        notes.Add(new Note(Instrument.Bass, root + 12, barStart + 2f, 0.45f));
        notes.Add(new Note(Instrument.Bass, root + 7, barStart + 3f, 0.45f));
    }

    /// <summary>Eight eighth notes skipping around the chord.</summary>
    private static void AddArpeggio(List<Note> notes, int[] chord, int barStart)
    {
        var pattern = new[] { 0, 2, 1, 3, 2, 1, 3, 2 };
        for (var i = 0; i < pattern.Length; i++)
        {
            notes.Add(new Note(Instrument.Arpeggio, chord[pattern[i]], barStart + i * 0.5f, 0.4f));
        }
    }
}
