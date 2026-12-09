using Mario.Game.Interfaces.Player;
using Mario.Game.Interfaces;

namespace Mario.Game.Commands;

public class PlayerNoJumpCommand : PlayerCommand
{
    public PlayerNoJumpCommand(IPlayer player) : base(player)
    {
    }

    public override void Execute()
    {
        player.BodyAction.SetJumpHeld(false);
    }
}
