using System.Collections.Generic;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;

namespace TownOfHost.Roles.Madmate;

public sealed class MadScapegoater : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(MadScapegoater),
            player => new MadScapegoater(player),
            CustomRoles.MadScapegoater,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Madmate,
            10001200,
            null,
            "ms",
            OptionSort: (2, 202),
            isTohfRole: true
        );
    public MadScapegoater(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {

    }

    enum Opts
    {

    }

    public void OnCheckMurder(MurderInfo info)
    {
        // キルキャンセルはCustomRoleManagerの方でする
        if (!info.AttemptTarget.GetCustomRole().IsImpostor()/* || TohfAntiBlackout.killhostmode*/) return;
        info.AttemptKiller.Suicide(Player, CustomDeathReason.Scapegoat);
        UtilsGameLog.AddGameLog("Scapegoat", string.Format("GameLog.Scapegoat".GetString(), Utils.GetPlayerColor(Player, true), Utils.GetPlayerColor(info.AttemptTarget)));

        Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[0]);
    }

    public override bool VotingResults(ref NetworkedPlayerInfo Exiled, ref bool IsTie, Dictionary<byte, int> vote, byte[] mostVotedPlayers, bool ClearAndExile)
    {
        if (Exiled == null) return true;
        if (!Player.IsAlive()) return true; // 死亡済みなら身代わりしない
        if (Exiled.GetPlayerControl().GetCustomRole().IsImpostor())
        {
            Exiled = Player.GetNetworkedPlayerInfo();
            Player.SetDeathReason(CustomDeathReason.Scapegoat);
            Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[0]);
        }

        return true;
    }

    public static Dictionary<int, Achievement> achievements = new();
    [Attributes.DelayPluginModuleInitializer]
    public static void Load()
    {
        var a1 = new Achievement(RoleInfo, 0, 0, 0, Difficulty.Bronze);
        achievements.Add(0, a1);
    }
}
