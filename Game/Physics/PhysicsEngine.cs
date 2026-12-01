using System;
using System.Collections.Generic;
using System.Linq;
using Mario.Game.Interfaces;
using Mario.Game.State;
using Microsoft.Xna.Framework;

namespace Mario.Game.Physics;

public sealed class PhysicsEngine
{
    public float Gravity { get; }

    public PhysicsEngine(float gravity)
    {
        ValidateNonNegative(gravity, nameof(gravity));
        Gravity = gravity;
    }

    // Entity Update prepares actions/acceleration; Step owns integration and collisions.
    public void Step(GameEntities entities, GameTime gameTime)
    {
        float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
        ValidateNonNegative(deltaTime, nameof(gameTime));
        if (deltaTime <= float.Epsilon)
            return;

        var previousBounds = UpdateBodies(entities, deltaTime);
        CollisionResolver.ResolveAll(entities, previousBounds);
    }

    private Dictionary<ICollider, Box?> UpdateBodies(GameEntities entities, float deltaTime)
    {
        var bodies = entities.GetAllGameObjects()
            .Where(gameObj => gameObj.Active)
            .OfType<IPhysicsBody>()
            .Distinct();

        var previousBounds = new Dictionary<ICollider, Box?>();
        foreach (IPhysicsBody body in bodies)
        {
            previousBounds.Add(body, body.Bounds);

            // apply acceleration
            Vector2 velocity = body.Velocity + body.PendingAcceleration * deltaTime;

            // apply gravity
            velocity.Y += Gravity * body.GravityScale * deltaTime;
            if (body.MaxFallSpeed > 0f && velocity.Y > body.MaxFallSpeed)
                velocity.Y = body.MaxFallSpeed;

            velocity.X = Math.Clamp(velocity.X, -body.MaxHorizontalSpeed, body.MaxHorizontalSpeed);

            // update body
            body.Velocity = velocity;
            body.Position += velocity * deltaTime;
            body.IsOnGround = false;
            body.PendingAcceleration = Vector2.Zero;
        }

        return previousBounds;
    }

    private static void ValidateNonNegative(float value, string name)
    {
        if (!float.IsFinite(value) || value < 0f)
            throw new ArgumentOutOfRangeException(name);
    }
}
