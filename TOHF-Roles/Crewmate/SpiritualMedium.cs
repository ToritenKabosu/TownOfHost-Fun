using System.Collections.Generic;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using UnityEngine;

namespace TownOfHost.Roles.Crewmate;

public sealed class SpiritualMedium : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
    SimpleRoleInfo.Create(
        typeof(SpiritualMedium),
        player => new SpiritualMedium(player),
        CustomRoles.SpiritualMedium,
        () => RoleTypes.Crewmate,
        CustomRoleTypes.Crewmate,
        10000800,
        SetupOptionItem,
        "smm",
        "#16f2c2",
        (3, 202),
        isTohfRole: true,
        Desc: () => string.Format("SpiritualMediumDesc".GetString(), (ShowTeamsInsteadOfRoles.GetBool() ? "Team" : "Role").GetString())
    );

    enum Opts
    {
        ShowTeamsInsteadOfRoles
    }

    static OptionItem OneGameMaximumSkillUsages;
    static OptionItem OneMeetingMaximumSkillUsages;
    static OptionItem ShowTeamsInsteadOfRoles;

    byte gameCount;
    byte mtgCount;

    HashSet<byte> ChanneledPlayers; // 霊媒済みのプレイヤーID一覧

    bool canUseAbility => gameCount > 0 && mtgCount > 0 && Player.IsAlive();

    public SpiritualMedium(PlayerControl player) : base(RoleInfo, player)
    {
        gameCount = (byte)OneGameMaximumSkillUsages.GetInt();
        mtgCount = (byte)OneMeetingMaximumSkillUsages.GetInt();

        ChanneledPlayers = new();
    }

    private static void SetupOptionItem()
    {
        OneGameMaximumSkillUsages = UtilsF.SkillMaximumCountsOpt_Game(RoleInfo, 10);
        OneMeetingMaximumSkillUsages = UtilsF.SkillMaximumCountsOpt_Meeting(RoleInfo, 11);
        ShowTeamsInsteadOfRoles = BooleanOptionItem.Create(RoleInfo, 12, Opts.ShowTeamsInsteadOfRoles, false, false);
    }

    public override RoleTypes? AfterMeetingRole => RoleTypes.Crewmate;

    public override void AfterMeetingTasks()
    {
        if (canUseAbility)
        {
            mtgCount = (byte)OneMeetingMaximumSkillUsages.GetInt();
        }
    }

    public override string GetProgressText(bool comms = false, bool GameLog = false)
        => Utils.ColorString(gameCount == 0 || mtgCount == 0 ? Color.gray : Color.cyan, $"({Mathf.Min(gameCount, mtgCount)})");

    public override string GetLowerText(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
    {
        if (!isForMeeting) return "";
        if (!canUseAbility) return "";
        return (isForHud ? "" : "<size=50%>") + $"<color={RoleInfo.RoleColorCode}><size=75%>{"SMCommand".GetString()}</size></color>";
    }

    public override void OverrideDisplayRoleNameAsSeer(PlayerControl seen, ref bool enabled, ref Color roleColor, ref string roleText, ref bool addon)
    {
        if (!ChanneledPlayers.Contains(seen.PlayerId)) return;

        enabled = true;
        var role = seen.GetCustomRole();
        var info = role.GetRoleInfo();

        roleColor = !ShowTeamsInsteadOfRoles.GetBool() ? info.RoleColor : info.CustomRoleType switch
        {
            CustomRoleTypes.Impostor => ModColors.ImpostorRed,
            CustomRoleTypes.Madmate => ModColors.ImpostorRed,
            CustomRoleTypes.Crewmate => ModColors.CrewMateBlue,
            CustomRoleTypes.Neutral => ModColors.NeutralGray,
            _ => ModColors.CrewMateBlue
        };
        roleText = !ShowTeamsInsteadOfRoles.GetBool() ? UtilsRoleText.GetRoleName(role) : info.CustomRoleType.GetStringV2();
        addon = false;
    }

    /// <summary>
    /// 霊媒を実行し、結果を送信します。
    /// </summary>
    public void SpritualMedium(byte deadPlayerId)
    {
        if (gameCount == 0 || mtgCount == 0)
        {
            Utils.SendMessage("SpiritualMediumMaxMsg".GetString(), Player.PlayerId);
            return;
        }
        var deadPlayer = deadPlayerId.GetPlayerControl();
        if (deadPlayer == null)
        {
            Utils.SendMessage("SMInvalidId".GetString(), Player.PlayerId);
            return;
        }
        else if (deadPlayer.IsAlive())
        {
            Utils.SendMessage("SMPlayerAlive".GetString(), Player.PlayerId);
            return;
        }
        else if (ChanneledPlayers.Contains(deadPlayerId))
        {
            Utils.SendMessage("SMAbilityUsed".GetString(), Player.PlayerId);
            return;
        }
        var role = deadPlayer.GetCustomRole();
        var name = deadPlayer.GetRealName().RemoveHtmlTags();
        if (!ShowTeamsInsteadOfRoles.GetBool())
            Utils.SendMessage(string.Format("SpiritualMediumMsg".GetString(), name, UtilsRoleText.GetRoleName(role)), Player.PlayerId, "SpiritualMediumResults".GetString());
        else
            Utils.SendMessage(string.Format("SpiritualMediumTeamMsg".GetString(), name, role.GetRoleInfo().CustomRoleType.GetStringV2()), Player.PlayerId, "SpiritualMediumResults".GetString());
        ChanneledPlayers.Add(deadPlayerId);
        gameCount--;
        mtgCount--;
    }
}