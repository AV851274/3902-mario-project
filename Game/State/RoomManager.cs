using System;
using System.Collections.Generic;
using Mario.Game.Entities.Blocks;
using Mario.Game.Entities.Items;
using Mario.Game.Interfaces;
using Mario.Game.Levels;
using Mario.Game.Rendering.Sprites;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;

namespace Mario.Game.State;



internal sealed class RoomManager
{
    private const float PipeExitOffset = 144f;
    
    private enum LevelTheme
    {
        Overworld,
        Underwater,
        Underground
    }

    private enum ReturnBehavior
    {
        NeverReturns,
        SavesReturnPosition,
        UsesReturnPosition
    }

    private readonly struct RoomDefinition
    {
        
        public string FileName { get; }
         public LevelTheme Theme { get; }
         public ReturnBehavior RetBehavior { get; }
         public int WarpIndex { get; }

        public RoomDefinition(string fileName, LevelTheme theme, ReturnBehavior retBehavior, int warpIndex)
        {
            FileName = fileName;
            Theme = theme;
            RetBehavior = retBehavior;
            WarpIndex = warpIndex;
        }
    }

    private static readonly RoomDefinition[] Rooms =
    { //-1 = no warp
        new("1-1.csv", LevelTheme.Overworld, ReturnBehavior.SavesReturnPosition, 1),
        new("underwater.csv", LevelTheme.Underwater, ReturnBehavior.UsesReturnPosition, 0),
        new("testRoom.csv", LevelTheme.Overworld, ReturnBehavior.NeverReturns, -1),
        new("koopaClouds.csv", LevelTheme.Overworld, ReturnBehavior.NeverReturns, -1),
        new("fieryOcean1.csv", LevelTheme.Underwater, ReturnBehavior.NeverReturns, 5),
        new("fieryOcean2.csv", LevelTheme.Underwater, ReturnBehavior.NeverReturns, 6),
        new("fieryOcean3.csv", LevelTheme.Underwater, ReturnBehavior.NeverReturns, -1),
        new("podobooCastle.csv", LevelTheme.Overworld, ReturnBehavior.NeverReturns, -1),
        new("treasureRoom.csv", LevelTheme.Underground, ReturnBehavior.UsesReturnPosition, 0)
    };

    private readonly ContentManager content;
    private Vector2 returnPosition;

    public int CurrentRoom { get; private set; }
    private LevelTheme currentTheme => Rooms[CurrentRoom].Theme;
    public bool IsUnderwater => currentTheme == LevelTheme.Underwater;
    public bool IsUnderground => currentTheme == LevelTheme.Underground;

    public int NextRoomIndex =>
        (CurrentRoom + 1) % Rooms.Length;

    public int PreviousRoomIndex =>
        (CurrentRoom - 1 + Rooms.Length) % Rooms.Length;

    public RoomManager(ContentManager content)
    {
        this.content = content;
    }

    public (Vector2 spawn, int width, int height) LoadRoom(
        int roomIndex,
        GameEntities entities,
        SpriteFactory spriteFactory,
        IEntitySpawner spawner,
        ItemFactory itemFactory,
        BlockFactory blockFactory)
    {
        if (roomIndex < 0 || roomIndex >= Rooms.Length)
            throw new ArgumentOutOfRangeException(nameof(roomIndex));

        CurrentRoom = roomIndex;
        entities.Reset();

        return LevelLoader.LoadLevel(
            content,
            Rooms[CurrentRoom].FileName,
            entities,
            spriteFactory,
            spawner,
            itemFactory,
            blockFactory
        );
    }

    public (int roomIndex, Vector2? spawn) GetWarpDestination(
        Vector2 playerPosition)
    {
        if (Rooms[CurrentRoom].WarpIndex == -1)
            return (NextRoomIndex, null);

        if (Rooms[CurrentRoom].RetBehavior == ReturnBehavior.SavesReturnPosition)
        {
            returnPosition = playerPosition
                + new Vector2(PipeExitOffset, 0f);

            if (CurrentRoom == 0 && playerPosition.X < 1600f)
                return (8, null);

            return (Rooms[CurrentRoom].WarpIndex, null);
        }

        if (Rooms[CurrentRoom].RetBehavior == ReturnBehavior.UsesReturnPosition)
        {
            return (Rooms[CurrentRoom].WarpIndex, returnPosition);
        }

        return (Rooms[CurrentRoom].WarpIndex, null);
    }
}
