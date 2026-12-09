using System;
using Mario.Game.Audio;
using Mario.Game.Interfaces;

namespace Mario.Game.Entities.Players;

internal sealed class PlayerAudio
{
    private const float SwimSoundCooldown = 0.4f;
    private readonly IGameAudio audio;
    private float swimSoundTimer;

    internal PlayerAudio(IGameAudio audio)
    {
        this.audio = audio ?? throw new ArgumentNullException(nameof(audio));
    }

    public void PlayDeath() => audio.PlayDeathAudio();

    public void PlayFlagpole() => audio.PlayFlagpoleAudio();

    public void PlayStomp() => audio.PlaySound(SoundType.StompSwim);

    public void PlayFireball() => audio.PlaySound(SoundType.Fireball);

    public void Update(float deltaTime)
    {
        swimSoundTimer = Math.Max(0f, swimSoundTimer - deltaTime);
    }

    public void PlayJump(MarioPower power, bool swimming)
    {
        if (swimming)
        {
            if (swimSoundTimer > 0f)
                return;

            audio.PlaySound(SoundType.StompSwim);
            swimSoundTimer = SwimSoundCooldown;
            return;
        }

        audio.PlaySound(power == MarioPower.Small ? SoundType.SmallJump : SoundType.BigJump);
    }
}
