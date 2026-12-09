namespace Mario.Game;

public static class GameConstants
{
    public const int TileSize = 48;
    public const int HalfTileSize = 24;
    public const int SmallEntitySize = 40;
    public const int SmallEnemyWidth = 40;
    public const int SmallEnemyHeight = 40;
    public const int TallEnemyHeight = 60;

    public const float NormalWalkSpeed = 60f;
    public const float SlowWalkSpeed = 30f;
    public const float JumpSpeed = -500f;
    public const float EnemyBounceSpeed = -200f;
    public const float FallOffScreenY = 1000f;
    public const float KickGraceTime = 0.25f;
    public const float KickSpeedMultiplier = 6f;
    public const float BumpHeight = 12f;
    public const float BumpDuration = 0.15f;
    public const int ScreenTitleOffsetY = 80;
    public const int ScreenPromptOffsetY = 40;
}
