using System.Collections.Generic;
using Mario.Game.Entities.Blocks;
using Mario.Game.Entities.Enemies;
using Mario.Game.Interfaces;
using Mario.Game.Rendering.Sprites;
using Microsoft.Xna.Framework;

namespace Mario.Game.Levels;

internal sealed class CompoundTileHandler : ILevelTileHandler
{
    private const int FireBarLength = 6;
    private const int BigFireBarLength = 12;
    private const int CounterClockwise = 0;
    private const int Clockwise = 1;
    private static readonly Vector2 FireBarCenterOffset = new(12, 12);

    private readonly ICollection<IBlock> blocks;
    private readonly ICollection<IEnemy> enemies;
    private readonly SpriteFactory spriteFactory;
    private readonly IEntitySpawner spawner;
    private readonly BlockFactory blockFactory;

    public CompoundTileHandler(ICollection<IBlock> blocks, ICollection<IEnemy> enemies,
        SpriteFactory spriteFactory, IEntitySpawner spawner, BlockFactory blockFactory)
    {
        this.blocks = blocks;
        this.enemies = enemies;
        this.spriteFactory = spriteFactory;
        this.spawner = spawner;
        this.blockFactory = blockFactory;
    }

    public bool Place(string tile, Vector2 position)
    {
        switch (tile)
        {
            case "Fb":
                PlaceFireBar(position, FireBarLength, CounterClockwise);
                return true;
            case "cFb": //clockwise Firebar
                PlaceFireBar(position, FireBarLength, Clockwise);
                return true;
            case "bFb": //big Firebar
                PlaceFireBar(position, BigFireBarLength, CounterClockwise);
                return true;
            case "bcFb": //clockwise and big
                PlaceFireBar(position, BigFireBarLength, Clockwise);
                return true;
            case "Bbl":
                enemies.Add(
                    new BillLauncher(
                        null,
                        position, spawner));
                blocks.Add(
                    blockFactory.Create(BlockType.LauncherHead, position));
                return true;
            default:
                return false;
        }
    }

    private void PlaceFireBar(Vector2 position, int length, int direction)
    {
        enemies.Add(
            new FireBar(
                spriteFactory.Create("projectiles", "fireball"),
                position + FireBarCenterOffset, length, direction));

        blocks.Add(
            blockFactory.Create(BlockType.UsedQuestion, position));
    }
}
