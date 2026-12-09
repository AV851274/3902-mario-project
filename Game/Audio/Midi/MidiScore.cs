using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NAudio.Midi;

namespace Mario.Game.Audio.Midi;

// Reads the MIDI arrangement into a looping theme and named sound cues.
internal sealed class MidiScore
{
    // Parts follow patch order. A null slot leaves that oscillator alone.
    internal sealed record Cue(Part?[] Parts, long Duration);

    internal sealed record Part(long StartTick, long EndTick, MidiEvent[] Events)
    {
        public long LengthTicks => EndTick - StartTick;
        public long Duration => FrameAtTick(LengthTicks);
    }

    public const int SampleRate = 48000;
    private const int Bpm = 106;
    private const int TicksPerQuarterNote = 960;
    private const int TicksPerMinute = Bpm * TicksPerQuarterNote;
    private const long FramesPerMinute = SampleRate * 60L;

    // Track order here is the patch order in ChipTune_NES_4.sf2, bank 0.
    private static readonly string[] TrackNames = ["pulse1", "pulse2", "triangle", "noise"];

    private readonly Dictionary<SoundType, Cue> sounds;

    public Part[] Music { get; }

    public MidiScore(Stream stream)
    {
        var midi = new MidiFile(stream, strictChecking: true);
        if (midi.FileFormat != 1 || midi.DeltaTicksPerQuarterNote != TicksPerQuarterNote)
            throw new InvalidDataException(
                $"mario.mid must be a Type 1 MIDI file with {TicksPerQuarterNote} ticks per quarter note.");

        var tracks = new MidiEvent[TrackNames.Length][];
        for (int i = 0; i < tracks.Length; i++)
        {
            tracks[i] = midi.Events.FirstOrDefault(track => track.OfType<TextEvent>().Any(text =>
                text.MetaEventType == MetaEventType.SequenceTrackName && text.Text == TrackNames[i]))?.ToArray()
                ?? throw new InvalidDataException($"mario.mid is missing the '{TrackNames[i]}' track.");
        }

        var events = midi.Events.SelectMany(track => track).ToArray();
        var cuePoints = events.OfType<TextEvent>()
            .Where(text => text.MetaEventType == MetaEventType.CuePoint)
            .OrderBy(text => text.AbsoluteTime)
            .ToArray();
        long fileEnd = events.Max(midiEvent => midiEvent.AbsoluteTime);

        var theme = FindRegion("MainTheme", cuePoints, fileEnd);
        Music = tracks.Select(track => new Part(theme.Start, theme.End,
            track.Where(midiEvent => midiEvent.AbsoluteTime >= theme.Start &&
                midiEvent.AbsoluteTime < theme.End && midiEvent is NoteEvent).ToArray())).ToArray();

        sounds = new Dictionary<SoundType, Cue> {
            [SoundType.Death] = ReadCue("Death", tracks, cuePoints, fileEnd),
            [SoundType.Coin] = ReadCue("Coin", tracks, cuePoints, fileEnd),
            [SoundType.SmallJump] = ReadCue("Jump", tracks, cuePoints, fileEnd),
            [SoundType.BigJump] = ReadCue("Jump2", tracks, cuePoints, fileEnd),
            [SoundType.Brick] = ReadCue("Break", tracks, cuePoints, fileEnd),
            [SoundType.Fireball] = ReadCue("Fireball", tracks, cuePoints, fileEnd),
            [SoundType.PowerUp] = ReadCue("Powerup", tracks, cuePoints, fileEnd),
            [SoundType.Bump] = ReadCue("Bump", tracks, cuePoints, fileEnd),
            [SoundType.Item] = ReadCue("Item", tracks, cuePoints, fileEnd),
            [SoundType.StompSwim] = ReadCue("Stomp", tracks, cuePoints, fileEnd),
        };
    }

    public Cue GetCue(SoundType sound) => sounds[sound];

    // Round a timeline position to a PCM frame so rounding errors do not accumulate across loops.
    public static long FrameAtTick(long tick) =>
        (tick * FramesPerMinute + TicksPerMinute / 2) / TicksPerMinute;

    // REAPER exports cue starts. The next cue or the file end supplies the boundary.
    private static (long Start, long End) FindRegion(string name, TextEvent[] cuePoints, long fileEnd)
    {
        int index = Array.FindIndex(cuePoints, cue => cue.Text == name);
        if (index < 0)
            throw new InvalidDataException($"mario.mid is missing cue '{name}'.");

        long start = cuePoints[index].AbsoluteTime;
        long end = index + 1 < cuePoints.Length ? cuePoints[index + 1].AbsoluteTime : fileEnd;
        if (end <= start)
            throw new InvalidDataException($"mario.mid has an empty region for cue '{name}'.");

        return (start, end);
    }

    private static Cue ReadCue(string name, MidiEvent[][] tracks, TextEvent[] cuePoints, long fileEnd)
    {
        var (start, end) = FindRegion(name, cuePoints, fileEnd);
        var parts = new Part?[tracks.Length];
        for (int i = 0; i < tracks.Length; i++)
        {
            var notes = tracks[i].OfType<NoteOnEvent>()
                .Where(note => note.Velocity > 0 && note.AbsoluteTime >= start && note.AbsoluteTime < end)
                .ToArray();
            if (notes.Length == 0)
                continue;

            long lastNoteOff = notes.Max(note => note.OffEvent?.AbsoluteTime
                ?? throw new InvalidDataException($"mario.mid has an unclosed note in the sound region at tick {start}."));
            // Return this oscillator to the music as soon as its effect notes end.
            long partEnd = Math.Min(lastNoteOff, end);
            // Play the wheel movement with the oscillator's fixed range, ignoring the file's RPN setup.
            var events = tracks[i].Where(e =>
                e.AbsoluteTime >= start && e.AbsoluteTime <= partEnd &&
                (e.AbsoluteTime < end || MidiEvent.IsNoteOff(e)) &&
                (e is NoteEvent or PitchWheelChangeEvent)).ToArray();
            parts[i] = new Part(start, partEnd, events);
        }

        long duration = parts.Max(part => part?.Duration ?? 0);
        if (duration == 0)
            throw new InvalidDataException($"mario.mid has no notes in the sound region at tick {start}.");

        return new Cue(parts, duration);
    }
}
