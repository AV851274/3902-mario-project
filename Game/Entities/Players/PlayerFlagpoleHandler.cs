using System;
using Mario.Game.Entities.Blocks;
using Mario.Game.Interfaces;
using Microsoft.Xna.Framework;

namespace Mario.Game.Entities.Players;

internal sealed class PlayerFlagpoleHandler
{
    private const float SlideSpeed = 240f;

    private readonly Player player;
    private readonly PlayerAudio playerAudio;
    private readonly Func<bool> isDying;
    private readonly Action flagpoleReached;
    private float centerX;
    private float bottomY;

    internal PlayerFlagpoleHandler(
        Player player,
        PlayerAudio playerAudio,
        Func<bool> isDying,
        Action flagpoleReached)
    {
        this.player = player;
        this.playerAudio = playerAudio;
        this.isDying = isDying;
        this.flagpoleReached = flagpoleReached;
    }

    public bool IsSliding { get; private set; }

    public float GravityScale(float defaultValue) => IsSliding ? 0f : defaultValue;

    public float MaxFallSpeed(float defaultValue) => IsSliding ? SlideSpeed : defaultValue;

    public void Start(IBlock flagpole)
    {
        ArgumentNullException.ThrowIfNull(flagpole);
        if (IsSliding || isDying())
            return;

        IsSliding = true;
        centerX = flagpole.Bounds.X + flagpole.Bounds.Width / 2f;
        bottomY = flagpole.Bounds.Bottom;
        player.Position = new Vector2(
            player.Position.X + centerX - (player.Bounds.X + player.Bounds.Width / 2f),
            player.Position.Y);
        player.Velocity = new Vector2(0f, SlideSpeed);
        player.PendingAcceleration = Vector2.Zero;
        player.IsOnGround = false;
    }

    public void Update()
    {
        if (!IsSliding)
            return;

        player.Position = new Vector2(
            player.Position.X + centerX - (player.Bounds.X + player.Bounds.Width / 2f),
            player.Position.Y);
        player.Velocity = new Vector2(0f, SlideSpeed);
        player.PendingAcceleration = Vector2.Zero;
        player.IsOnGround = false;
    }

    public bool HandleCollision(CollisionEvent collision)
    {
        if (collision.Other is IBlock flagpole &&
            flagpole.Type == BlockType.FlagPole)
        {
            if (!IsSliding)
                Start(flagpole);
            else if (IsAtBottom(collision))
                Complete();
            return true;
        }

        if (IsSliding && collision.Other is IBlock && IsAtBottom(collision))
        {
            Complete();
            return true;
        }

        return false;
    }

    private bool IsAtBottom(CollisionEvent collision) =>
        collision.Normal.Y < 0f && player.Bounds.Bottom >= bottomY - 1f;

    private void Complete()
    {
        IsSliding = false;
        player.Velocity = Vector2.Zero;
        player.IsOnGround = true;
        playerAudio.PlayFlagpole();
        flagpoleReached();
    }
}
