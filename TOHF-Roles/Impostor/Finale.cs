using System.Collections.Generic;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using UnityEngine;
using static TownOfHost.UtilsF;

namespace TownOfHost.Roles.Impostor;

public sealed class Finale : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Finale),
            player => new Finale(player),
            CustomRoles.Finale,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            10005600,
            SetupOptionItem,
            "fn",
            OptionSort: (8, 201),
            isTohfRole: true,
            Desc: () => !FinaleShowWarn.GetBool() ?
            string.Format("FinaleDesc".GetString(), SuicideNotificationsRange.GetFloat()) :
            string.Format("FinaleDesc1".GetString(), WarnTime.GetFloat(), SuicideNotificationsRange.GetFloat())
        );
    public Finale(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        nowNotification = false;
        PlayersSendSuicideNotifications = null;
        deadBodyPos = Vector2.zero;

        warnTime = -20f;
        nowWarn = false;
        PlayersSendWarnNotifications = null;

        CustomRoleManager.LowerOthers.Add(GetLowerTextOthers);
    }

    enum Op
    {
        SuicideNotificationsRange,
        FinaleRange,
        CanFinaleImpostor,
        CanFinaleMadmate,
        CanFinaleWhenImpostorsReport,
        CanFinaleWhenMadmateReport,
        FinaleShowWarn,
        FinaleWarnTime
    }

    static OptionItem
        KillCD,
        SuicideCD,
        SuicideNotificationsRange,
        FinaleRange,
        CanFinaleImpostor,
        CanFinaleMadmate,
        CanFinaleWhenImpostorsReport,
        CanFinaleWhenMadmateReport,
        FinaleShowWarn,
        WarnTime
        ;

    bool nowNotification;
    HashSet<byte> PlayersSendSuicideNotifications;
    Vector2 deadBodyPos;

    float warnTime;
    bool nowWarn;
    HashSet<byte> PlayersSendWarnNotifications;

    private static void SetupOptionItem()
    {
        KillCD = KillCdOpt(RoleInfo, 10, 35f);
        SuicideCD = SkillCdOpt(RoleInfo, 11, GeneralOption.Cooldown, 30);
        SuicideNotificationsRange = FloatOptionItem.Create(RoleInfo, 12, Op.SuicideNotificationsRange, new(0f, 6f, 0.1f), 2.5f, false);
        FinaleRange = FloatOptionItem.Create(RoleInfo, 13, Op.FinaleRange, new(0.1f, 6f, 0.1f), 1.8f, false);
        CanFinaleImpostor = BoolOpt(RoleInfo, 14, Op.CanFinaleImpostor, true);
        CanFinaleMadmate = BoolOpt(RoleInfo, 16, Op.CanFinaleMadmate, true);
        CanFinaleWhenImpostorsReport = BoolOpt(RoleInfo, 17, Op.CanFinaleWhenImpostorsReport, false);
        CanFinaleWhenMadmateReport = BoolOpt(RoleInfo, 19, Op.CanFinaleWhenMadmateReport, true);
        FinaleShowWarn = BoolOpt(RoleInfo, 20, Op.FinaleShowWarn, true);
        WarnTime = DurationOpt(RoleInfo, 21, Op.FinaleWarnTime, 1.2f, FinaleShowWarn);
    }

    public float CalculateKillCooldown() => KillCD.GetFloat();
    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.PhantomCooldown = SuicideCD.GetFloat();
    }


    public override bool NotifyRolesCheckOtherName => true;

    // 自殺
    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        AdjustKillCooldown = false;
        ResetCooldown = false;

        Player.Suicide();
        // 通知先プレイヤー
        PlayersSendSuicideNotifications = new();
        foreach (var pc in PlayerCatch.AllPlayerControls)
        {
            if (Is(pc)) continue;
            var dis = pc.GetDis(Player);
            if (dis > SuicideNotificationsRange.GetFloat()) continue;
            PlayersSendSuicideNotifications.Add(pc.PlayerId);
        }
        deadBodyPos = Player.GetPos();

        // 通知
        nowNotification = true;
        UtilsNotifyRoles.NotifyRoles();
        _ = new LateTask(() =>
        {
            nowNotification = false;
            PlayersSendSuicideNotifications = null;
            UtilsNotifyRoles.NotifyRoles();

        }, 5f, "Finale_SuicideNotify");
    }

    private string GetLowerTextOthers(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
    {
        var name = isForHud ? "" : "<size=50%>";
        seen ??= seer;
        if (nowNotification)
        {
            if (!PlayersSendSuicideNotifications.Contains(seer.PlayerId) || !seer.Is(seen)) return "";
            name = "FinaleSuicideNotification".GetString();
        }
        if (nowWarn)
        {
            if (!PlayersSendWarnNotifications.Contains(seer.PlayerId) || !seer.Is(seen)) return "";
            name += string.Format("FinaleWarnNotification".GetString(), (int)warnTime);
        }
        return name + "</size>";
    }


    public override void OnMurderPlayerAsTarget(MurderInfo info)
    {
        deadBodyPos = Player.GetPos();
    }


    public override bool CancelReportDeadBody(PlayerControl reporter, NetworkedPlayerInfo target, ref DontReportreson reason)
    {
        if (nowWarn) return false;
        if (target == null) return false;
        if (reporter == null) return false;
        if (!Is(target.GetPlayerControl())) return false;

        var role = reporter.GetCustomRole();
        if (role.IsImpostor() && !CanFinaleWhenImpostorsReport.GetBool()) return false;
        if (role.IsMadmate() && !CanFinaleWhenMadmateReport.GetBool()) return false;

        // フィナーレ処理
        if (!FinaleShowWarn.GetBool()) FinaleAbility();
        else
        {
            PlayersSendWarnNotifications = new();
            // 通知先プレイヤー
            foreach (var pc in PlayerCatch.AllAlivePlayerControls)
            {
                if (Is(pc)) continue;
                var dis = pc.GetDis(deadBodyPos);
                if (dis > FinaleRange.GetFloat()) continue;
                PlayersSendWarnNotifications.Add(pc.PlayerId);
            }

            warnTime = WarnTime.GetFloat();
            nowWarn = true;
            UtilsNotifyRoles.NotifyRoles();
        }
        return true;
    }

    private void FinaleAbility()
    {
        var killCount = 0;
        foreach (var pc in PlayerCatch.AllAlivePlayerControls)
        {
            if (Is(pc)) continue;
            var dis = pc.GetDis(deadBodyPos);
            if (dis > FinaleRange.GetFloat()) continue;
            var role = pc.GetCustomRole();
            if (role.IsImpostor() && !CanFinaleImpostor.GetBool()) continue;
            if (role.IsMadmate() && !CanFinaleMadmate.GetBool()) continue;
            Player.Suicide(pc, CustomDeathReason.Finale);
            killCount++;
            if (killCount >= 3) Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[0]);
        }
    }

    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!nowWarn) return;
        // HOSTONLY
        if (AmongUsClient.Instance.AmHost)
        {
            if (!GameStates.IsInTask) return;
            warnTime -= Time.fixedDeltaTime;
            if (warnTime <= 0)
            {
                nowWarn = false;
                PlayersSendWarnNotifications = null;
                warnTime = 20f;
                UtilsNotifyRoles.NotifyRoles();
                FinaleAbility();
            }
        }
    }

    public override string GetAbilityButtonText() => "FinaleAbilitytext".GetString();
    public override bool OverrideAbilityButton(out string text)
    {
        text = "Shema.Suicide";
        return true;
    }

    public static Dictionary<int, Achievement> achievements = new();
    [Attributes.DelayPluginModuleInitializer]
    public static void Load()
    {
        var s1 = new Achievement(RoleInfo, 0, 0, 0, Difficulty.Silver);
        achievements.Add(0, s1);
    }
}
