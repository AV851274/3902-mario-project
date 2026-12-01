using System;
using System.Collections.Generic;
using Mario.Game.Commands;
using Mario.Game.Interfaces;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Mario.Game.Controllers;

public class MouseController : IController
{
    private readonly Dictionary<Func<MouseState, ButtonState>, ICommand> clickCommands;
    private MouseState previousState;

    public MouseController(IGameControls world)
    {
        clickCommands = new Dictionary<Func<MouseState, ButtonState>, ICommand>
        {
            { state => state.LeftButton, new PreviousRoomCommand(world) },
            { state => state.RightButton, new NextRoomCommand(world) },
            { state => state.MiddleButton, new ToggleHitboxesCommand(world) }
        };

        previousState = Mouse.GetState();
    }

    public void Update(GameTime gameTime)
    {
        MouseState mouseState = Mouse.GetState();

        foreach (KeyValuePair<Func<MouseState, ButtonState>, ICommand> click in clickCommands)
        {
            if (click.Key(mouseState) == ButtonState.Pressed && click.Key(previousState) == ButtonState.Released)
            {
                click.Value.Execute();
            }
        }

        previousState = mouseState;
    }
}
