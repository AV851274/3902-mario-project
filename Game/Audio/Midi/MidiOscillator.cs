using System;
using NAudio.Midi;
using NAudio.Sampler;
using NAudio.SoundFont;

namespace Mario.Game.Audio.Midi;

// Schedules one monophonic SF2 oscillator shared by music and sound effects.
internal sealed class MidiOscillator
{
    private const int Channel = 0;
    private const int MidiChannel = Channel + 1;
    private const int PitchBendRangeSemitones = 12;
    private const long NoFrame = long.MaxValue;

    private readonly SoundFontSampler sampler;
    private readonly MidiScore.Part music;

    private long musicStart = NoFrame;
    private long loopTick;
    private int musicIndex;
    private NoteOnEvent? musicNote;
    private NoteOnEvent? playingNote;

    private MidiScore.Part? sound;
    private long soundStart;
    private long soundEnd = NoFrame;
    private int soundIndex;

    public MidiOscillator(SoundFont font, int patch, MidiScore.Part music)
    {
        this.music = music;
        sampler = new SoundFontSampler(font, MidiScore.SampleRate, maxVoices: 1);
        sampler.Reverb.Bypass = true;
        sampler.Chorus.Bypass = true;
        sampler.ProcessMidiEvent(new PatchChangeEvent(0, MidiChannel, patch));

        // RPN 0 sets pitch bend sensitivity in semitones and cents.
        SendControl(101, 0);
        SendControl(100, 0);
        SendControl(6, PitchBendRangeSemitones);
        SendControl(38, 0);
        SendControl(101, 127);
        SendControl(100, 127);
    }

    public void StartMusic(long frame)
    {
        if (sound is null)
        {
            SetNote(null);
            CenterPitch();
        }

        musicStart = frame;
        loopTick = 0;
        musicIndex = 0;
        musicNote = null;
    }

    public void StopMusic()
    {
        if (sound is null)
            SetNote(null);

        musicStart = NoFrame;
        musicNote = null;
    }

    public void Play(MidiScore.Part part, long frame)
    {
        SetNote(null);
        CenterPitch();
        sound = part;
        soundStart = frame;
        soundEnd = frame + part.Duration;
        soundIndex = 0;
    }

    public void Mix(long frame, Span<float> destination, Span<float> scratch, bool musicMuted)
    {
        long end = frame + destination.Length / 2;
        int offset = 0;
        while (frame < end)
        {
            AdvanceMusic(frame);
            AdvanceSound(frame);
            // Render up to the next event so notes and bends can take effect inside a buffer.
            long next = Math.Min(end, Math.Min(NextMusicFrame, NextSoundFrame));
            next = Math.Min(next, soundEnd);
            int samples = (int)(next - frame) * 2;
            Span<float> segment = scratch[..samples];
            sampler.Read(segment);

            if (!musicMuted || sound is not null)
            {
                for (int i = 0; i < samples; i++)
                    destination[offset + i] += segment[i];
            }

            offset += samples;
            frame = next;
        }
    }

    private long NextMusicFrame => musicStart == NoFrame ? NoFrame :
        musicStart + MidiScore.FrameAtTick(loopTick +
            (musicIndex < music.Events.Length
                ? music.Events[musicIndex].AbsoluteTime - music.StartTick
                : music.LengthTicks));

    private long NextSoundFrame => sound is not null && soundIndex < sound.Events.Length
        ? soundStart + MidiScore.FrameAtTick(sound.Events[soundIndex].AbsoluteTime - sound.StartTick)
        : NoFrame;

    private void AdvanceMusic(long frame)
    {
        NoteOnEvent? previous = musicNote;
        while (NextMusicFrame == frame)
        {
            if (musicIndex == music.Events.Length)
            {
                loopTick += music.LengthTicks;
                musicIndex = 0;
                musicNote = null;
            }
            else
            {
                musicNote = UpdateNote(musicNote, music.Events[musicIndex++]);
            }
        }

        // The music keeps its position and held note even while this OSC plays an effect.
        if (sound is null && previous != musicNote)
            SetNote(musicNote);
    }

    private void AdvanceSound(long frame)
    {
        while (sound is not null && NextSoundFrame == frame)
        {
            MidiEvent midiEvent = sound.Events[soundIndex++];
            if (midiEvent is NoteEvent)
                SetNote(UpdateNote(playingNote, midiEvent));
            else
                sampler.ProcessMidiEvent(midiEvent);
        }

        if (frame == soundEnd)
        {
            SetNote(null);
            sound = null;
            soundEnd = NoFrame;
            // Resume the music at its current playhead with a centered pitch wheel.
            CenterPitch();
            SetNote(musicNote);
        }
    }

    private static NoteOnEvent? UpdateNote(NoteOnEvent? current, MidiEvent midiEvent)
    {
        if (midiEvent is NoteOnEvent { Velocity: > 0 } note)
            return note;

        // A note-off for an earlier note must leave its replacement playing.
        return ReferenceEquals(current?.OffEvent, midiEvent) ? null : current;
    }

    private void SetNote(NoteOnEvent? note)
    {
        if (playingNote == note)
            return;

        if (playingNote is not null)
            sampler.NoteOff(Channel, playingNote.NoteNumber);
        if (note is not null)
            sampler.NoteOn(Channel, note.NoteNumber, note.Velocity);

        playingNote = note;
    }

    private void CenterPitch() =>
        sampler.ProcessMidiEvent(new PitchWheelChangeEvent(0, MidiChannel, 8192));

    private void SendControl(int controller, int value) =>
        sampler.ProcessMidiEvent(new ControlChangeEvent(0, MidiChannel, (MidiController)controller, value));
}
