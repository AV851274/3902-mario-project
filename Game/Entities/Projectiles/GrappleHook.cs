using Mario.Game.Interfaces;
using Mario.Game.Interfaces.Player;
using Mario.Game.Physics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Mario.Game.Entities.Projectiles;

public class GrappleHook : IProjectile
{
    private const float Speed = 600f;
    private const float ReturnSpeed = 900f;
    private const float MaxFlightTime = 0.6f;
    private const float CatchDistance = 24f;
    private const int Size = 12;
    private const int RopeThickness = 2;

    private enum HookState { Flying, Attached, Returning }

    private static Texture2D? pixel;
    private readonly IPlayer owner;
    private HookState state = HookState.Flying;
    private float flightTime;

    public Vector2 Position { get; set; }
    public Vector2 Velocity { get; set; }
    public Vector2 PendingAcceleration { get; set; }
    public bool IsOnGround { get; set; }
    public float GravityScale => 0f;
    public bool Active { get; private set; } = true;
    public bool IsAttached => Active && state == HookState.Attached;
    public Vector2 Center => Position + new Vector2(Size / 2f);
    public ICollider.BlockingModes BlockingMode => ICollider.BlockingModes.ThroughWalls;
    public Box Bounds => new(Position.X, Position.Y, Size, Size);

    public GrappleHook(IPlayer owner, Vector2 start, Vector2 direction)
    {
        this.owner = owner;
        Position = start - new Vector2(Size / 2f);
        Velocity = direction * Speed;
    }

    public void Release() => Active = false;

    public void Update(GameTime gameTime)
    {
        if (!Active)
            return;

        if (state == HookState.Flying)
        {
            flightTime += (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (flightTime >= MaxFlightTime)
                state = HookState.Returning;
        }

        if (state == HookState.Returning)
        {
            Vector2 toOwner = OwnerCenter() - Center;
            if (toOwner.Length() <= CatchDistance)
            {
                Active = false;
                return;
            }
            Velocity = Vector2.Normalize(toOwner) * ReturnSpeed;
        }
    }

    public void OnCollision(CollisionEvent collision)
    {
        if (state != HookState.Flying || collision.Other is not IBlock block)
            return;

        if (block.BlockingMode != ICollider.BlockingModes.Solid)
            return;

        state = HookState.Attached;
        Velocity = Vector2.Zero;
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        if (!Active)
            return;

        if (pixel == null)
        {
            pixel = new Texture2D(spriteBatch.GraphicsDevice, 1, 1);
            pixel.SetData(new[] { Color.White });
        }

        Vector2 start = OwnerCenter();
        Vector2 rope = Center - start;
        float rotation = (float)System.Math.Atan2(rope.Y, rope.X);
        spriteBatch.Draw(pixel, start, null, Color.SaddleBrown, rotation,
            new Vector2(0f, 0.5f), new Vector2(rope.Length(), RopeThickness), SpriteEffects.None, 0f);

        spriteBatch.Draw(pixel, new Rectangle((int)Position.X, (int)Position.Y, Size, Size), Color.DimGray);
    }

    private Vector2 OwnerCenter()
    {
        Box bounds = owner.Bounds;
        return new Vector2(bounds.X + bounds.Width / 2f, bounds.Y + bounds.Height / 2f);
    }
}
