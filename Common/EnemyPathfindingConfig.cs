using System.ComponentModel;
using Terraria.ModLoader.Config;

namespace EnemyPathfinding.Common;

public class EnemyPathfindingConfig : ModConfig
{
    public static EnemyPathfindingConfig Instance;

    public override ConfigScope Mode => ConfigScope.ServerSide;

    [DefaultValue(true)]
    public bool Enabled { get; set; } = true;

    [DefaultValue(60)]
    [Range(16, 160)]
    public int SearchRangeTiles { get; set; } = 60;

    [DefaultValue(4)]
    [Range(1, 4)]
    public int MaxJumpTiles { get; set; } = 4;
}
