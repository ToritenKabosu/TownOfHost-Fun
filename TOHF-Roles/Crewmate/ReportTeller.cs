// 考案: yukiさん
using System.Collections.Generic;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using UnityEngine;

namespace TownOfHost.Roles.Crewmate;

public sealed class ReportTeller : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(ReportTeller),
            player => new ReportTeller(player),
            CustomRoles.ReportTeller,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            10007400,
            SetupOptionItem,
            "rt",
            "#b6f7ff",
            (3, 200),
            isTohfRole: true,
            Desc: () => string.Format("ReportTellerDesc".GetString(), (KnownInformation.GetInt() == 0 ? "Role" : "Team").GetString(), NotRealizedUntilTheBodyIsReported.GetBool() ? "ReportTellerPostfix".GetString() : "")
        );
    public ReportTeller(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        Awakened = !NotRealizedUntilTheBodyIsReported.GetBool();
        count = (byte)MaxCount.GetInt();
        if (count == 0) count = byte.MaxValue;
        targetRole = CustomRoles.NotAssigned;
        targetName = "";
        knowteam = KnownInformation.GetValue() == 1;
    }

    static OptionItem MaxCount,
        KnownInformation,
        NotRealizedUntilTheBodyIsReported;

    byte count;
    bool Awakened;
    CustomRoles targetRole;
    string targetName;

    bool knowteam;

    enum Opts
    {
        KnownInformation,
        NotRealizedUntilTheBodyIsReported
    }

    private static void SetupOptionItem()
    {
        MaxCount = UtilsF.SkillMaximumCountsOpt_Game(RoleInfo, 10, 3, infinity: true);
        KnownInformation = StringOptionItem.Create(RoleInfo, 11, Opts.KnownInformation,
        [
            "Role",
            "Team"
        ], 0, true);
        NotRealizedUntilTheBodyIsReported = UtilsF.BoolOpt(RoleInfo, 12, Opts.NotRealizedUntilTheBodyIsReported, false);
    }

    public override void OnReportDeadBody(PC reporter, NetInfo target)
    {
        if (target == null) return;

        if (Is(reporter) && count != 0)
        {
            var targetpc = target.GetPlayerControl();
            if (targetpc != null)
            {
                Awakened = true;
                targetRole = targetpc.GetCustomRole();
                targetName = targetpc.GetRealName();
                count--;

                Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[0]);
            }
        }
    }
    public override void OnSendMeetingInfo()
    {
        if (targetRole != CustomRoles.NotAssigned && !string.IsNullOrEmpty(targetName))
        {
            Player.KillFlash();
            var role = targetRole;
            string str = $"<color={UtilsRoleText.GetRoleColorCode(role)}>" + UtilsRoleText.GetRoleName(role) + "</color>";
            if (knowteam) str = $"<color={(role.GetCustomRoleTypes() is CustomRoleTypes.Impostor or CustomRoleTypes.Madmate ? "#ff1919" : role.GetCustomRoleTypes() == CustomRoleTypes.Crewmate ? "#8cffff" : ModColors.NeutralGray.ColorCode())}>"
                    + ((role.GetCustomRoleTypes() != CustomRoleTypes.Madmate ? role.GetCustomRoleTypes() : CustomRoleTypes.Impostor) + "Roles").GetString() + "</color>";
            Utils.SendMessage(string.Format("ReportTellerMsg".GetString(), targetName, str), Player.PlayerId, $"<color={RoleInfo.RoleColorCode}>【==== {UtilsRoleText.GetRoleName(Player.GetCustomRole())} ====】</color>");

            targetRole = CustomRoles.NotAssigned;
            targetName = "";
        }
    }
    public override string GetProgressText(bool comms = false, bool GameLog = false)
        => $"<color={StringHelper.ColorCode(count != 0 ? Color.cyan : Color.gray)}>({count})";
    public override CustomRoles Misidentify() => Awakened ? CustomRoles.NotAssigned : CustomRoles.Crewmate;

    public static Dictionary<int, Achievement> achievements = new();
    [Attributes.DelayPluginModuleInitializer]
    public static void Load()
    {
        var a1 = new Achievement(RoleInfo, 0, 0, 0, Difficulty.Bronze);
        achievements.Add(0, a1);
    }
}
