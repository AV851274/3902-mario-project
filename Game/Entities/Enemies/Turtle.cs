using System;
using Mario.Game.Animation;
using Mario.Game.Interfaces;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Mario.Game.Entities.Enemies;

public class Turtle : EnemyBase
{

    // private float leftBound;
    // private float rightBound;
    private bool isStomped;
    private bool isKicked;
    private float kickGraceTimer;
    private Direction facingDirection = Direction.Left;

    public Direction FacingDirection => facingDirection;

    // Walking Koopas and moving shells hurt; a resting shell (or one just kicked) doesn't
    public override bool CanHurtPlayer => !IsDefeated && (!isStomped || (isKicked && kickGraceTimer <= 0f));

    public Turtle(ISprite sprite, Vector2 initialPosition)
        : base(sprite, initialPosition, GameConstants.SmallEnemyWidth, GameConstants.TallEnemyHeight)
    {
        Velocity = new Vector2(-GameConstants.NormalWalkSpeed, 0f);
        // leftBound = initialPosition.X - patrolDistance;
        // rightBound = initialPosition.X + patrolDistance;
    }

    public Turtle(ISprite sprite, Vector2 initialPosition, Direction spawnDirection)
        : base(sprite, initialPosition, GameConstants.SmallEnemyWidth, GameConstants.TallEnemyHeight)
    {
        Velocity = new Vector2(-GameConstants.NormalWalkSpeed, 0f);
        facingDirection = spawnDirection;
        // leftBound = initialPosition.X - patrolDistance;
        // rightBound = initialPosition.X + patrolDistance;
    }

    public override void Draw(SpriteBatch spriteBatch)
    {
        SpriteEffects effects = facingDirection == Direction.Right
            ? SpriteEffects.FlipHorizontally
            : SpriteEffects.None;

        if (IsDefeated)
            effects |= SpriteEffects.FlipVertically;

        sprite.Draw(spriteBatch, Position, effects: effects);
    }

    public override void Update(GameTime gameTime)
    {
        if (IsDefeated)
        {
            sprite.UpdateAnimation(gameTime);
            return;
        }

        float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
        kickGraceTimer = Math.Max(0f, kickGraceTimer - deltaTime);

        if (isStomped && !isKicked)
            Velocity = new Vector2(0f, Velocity.Y);
        else if (isKicked && Velocity.X == 0f)
            Velocity =
                new Vector2(GameConstants.NormalWalkSpeed * GameConstants.KickSpeedMultiplier * (facingDirection == Direction.Left ? -1 : 1), Velocity.Y);

        sprite.UpdateAnimation(gameTime);
    }

    public override void Stomp()
    {
        if (IsDefeated)
            return;

        if (!isStomped)
        {
            isStomped = true;
            sprite.Play("Stomped");
        }
        else if (!isKicked)
        {
            isKicked = true;
            kickGraceTimer = GameConstants.KickGraceTime;
            Velocity = new Vector2(GameConstants.NormalWalkSpeed * GameConstants.KickSpeedMultiplier *
                                   (facingDirection == Direction.Left ? -1 : 1), Velocity.Y);
        }
        else
        {
            isKicked = false;
            Velocity = new Vector2(0f, Velocity.Y);
        }
    }

    public override void OnCollision(CollisionEvent collision)
    {
        // Only reverse while approaching, even if several blocks notify contact.
        if (collision.Other is IBlock block && collision.Normal.X != 0f &&
            Vector2.Dot(collision.RelativeVelocityBefore, collision.Normal) < 0f)
        {
            OnWallBounce(collision.RelativeVelocityBefore.X);
            if (isKicked)
            {
                block.Hit(true);
            }
        }

        if (isKicked && collision.Other is IEnemy enemy)
        {
            enemy.HitByShell();
        }
    }

    protected override void OnWallBounce(float RelativeVelocityBeforeX)
    {
        //-collision.RelativeVelocityBefore.X
        Velocity = new Vector2(-RelativeVelocityBeforeX, Velocity.Y);
        facingDirection = Velocity.X < 0f ? Direction.Left : Direction.Right;
    }
}