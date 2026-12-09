using System;
using NAudio.Midi;
using NAudio.Sampler;
using NAudio.SoundFont;

namespace Mario.Game.Audio.Midi;

// Schedules one monophonic SF2 oscillator shared by music and sound effects.
internal sealed class MidiOscillator
{
    private const int MidiChannel = 1;
    private const int PitchBendRangeSemitones = 12;
    private const long NoFrame = long.MaxValue;

    private readonly SoundFontSampler sampler;
    private readonly MidiScore.Part music;
    private readonly float[] scratch;

    // Absolute start frame of the music. NoFrame means the music is stopped.
    private long musicStart = NoFrame;
    // Total ticks in completed loops and the next event in the current loop.
    private long loopTick;
    private int musicIndex;

    // An active effect owns this oscillator until soundEnd. Both bounds are absolute PCM frames.
    private MidiScore.Part? sound;
    private long soundStart;
    private long soundEnd = NoFrame;
    private int soundIndex;

    public MidiOscillator(SoundFont font, int patch, MidiScore.Part music, int bufferSamples)
    {
        this.music = music;
        scratch = new float[bufferSamples];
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
            sampler.AllNotesOff();
            CenterPitch();
        }

        musicStart = frame;
        loopTick = 0;
        musicIndex = 0;
    }

    public void StopMusic()
    {
        if (sound is null)
            sampler.AllNotesOff();

        musicStart = NoFrame;
    }

    public void PlaySfx(MidiScore.Part part, long frame)
    {
        sampler.AllNotesOff();
        CenterPitch();
        sound = part;
        soundStart = frame;
        soundEnd = frame + part.Duration;
        soundIndex = 0;
    }

    public void Mix(long frame, Span<float> destination, bool musicMuted)
    {
        long end = frame + destination.Length / 2;
        int offset = 0;
        while (frame < end)
        {
            // An effect ending on this frame releases the oscillator before the music events.
            AdvanceSound(frame);
            AdvanceMusic(frame);
            // Render up to the next event so notes and bends can take effect inside a buffer.
            long next = Math.Min(end, Math.Min(NextMusicFrame, NextSoundFrame));
            next = Math.Min(next, soundEnd);
            int samples = (int)(next - frame) * 2;
            Span<float> segment = scratch.AsSpan(0, samples);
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
        while (NextMusicFrame == frame)
        {
            if (musicIndex == music.Events.Length)
            {
                loopTick += music.LengthTicks;
                musicIndex = 0;
                if (sound is null)
                    sampler.AllNotesOff();
            }
            else
            {
                // Keep the music cursor moving while the effect occupies the oscillator.
                MidiEvent midiEvent = music.Events[musicIndex++];
                if (sound is null)
                    sampler.ProcessMidiEvent(midiEvent);
            }
        }
    }

    private void AdvanceSound(long frame)
    {
        while (sound is not null && NextSoundFrame == frame)
            sampler.ProcessMidiEvent(sound.Events[soundIndex++]);

        if (frame == soundEnd)
        {
            sampler.AllNotesOff();
            sound = null;
            soundEnd = NoFrame;
            CenterPitch();
        }
    }

    private void CenterPitch() =>
        sampler.ProcessMidiEvent(new PitchWheelChangeEvent(0, MidiChannel, 8192));

    private void SendControl(int controller, int value) =>
        sampler.ProcessMidiEvent(new ControlChangeEvent(0, MidiChannel, (MidiController)controller, value));
}
