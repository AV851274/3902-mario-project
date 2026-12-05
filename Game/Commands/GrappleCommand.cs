using System;
using Mario.Game.Interfaces;
using Mario.Game.Interfaces.Player;
using Microsoft.Xna.Framework;

namespace Mario.Game.Commands;

public class GrappleCommand : ICommand
{
    private readonly IPlayer player;
    private readonly Func<Vector2> getTarget;

    public GrappleCommand(IPlayer player, Func<Vector2> getTarget)
    {
        this.player = player;
        this.getTarget = getTarget;
    }

    public void Execute() => player.FireGrapple(getTarget());
}
