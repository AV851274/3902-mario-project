using System.Collections.Generic;
using System.Linq;
using Mario.Game.Entities.Blocks;
using Mario.Game.Entities.Enemies;
using Mario.Game.Interfaces;
using Mario.Game.Interfaces.Player;
using Mario.Game.State;

namespace Mario.Game.Physics;

public static class CollisionResolver
{
    public static void ResolveAll(GameEntities entities,
        Dictionary<ICollider, Box?> previousBounds)
    {
        ResolveTerrainCollisions(entities, previousBounds);
        ResolveProjectileInteractions(entities, previousBounds);
        ResolvePlayerInteractions(entities, previousBounds);
        ResolveEnemyInteractions(entities, previousBounds);
    }

    //Resolve enemy-enemy collisions (koopa shells)
    private static void ResolveEnemyInteractions(GameEntities entities,
        Dictionary<ICollider, Box?> previousBounds)
    {
        foreach (var enemy in entities.Enemies.Distinct().ToArray())
        {
            foreach (var otherEnemy in entities.Enemies.Distinct().ToArray())
            {
                if (enemy == otherEnemy)
                    continue;

                ResolveCollision(enemy, otherEnemy, previousBounds);
            }
        }
    }

    // Resolve moving bodies against solid terrain and top-only platforms.
    private static void ResolveTerrainCollisions(GameEntities entities,
        Dictionary<ICollider, Box?> previousBounds)
    {
        var solids = entities.GetAllGameObjects()
            .Where(obj => obj.Active)
            .OfType<ICollider>()
            .Where(collider => collider.BlockingMode != ICollider.BlockingModes.ThroughWalls &&
            collider.BlockingMode != ICollider.BlockingModes.None && collider is not IPhysicsBody)
            .Distinct()
            .ToArray();

        foreach (var body in previousBounds.Keys)
        {
            // Land before checking walls, so floor seams are not treated as walls.
            for (int axis = 0; axis < 2; axis++)
            {
                foreach (var solid in solids)
                {
                    var collision = CollisionManager.CheckCollision(body.Bounds, solid.Bounds,
                        previousBounds[body], null);
                    if (collision.HasValue && (collision.Value.Normal.Y != 0f) == (axis == 0))
                        ResolveCollision(body, solid, previousBounds);
                }
            }
        }
    }

    // Check projectile-enemy contacts and dispatch their collision responses.
    private static void ResolveProjectileInteractions(GameEntities entities,
        Dictionary<ICollider, Box?> previousBounds)
    {
        foreach (var projectile in entities.Projectiles.Distinct())
        {
            foreach (var enemy in entities.Enemies.Distinct().ToArray())
                ResolveCollision(projectile, enemy, previousBounds);
            foreach (var player in entities.Players.Distinct())
                ResolveCollision(projectile, player, previousBounds);
        }
    }

    // Handle player-item pickups and player-enemy stomps or damage.
    private static void ResolvePlayerInteractions(GameEntities entities,
        Dictionary<ICollider, Box?> previousBounds)
    {
        foreach (var player in entities.Players.Distinct())
        {
            foreach (var flagpole in entities.Blocks.Where(block => block.Type == BlockType.FlagPole))
                ResolveCollision(player, flagpole, previousBounds);
            foreach (var item in entities.Items.Distinct())
                ResolveCollision(player, item, previousBounds);
            foreach (var enemy in entities.Enemies.Distinct().ToArray())
            {
                ResolveCollision(player, enemy, previousBounds);
                if (enemy is FireBar fireBar)
                    ResolveFireBarFireballs(player, fireBar, previousBounds);
            }
        }
    }

    private static void ResolveFireBarFireballs(
        IPlayer player,
        FireBar fireBar,
        Dictionary<ICollider, Box?> previousBounds)
    {
        IReadOnlyList<Box> currentBounds = fireBar.GetFireballBounds();
        IReadOnlyList<Box> previousFireballBounds = fireBar.GetPreviousFireballBounds();
        Box? previousPlayerBounds = previousBounds.GetValueOrDefault(player);
        if (!player.CollisionEnabled || !fireBar.CollisionEnabled || fireBar.IsDefeated)
            return;

        for (int i = 0; i < currentBounds.Count; i++)
        {
            var collision = CollisionManager.CheckCollision(
                player.Bounds,
                currentBounds[i],
                previousPlayerBounds,
                previousFireballBounds[i]);
            if (!collision.HasValue)
                continue;

            player.TakeDamage();
        }
    }

    // Resolve one collider pair using previous bounds to determine the contact side.
    private static void ResolveCollision(ICollider a, ICollider b,
        Dictionary<ICollider, Box?> previousBounds)
    {
        CollisionManager.ResolveCollision(a, b,
            previousBounds.GetValueOrDefault(a), previousBounds.GetValueOrDefault(b));
    }
}
