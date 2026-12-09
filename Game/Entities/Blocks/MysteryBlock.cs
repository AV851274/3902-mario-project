using System;
using Mario.Game.Audio;
using Mario.Game.Entities.Items;
using Mario.Game.Interfaces;
using Microsoft.Xna.Framework;

namespace Mario.Game.Entities.Blocks;

public sealed class MysteryBlock : QuestionBlock
{
    public MysteryBlock(ISprite sprite, ISprite usedSprite,
        Vector2 position, ItemFactory itemFactory,
        IEntitySpawner spawner, IGameAudio audio)
        : base(sprite, usedSprite, position, null,
            itemFactory, spawner, audio)
    {
    }

    protected override ItemType? GetReward()
    {
        int roll = Random.Shared.Next(100);

        if (roll < 40)
            return ItemType.Coin;

        if (roll < 70)
            return ItemType.Mushroom;

        if (roll < 90)
            return ItemType.FireFlower;

        return ItemType.Star;
    }
}