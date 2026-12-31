// 考案: yukiさん
using System.Collections.Generic;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using UnityEngine;

namespace TownOfHost.Roles.Impostor;

public sealed class CyberHacker : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(CyberHacker),
            player => new CyberHacker(player),
            CustomRoles.CyberHacker,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            10006900,
            SetupOptionItem,
            "ct",
            OptionSort: (6, 207),
            isTohfRole: true,
            Desc: () => string.Format("CyberHackerDesc".GetString(), KillCDWhenKillWheleHacking.GetFloat())
        );

    public CyberHacker(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        count = (byte)MaxinumHacks.GetInt();
        UnReportingBodies ??= new();
    }

    public override void OnStartMeeting()
    {
        nowUse = false;
        UnReportingBodies.Clear();
    }

    enum Op
    {
        HackCooldown,
        MaxinumHacks,
        KillCDWhenKillWheleHacking
    }

    static OptionItem
        KillCooldown,
        HackCooldown,
        MaxinumHacks,
        KillCDWhenKillWheleHacking,
        CanUseSabotage
        ;

    // 特殊通信サボ中にキルしたプレイヤー一覧
    static HashSet<byte> UnReportingBodies;

    byte count;
    bool nowUse = false;

    private static void SetupOptionItem()
    {
        KillCooldown = UtilsF.KillCdOpt(RoleInfo, 10, 35f);
        HackCooldown = UtilsF.SkillCdOpt(RoleInfo, 11, Op.HackCooldown, 35f);
        MaxinumHacks = UtilsF.SkillMaximumCountsOpt_Game(RoleInfo, 12, 2, Op.MaxinumHacks);
        KillCDWhenKillWheleHacking = UtilsF.SkillCdOpt(RoleInfo, 13, Op.KillCDWhenKillWheleHacking, 45f);
        CanUseSabotage = UtilsF.BoolOpt(RoleInfo, 14, GeneralOption.CanUseSabotage, false);
    }

    public float CalculateKillCooldown() => nowUse ? KillCDWhenKillWheleHacking.GetFloat() : KillCooldown.GetFloat();
    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.PhantomCooldown = HackCooldown.GetFloat();
    }
    public bool CanUseSabotageButton() => CanUseSabotage.GetBool();

    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        if (count == 0 || Utils.IsActive(SystemTypes.Comms))
        {
            AdjustKillCooldown = false;
            ResetCooldown = false;
            return;
        }
        foreach (var pc in PlayerCatch.AllPlayerControls) UtilsF.CauseCommsDesync(pc);
        nowUse = true;
        count--;
    }

    public void OnMurderPlayerAsKiller(MurderInfo info)
    {
        if (nowUse) UnReportingBodies.Add(info.AttemptTarget.PlayerId);
    }

    public override void AfterSabotage(SystemTypes systemType)
    {
        if (nowUse && systemType is SystemTypes.Comms)
        {
            nowUse = false;
            UnReportingBodies.Clear();
        }
    }

    public override void OnFixSabotage(PlayerControl player, SystemTypes systemTypes, byte amount)
    {
        // 偽通信サボはMain.SabotageTypeに載らずAfterSabotageが来ないため、修理で解除する
        if (nowUse)
        {
            nowUse = false;
            UnReportingBodies.Clear();
        }
    }

    public override bool CancelReportDeadBody(PlayerControl reporter, NetworkedPlayerInfo target, ref DontReportreson reason)
    {
        if (reporter == null || target == null) return false;
        return UnReportingBodies.Contains(target.PlayerId);
    }


    public override string GetProgressText(bool comms = false, bool GameLog = false) => $"<color={StringHelper.ColorCode(count != 0 ? Color.cyan : Color.gray)}>({count})</color>";

    public override string GetAbilityButtonText() => "CyberHackerAbilitytext".GetString();
}