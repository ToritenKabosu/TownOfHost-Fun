// 移植: TownOfNext(旧 TownOfHostEdited)様
using System.Collections.Generic;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using UnityEngine;
using static TownOfHost.UtilsF;

namespace TownOfHost.Roles.Impostor;

internal class Scavenger : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Scavenger),
            player => new Scavenger(player),
            CustomRoles.Scavenger,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            10002600,
            SetupOptionItem,
            "sv",
            OptionSort: (3, 205),
            from: From.TownOfNext_TownOfHostEdited,
            isTohfRole: true
        );
    public Scavenger(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        scavengeCount = (byte)ScavengeKillMaximumCounts.GetInt();
        scavengePlayers = new();
    }

    enum Opts
    {
        ScavengerCool
    }

    static OptionItem KillCooldown;
    static OptionItem ScavengeCooldown;
    static OptionItem ScavengeKillMaximumCounts;

    private static void SetupOptionItem()
    {
        KillCooldown = KillCdOpt(RoleInfo, 10);
        ScavengeCooldown = SkillCdOpt(RoleInfo, 11, Opts.ScavengerCool, 35);
        ScavengeKillMaximumCounts = SkillMaximumCountsOpt_Game(RoleInfo, 12);
    }

    byte scavengeCount;
    HashSet<byte> scavengePlayers;

    public float CalculateKillCooldown() => KillCooldown.GetFloat();

    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.PhantomCooldown = ScavengeCooldown.GetFloat();
    }

    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        AdjustKillCooldown = true;
        var target = Player.GetKillTarget(true);
        if (target == null || scavengeCount == 0)
        {
            ResetCooldown = false;
            AdjustKillCooldown = false;
            return;
        }
        if (CustomRoleManager.OnCheckMurder(Player, target, Player, target, false, false, 2, CustomDeathReason.Kill))
        {
            scavengeCount--;
            scavengePlayers.Add(target.PlayerId);
            UtilsGameLog.AddGameLogsub($"\n\t┗ {"GameLog.Scavenge".GetString()}");

            Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[0]);
        }
    }

    public override bool CancelReportDeadBody(PlayerControl reporter, NetworkedPlayerInfo target, ref DontReportreson reason)
    {
        if (reporter == null || target == null) return false;
        reason = DontReportreson.Scavenge;
        return scavengePlayers.Contains(target.PlayerId);
    }

    public override void AfterMeetingTasks()
    {
        scavengePlayers.Clear();
    }

    public override string GetProgressText(bool comms = false, bool GameLog = false)
        => Utils.ColorString(scavengeCount <= 0 ? Color.grey : Color.cyan, $"({scavengeCount})");

    public static Dictionary<int, Achievement> achievements = new();
    [Attributes.DelayPluginModuleInitializer]
    public static void Load()
    {
        var a1 = new Achievement(RoleInfo, 0, 0, 0, Difficulty.Bronze);
        achievements.Add(0, a1);
    }
}
