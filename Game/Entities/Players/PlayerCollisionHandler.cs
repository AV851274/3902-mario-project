using System;
using Mario.Game.Entities.Blocks;
using Mario.Game.Interfaces;
using Microsoft.Xna.Framework;

namespace Mario.Game.Entities.Players;

internal sealed class PlayerCollisionHandler
{
    private const float StompGraceDuration = 0.2f;

    private readonly Player player;
    private readonly PlayerAudio playerAudio;
    private readonly Func<bool> isHoldingDown;
    private readonly PlayerFlagpoleHandler flagpoleHandler;
    private readonly Action warpRequested;
    private float stompGraceTimer;

    internal PlayerCollisionHandler(
        Player player,
        PlayerAudio playerAudio,
        Func<bool> isHoldingDown,
        PlayerFlagpoleHandler flagpoleHandler,
        Action warpRequested)
    {
        this.player = player;
        this.playerAudio = playerAudio;
        this.isHoldingDown = isHoldingDown;
        this.flagpoleHandler = flagpoleHandler;
        this.warpRequested = warpRequested;
    }

    public void Update(float deltaTime)
    {
        stompGraceTimer = Math.Max(0f, stompGraceTimer - deltaTime);
    }

    public void OnCollision(CollisionEvent collision)
    {
        ArgumentNullException.ThrowIfNull(collision);

        if (flagpoleHandler.HandleCollision(collision))
            return;

        if (collision.Other is IBlock pipe &&
            pipe.Type is BlockType.WarpPipeTopLeft or BlockType.WarpPipeTopRight &&
            collision.Normal.Y < 0f &&
            isHoldingDown())
        {
            warpRequested();
        }
        else if (collision.Other is IEnemy enemy && !enemy.IsDefeated)
        {
            HandleEnemyCollision(collision, enemy);
        }
        else if (collision.Other is IItem item && !item.IsCollected)
        {
            item.Collect(player);
        }
        else if (collision.Other is IBlock block &&
                 collision.Normal.Y > 0f &&
                 collision.RelativeVelocityBefore.Y < 0f)
        {
            block.Hit(player.MarioPowerState.CanCrouch);
        }
    }

    private void HandleEnemyCollision(CollisionEvent collision, IEnemy enemy)
    {
        if (stompGraceTimer > 0f)
            return;

        bool stomped = (collision.Normal.Y < 0f &&
                        collision.RelativeVelocityBefore.Y > 0f) ||
                       player.Velocity.Y > 0f;

        if (stomped && enemy.canBeStomped)
        {
            enemy.Stomp();
            playerAudio.PlayStomp();
            stompGraceTimer = StompGraceDuration;
            player.Velocity = new Vector2(player.Velocity.X, -350f);
            player.IsOnGround = false;
        }
        else if (enemy.CanHurtPlayer)
        {
            player.TakeDamage();
        }
    }
}
