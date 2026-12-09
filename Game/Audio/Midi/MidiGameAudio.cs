using System;
using System.Buffers.Binary;
using System.IO;
using Mario.Game.Interfaces;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using NAudio.Effects;
using NAudio.SoundFont;
using NAudio.Wave;

namespace Mario.Game.Audio.Midi;

// Mixes the four oscillators and supplies a single PCM stream to MonoGame.
internal sealed class MidiGameAudio : IGameAudio, IDisposable
{
    private const int FramesPerBuffer = 768;
    private const int BufferCount = 3;
    private const int Channels = 2;
    private const int DeathPauseFrames = MidiScore.SampleRate * 250 / 1000;
    private const float MixGain = 0.5f;
    private const float UnderwaterCutoffHz = 1000f;

    private readonly MidiScore score;
    private readonly MidiOscillator[] oscillators;
    private readonly DynamicSoundEffectInstance output;
    private readonly Equalizer underwaterFilter = new(new EqualizerBand
    {
        Type = EqualizerBandType.LowPass,
        Frequency = UnderwaterCutoffHz,
        Q = 0.8f,
    })
    {
        Bypass = true,
    };
    private readonly LimiterEffect limiter = new();
    private readonly float[] mix = new float[FramesPerBuffer * Channels];
    private readonly byte[] pcm = new byte[FramesPerBuffer * Channels * sizeof(short)];

    // The next frame to synthesize. MonoGame may still be playing earlier frames.
    private long frame;
    // The death phase includes the pause after the cue ends.
    private long? deathEnd;
    private bool restartAfterDeath;
    private bool musicMuted;

    public MidiGameAudio(string contentRoot)
    {
        string path = Path.Combine(contentRoot, "audio", "midi");
        using var midiStream = TitleContainer.OpenStream(Path.Combine(path, "mario.mid"));
        using var fontStream = TitleContainer.OpenStream(Path.Combine(path, "ChipTune_NES_4.sf2"));
        score = new MidiScore(midiStream);
        var font = new SoundFont(fontStream);
        oscillators = new MidiOscillator[score.Music.Length];
        for (int i = 0; i < oscillators.Length; i++)
            oscillators[i] = new MidiOscillator(font, i, score.Music[i], mix.Length);

        var mixFormat = WaveFormat.CreateIeeeFloatWaveFormat(MidiScore.SampleRate, Channels);
        underwaterFilter.Configure(mixFormat);
        limiter.Configure(mixFormat);
        output = new DynamicSoundEffectInstance(MidiScore.SampleRate, AudioChannels.Stereo);
        output.BufferNeeded += FillBuffers;
    }

    public void StartRoomMusic()
    {
        if (deathEnd.HasValue)
        {
            restartAfterDeath = true;
            return;
        }

        foreach (var oscillator in oscillators)
            oscillator.StartMusic(frame);

        EnsurePlaying();
    }

    public void PlaySound(SoundType sound)
    {
        if (sound == SoundType.Death)
            PlayDeathAudio();
        else if (deathEnd is null)
            PlayCue(score.GetCue(sound));
    }

    public void PlayDeathAudio()
    {
        PlayFlagpoleAudio();
        var cue = score.GetCue(SoundType.Death);
        deathEnd = frame + cue.Duration + DeathPauseFrames;
        PlayCue(cue);
    }

    // Currently stop the music only.
    public void PlayFlagpoleAudio()
    {
        restartAfterDeath = false;
        foreach (var oscillator in oscillators)
            oscillator.StopMusic();
    }

    public void ToggleMusicMute() => musicMuted = !musicMuted;

    public void SetUnderwaterFilter(bool enabled) => underwaterFilter.Bypass = !enabled;

    public void Dispose()
    {
        output.BufferNeeded -= FillBuffers;
        output.Dispose();
    }

    private void PlayCue(MidiScore.Cue cue)
    {
        for (int i = 0; i < oscillators.Length; i++)
        {
            if (cue.Parts[i] is { } part)
                oscillators[i].PlaySfx(part, frame);
        }

        EnsurePlaying();
    }

    private void EnsurePlaying()
    {
        if (output.State != SoundState.Stopped)
            return;

        // Queue PCM before OpenAL starts consuming it.
        FillBuffers(this, EventArgs.Empty);
        output.Play();
    }

    private void FillBuffers(object? sender, EventArgs args)
    {
        // BufferNeeded runs during MonoGame's update and may arrive with several blocks missing.
        while (output.PendingBufferCount < BufferCount)
        {
            Array.Clear(mix);
            Render(mix);
            for (int i = 0; i < mix.Length; i++)
                mix[i] *= MixGain;

            underwaterFilter.Process(mix);
            limiter.Process(mix);

            for (int i = 0; i < mix.Length; i++)
            {
                short sample = (short)(Math.Clamp(mix[i], -1f, 1f) * short.MaxValue);
                BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(i * sizeof(short)), sample);
            }

            output.SubmitBuffer(pcm);
        }
    }

    private void Render(Span<float> samples)
    {
        // End the death phase at the exact frame, even inside a buffer.
        int frames = samples.Length / Channels;
        if (deathEnd is long end && end <= frame + frames)
        {
            int deathSamples = (int)(end - frame) * Channels;
            Mix(samples[..deathSamples]);
            deathEnd = null;
            if (restartAfterDeath)
            {
                restartAfterDeath = false;
                foreach (var oscillator in oscillators)
                    oscillator.StartMusic(frame);
            }

            samples = samples[deathSamples..];
        }

        Mix(samples);
    }

    private void Mix(Span<float> samples)
    {
        foreach (var oscillator in oscillators)
            oscillator.Mix(frame, samples, musicMuted);

        frame += samples.Length / Channels;
    }
}
