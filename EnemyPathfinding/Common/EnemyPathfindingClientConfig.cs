using System.ComponentModel;
using Terraria.ModLoader.Config;

namespace EnemyPathfinding.Common;

public class EnemyPathfindingClientConfig : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ClientSide;

    [DefaultValue(false)]
    public bool ShowPathDebug { get; set; }
}
