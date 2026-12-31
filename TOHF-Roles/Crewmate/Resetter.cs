// 考案: 富士の樹海さん
// リセッターのリセットの影響を受ける役職には IResetterAid インターフェースを実装してね
using System.Collections.Generic;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using UnityEngine;
using static TownOfHost.IResetterAid;

namespace TownOfHost.Roles.Crewmate;

public sealed class Resetter : RoleBase, IPet, IResetterAid, IKiller
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Resetter),
            player => new Resetter(player),
            CustomRoles.Resetter,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            100003600,
            SetupOptionItem,
            "rt",
            "#aea8ff",
            (5, 200),
            true,
            isTohfRole: true
        );
    public Resetter(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        OptKillCD = ResetterKillCooldown.GetFloat();
        count = (byte)Max.GetInt();
        killCD = OptKillCD;
        removeAll = SpecifyErasableMarkingsIndividually.GetBool();
        var values = EnumHelper.GetAllValues<CanResetRoles>();
        canResets = new bool[values.Length];

        canResets[0] = false;
        if (!removeAll)
        {
            foreach (var role in values)
            {
                canResets[(int)role] = role switch
                {
                    CanResetRoles.Arsonist => RemoveArsonistOil.GetBool(),
                    CanResetRoles.PlagueDoctor => RemovePlagueDoctorInfection.GetBool(),
                    CanResetRoles.CurseMaker => RemoveCurseMakerCurse.GetBool(),
                    CanResetRoles.Puppeteer => RemovePuppetterControl.GetBool(),
                    CanResetRoles.Witch => RemoveWitchControl.GetBool(),
                    CanResetRoles.ConnectSaver => RemoveConnectSaverConnecting.GetBool(),
                    CanResetRoles.Paparazzi => RemovePaparazzi.GetBool(),
                    CanResetRoles.Ozwald => RemoveOzwald.GetBool(),
                    _ => false
                };
            }
        }
        else
        {
            foreach (var role in values)
                canResets[(int)role] = true;
        }

        //mode = false;
        //Switch();

        mode = false;

        maxReached = false;

        PlayerState.GetByPlayerId(Player.PlayerId).RemoveSubRole(CustomRoles.NonReport);
    }

    static OptionItem ResetterKillCooldown;
    static OptionItem Max;
    static OptionItem SpecifyErasableMarkingsIndividually;
    static OptionItem RemoveArsonistOil;
    static OptionItem RemovePlagueDoctorInfection;
    static OptionItem RemoveCurseMakerCurse;
    static OptionItem RemovePuppetterControl;
    static OptionItem RemoveWitchControl;
    static OptionItem RemoveConnectSaverConnecting;
    static OptionItem RemovePaparazzi;
    static OptionItem RemoveOzwald;

    // true: インポスター
    // false: クルー
    // null: 最大回数に達し、クルーから変えられない
    bool mode;
    byte count;
    float killCD;
    float OptKillCD;
    bool maxReached; // 最大回数に達したか
    public static bool removeAll; // すべて消せるか
    public static bool[] canResets; // すべて消せない場合、配列で管理

    enum Opts
    {
        SpecifyErasableMarkingsIndividually,
        RemoveArsonistOil,
        RemovePlagueDoctorInfection,
        RemoveCurseMakerCurse,
        RemovePuppetterControl,
        RemoveWitchControl,
        RemoveConnectSaverConnecting,
        RemovePaparazzi,
        RemoveOzwald,
        ResetterKillCooldown,
    }

    private static void SetupOptionItem()
    {
        ResetterKillCooldown = UtilsF.SkillCdOpt(RoleInfo, 10, Opts.ResetterKillCooldown, 30);

        Max = UtilsF.SkillMaximumCountsOpt_Game(RoleInfo, 11, 2);

        SpecifyErasableMarkingsIndividually = UtilsF.BoolOpt(RoleInfo, 12, Opts.SpecifyErasableMarkingsIndividually, true);

        RemoveArsonistOil = UtilsF.BoolOpt(RoleInfo, 13, Opts.RemoveArsonistOil, false, parent: SpecifyErasableMarkingsIndividually);

        RemovePlagueDoctorInfection = UtilsF.BoolOpt(RoleInfo, 14, Opts.RemovePlagueDoctorInfection, false, parent: SpecifyErasableMarkingsIndividually);

        RemoveCurseMakerCurse = UtilsF.BoolOpt(RoleInfo, 15, Opts.RemoveCurseMakerCurse, false, parent: SpecifyErasableMarkingsIndividually);

        RemovePuppetterControl = UtilsF.BoolOpt(RoleInfo, 16, Opts.RemovePuppetterControl, false, parent: SpecifyErasableMarkingsIndividually);

        RemoveWitchControl = UtilsF.BoolOpt(RoleInfo, 17, Opts.RemoveWitchControl, false, parent: SpecifyErasableMarkingsIndividually);

        RemoveConnectSaverConnecting = UtilsF.BoolOpt(RoleInfo, 18, Opts.RemoveConnectSaverConnecting, false, parent: SpecifyErasableMarkingsIndividually);

        RemovePaparazzi = UtilsF.BoolOpt(RoleInfo, 19, Opts.RemovePaparazzi, false, parent: SpecifyErasableMarkingsIndividually);

        RemoveOzwald = UtilsF.BoolOpt(RoleInfo, 20, Opts.RemoveOzwald, false, parent: SpecifyErasableMarkingsIndividually);
    }

    public override bool CanClickUseVentButton => false;
    public bool CanUseSabotageButton() => false;

    public void OnPetButton(PlayerControl player)
    {
        if (!Is(player) || maxReached) return;
        mode = !mode;
        Switch();
    }

    // RoleType切り替え
    private void Switch()
    {
        if (mode == true)
        {
            RoleTypes type = RoleTypes.Impostor;

            foreach (var pc in PlayerCatch.AllAlivePlayerControls)
            {
                var role = pc.GetCustomRole();
                if (Is(pc))
                    pc.RpcSetRoleDesync(type, Player.GetClientId());
                else
                    pc.RpcSetRoleDesync(RoleTypes.Scientist, Player.GetClientId());
            }

            if (Is(PlayerControl.LocalPlayer))
            {
                PlayerControl.LocalPlayer.StartCoroutine(PlayerControl.LocalPlayer.CoSetRole(type, Main.SetRoleOverride));
                RoleManager.Instance.SetRole(PlayerControl.LocalPlayer, type);
            }

            //Player.SetKillCooldown(0.1f, delay: true);// ラグの考慮 SwitchSheriffから(動くかは知らない
            _ = new LateTask(() =>
            {
                Player.SetKillCooldown(killCD);
            }, 0.3f, "Resetter reset killCD");

            LogInfo("RoleTypeをImpにしました");
        }
        else
        {
            RoleTypes type = RoleTypes.Crewmate;

            foreach (var pc in PlayerCatch.AllAlivePlayerControls)
                pc.RpcSetRoleDesync(type, Player.GetClientId());

            if (Is(PlayerControl.LocalPlayer))
            {
                PlayerControl.LocalPlayer.StartCoroutine(PlayerControl.LocalPlayer.CoSetRole(type, Main.SetRoleOverride));
                RoleManager.Instance.SetRole(PlayerControl.LocalPlayer, type);
            }
        }
    }

    // KillCD
    public override void AfterMeetingTasks()
    {
        _ = new LateTask(() => killCD = OptKillCD, Main.LagTime, "KillCD Reset-Resetter");
    }
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (killCD > 0)
            killCD -= Time.fixedDeltaTime;
        else killCD = 0;
    }

    public void OnReset(PlayerControl target) { }

    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        info.DoKill = false;
        if (maxReached || killCD > 0 || mode is false) return;
        count--;
        killCD = OptKillCD;
        Player.SetKillCooldown(killCD);

        var target = info.AttemptTarget;

        foreach (var pc in PlayerCatch.AllPlayerControls)
        {
            if (pc.GetRoleClass() is IResetterAid resetterAid)
            {
                resetterAid.OnReset(target);
            }
        }

        UtilsNotifyRoles.NotifyRoles(); // 表示更新

        Player.RpcProtectedMurderPlayer(Player);
        Player.RpcProtectedMurderPlayer(target);

        Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[0]);

        if (count <= 0)
        {
            maxReached = true;
            mode = false;
            Switch();
        }
    }

    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        if (!Is(seen ?? seer)) return "";

        string mark = string.Empty;

        if (mode == true)
        {
            mark = "<color=#aea8ff>[Reset]</color>";
        }
        else
        {
            mark = "<color=#8cffff>[Task]</color>";
        }

        return mark;
    }

    public override string GetProgressText(bool comms = false, bool GameLog = false)
        => Utils.ColorString(count != 0 ? Color.cyan : Color.gray, $"({count})");

    public bool OverrideKillButtonText(out string text)
    {
        text = "ResetterKilltext".GetString();
        return mode == true;
    }
    public bool OverrideKillButton(out string text)
    {
        text = "ToritenAndKabosu.Resetter_Kill";
        return mode == true;
    }

    public static Dictionary<int, Achievement> achievements = new();
    [Attributes.DelayPluginModuleInitializer]
    public static void Load()
    {
        var a1 = new Achievement(RoleInfo, 0, 0, 0, Difficulty.Bronze);
        achievements.Add(0, a1);
    }
}