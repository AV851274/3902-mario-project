using System;
using Mario.Game.Interfaces;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Mario.Game.Entities.Enemies;

public class Podoboo : EnemyBase
{
    private const int Width = 40;
    private const int Height = 40;
    private const float waitingY = 720f;
    private const float jumpDelay = 3f;
    private float JumpTimer;
    private float jumpSpeed;
    private bool waiting = false;
    public override float GravityScale => waiting? 0f : 1f;

    public override bool canBeStomped => false;
    public override ICollider.BlockingModes BlockingMode => ICollider.BlockingModes.ThroughWalls;

    public Podoboo(ISprite sprite, Vector2 initialPosition)
        : base(sprite, initialPosition, Width, Height)
    {
        float jumpDistance = Math.Max(0f, waitingY - initialPosition.Y);
        jumpSpeed = -(float)Math.Sqrt(2000f * jumpDistance);
        Position = initialPosition;
        Velocity = Vector2.Zero;
    }

    public override void Draw(SpriteBatch spriteBatch)
    {
        SpriteEffects effects = Velocity.Y > 0 ? SpriteEffects.FlipVertically : SpriteEffects.None;
        sprite.Draw(spriteBatch, Position, effects: effects);
    }

    public override void Update(GameTime gameTime)
    {

        if(Position.Y >= waitingY)
        {
            Velocity = Vector2.Zero;
            waiting = true;
            JumpTimer -= (float)gameTime.ElapsedGameTime.TotalSeconds;
        }

        if (waiting && JumpTimer <= 0f) 
            {
                Velocity = new Vector2(0f, jumpSpeed);
                waiting = false;
                JumpTimer = jumpDelay;
            }

        sprite.UpdateAnimation(gameTime);
    }

    public override void HitByFireball()
    {
        return;
    }

    public override void HitByShell()
    {
        return;
    }

    public override void Stomp()
    {
        if (DefeatedByFireball)
            return;
    }

    protected override void OnWallBounce(float RelativeVelocityBeforeX)
    {
        Velocity = new Vector2(-RelativeVelocityBeforeX, Velocity.Y);
    }
}