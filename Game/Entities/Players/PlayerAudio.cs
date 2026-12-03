using System;
using Mario.Game.Audio;
using Mario.Game.Interfaces;

namespace Mario.Game.Entities.Players;

internal sealed class PlayerAudio
{
    private readonly IGameAudio audio;

    internal PlayerAudio(IGameAudio audio)
    {
        this.audio = audio ?? throw new ArgumentNullException(nameof(audio));
    }

    public void PlayDeath() => audio.PlayDeathAudio();

    public void PlayFlagpole() => audio.PlayFlagpoleAudio();

    public void PlayStomp() => audio.PlaySound(SoundType.StompSwim);

    public void PlayFireball() => audio.PlaySound(SoundType.Fireball);

    public void PlayJump(MarioPower power, bool swimming)
    {
        SoundType sound = swimming
            ? SoundType.StompSwim
            : power == MarioPower.Small
                ? SoundType.SmallJump
                : SoundType.BigJump;

        audio.PlaySound(sound);
    }
}
