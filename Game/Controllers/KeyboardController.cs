using Mario.Game.Interfaces.Player;
using Mario.Game.Animation;
using Mario.Game.Commands;
using Mario.Game.Interfaces;
using Mario.Game.Entities.Players;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using System.Collections.Generic;

namespace Mario.Game.Controllers;

public class KeyboardController : IController
{
    private enum PlayerActions
    {
        MoveL,
        MoveR,
        Jump,
        NoJump,
        DashL,
        DashR,
        StopMoving,
        Attack,
        Crouch
    }

    private Dictionary<Keys, ICommand> pressCommands;
    private Dictionary<PlayerActions, ICommand> playerCommands;
    private KeyboardState previousState;
    private readonly IPlayer player;

    public KeyboardController(MarioGame game, IGameControls world, IPlayer player, IGameAudio audio)
    {
        this.player = player;
        pressCommands = new Dictionary<Keys, ICommand> {
            { Keys.Q, new QuitCommand(game) },
            { Keys.R, new ResetCommand(world) },
            { Keys.E, new PlayerTakeDamageCommand(player) },
            { Keys.M, new ToggleMusicCommand(audio) },
            { Keys.OemComma, new PreviousRoomCommand(world) },
            { Keys.OemPeriod, new NextRoomCommand(world) },
            { Keys.D1, new ChangeMarioCommand(player, false, MarioPower.Small) },
            { Keys.D2, new ChangeMarioCommand(player, false, MarioPower.Big) },
            { Keys.D3, new ChangeMarioCommand(player, false, MarioPower.Fire) },
            { Keys.D4, new ChangeMarioCommand(player, true, MarioPower.Small) },
            { Keys.D5, new ChangeMarioCommand(player, true, MarioPower.Big) },
            { Keys.D6, new ChangeMarioCommand(player, true, MarioPower.Fire) },
        };

        playerCommands = new Dictionary<PlayerActions, ICommand> {
            { PlayerActions.MoveL, new PlayerMoveCommand(player, Direction.Left) },
            { PlayerActions.MoveR, new PlayerMoveCommand(player, Direction.Right) },
            { PlayerActions.Jump, new PlayerJumpCommand(player) },
            { PlayerActions.NoJump, new PlayerNoJumpCommand(player) },
            { PlayerActions.DashL, new PlayerDashCommand(player, Direction.Left) },
            { PlayerActions.DashR, new PlayerDashCommand(player, Direction.Right) },
            { PlayerActions.StopMoving, new PlayerStopMovingCommand(player) },
            { PlayerActions.Attack, new PlayerAttackCommand(player) },
            { PlayerActions.Crouch, new PlayerCrouchCommand(player) }
        };


        previousState = Keyboard.GetState();
    }

    public void Update(GameTime gameTime)
    {
        KeyboardState keyboardState = Keyboard.GetState();

        UpdateMovement(keyboardState);

        foreach (KeyValuePair<Keys, ICommand> pressCommand in pressCommands)
        {
            if (keyboardState.IsKeyDown(pressCommand.Key) && previousState.IsKeyUp(pressCommand.Key))
            {
                pressCommand.Value.Execute();
            }
        }

        previousState = keyboardState;
    }

    private void UpdateMovement(KeyboardState keyboardState)
    {
        bool left = keyboardState.IsKeyDown(Keys.Left) || keyboardState.IsKeyDown(Keys.A);
        bool right = keyboardState.IsKeyDown(Keys.Right) || keyboardState.IsKeyDown(Keys.D);
        bool dash = keyboardState.IsKeyDown(Keys.Space) || keyboardState.IsKeyDown(Keys.LeftShift);
        bool jumpHeld = keyboardState.IsKeyDown(Keys.Up) || keyboardState.IsKeyDown(Keys.W);

        PlayerActions action;

        if (left == right)
            action = PlayerActions.StopMoving;
        else if (left)
            action = dash ? PlayerActions.DashL : PlayerActions.MoveL;
        else
            action = dash ? PlayerActions.DashR : PlayerActions.MoveR;
        playerCommands[action].Execute();

        if (jumpHeld)
            playerCommands[PlayerActions.Jump].Execute();
        else
            playerCommands[PlayerActions.NoJump].Execute();

        if (keyboardState.IsKeyDown(Keys.Down) || keyboardState.IsKeyDown(Keys.S))
            playerCommands[PlayerActions.Crouch].Execute();

        if (keyboardState.IsKeyDown(Keys.F) && !previousState.IsKeyDown(Keys.F))
            playerCommands[PlayerActions.Attack].Execute();
    }
}
