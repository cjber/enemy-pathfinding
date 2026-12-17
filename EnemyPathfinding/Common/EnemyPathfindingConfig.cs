using System.Collections.Generic;
using System.ComponentModel;
using Terraria.ModLoader.Config;

namespace EnemyPathfinding.Common;

public class EnemyPathfindingConfig : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ServerSide;

    [DefaultValue(true)]
    public bool Enabled { get; set; } = true;

    [DefaultValue(60)]
    [Range(16, 160)]
    public int SearchRangeTiles { get; set; } = 60;

    [DefaultValue(4)]
    [Range(1, 4)]
    public int MaxJumpTiles { get; set; } = 4;

    [DefaultValue(18)]
    [Range(4, 40)]
    public int MaxFallTiles { get; set; } = 18;

    [DefaultValue(30)]
    [Range(5, 120)]
    public int StuckTicks { get; set; } = 30;

    [DefaultValue(2)]
    [Range(1, 16)]
    public int MaxPlansPerTick { get; set; } = 2;

    [DefaultValue(true)]
    public bool AvoidLiquids { get; set; } = true;

    public HashSet<NPCDefinition> ExcludedNpcs { get; set; } = new();
}
