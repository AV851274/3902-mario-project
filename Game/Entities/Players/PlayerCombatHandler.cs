using System;
using Mario.Game.Animation;
using Mario.Game.Entities.Projectiles;
using Mario.Game.Interfaces;
using Microsoft.Xna.Framework;

namespace Mario.Game.Entities.Players;

internal sealed class PlayerCombatHandler
{
    private readonly IEntitySpawner spawner;
    private readonly PlayerAudio playerAudio;
    private bool attackRequested;

    internal PlayerCombatHandler(IEntitySpawner spawner, PlayerAudio playerAudio)
    {
        this.spawner = spawner ?? throw new ArgumentNullException(nameof(spawner));
        this.playerAudio = playerAudio ?? throw new ArgumentNullException(nameof(playerAudio));
    }

    public void RequestAttack() => attackRequested = true;

    public bool Update(Vector2 position, Direction facingDirection, bool canShootFireball)
    {
        if (!attackRequested)
            return false;

        attackRequested = false;
        if (!canShootFireball)
            return false;

        float direction = facingDirection == Direction.Left ? -1f : 1f;
        bool spawned = spawner.TrySpawnProjectile(
            ProjectileType.Fireball,
            position + new Vector2(25f * direction, -20f),
            new Vector2(500f * direction, 200f));

        if (spawned)
            playerAudio.PlayFireball();

        return spawned;
    }
}
