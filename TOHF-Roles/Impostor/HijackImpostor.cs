using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Roles.Impostor.Parasite;

namespace TownOfHost.Roles.Impostor;

public sealed class HijackImpostor : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(HijackImpostor),
            player => new HijackImpostor(player),
            CustomRoles.HijackImpostor,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            10006080,
            null,
            "hji",
            OptionSort: (0, 0),
            isTohfRole: true
        );

    public HijackImpostor(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {

    }

    public float CalculateKillCooldown() => KillCDHijackImpostor?.GetFloat() ?? 35f;

}