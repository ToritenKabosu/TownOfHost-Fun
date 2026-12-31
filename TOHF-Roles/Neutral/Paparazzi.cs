// 考案: たそさん
// リセッターのリセットの効果受けるようになりました
using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using TownOfHost.Roles.Crewmate;
using UnityEngine;

namespace TownOfHost.Roles.Impostor;

public sealed class Paparazzi : RoleBase, IImpostor, IUsePhantomButton, ICancelSchrodingerCat, IAdditionalWinner, IResetterAid
{
    public void OnReset(PlayerControl target)
    {
        if (Resetter.canResets[(int)IResetterAid.ConvertResetRoles(RoleInfo.RoleName)] && PaparazziTookTargets.Contains(target.PlayerId))
        {
            PaparazziTookTargets.Remove(target.PlayerId);
            paparazziCount--;
            if (paparazziCount < RequiredPaparazziCountForAddWin.GetInt()) canAddWin = false;
        }
    }

    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Paparazzi),
            player => new Paparazzi(player),
            CustomRoles.Paparazzi,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Neutral,
            10003000,
            SetupOptionItem,
            "pp",
            "#301928",
            (3, 200),
            true,
            introSound: () => AudioLoader.LoadAudio("TownOfHost.Resources.Audios.FromOtoLogic.Paparazzi_Ability.wav"),
            Desc: () => string.Format("PaparazziDesc".GetString(), RequiredPaparazziCountForAddWin.GetInt(), RequiredPaparazziCountForSoloWin.GetInt(), OneRoundMaxPaparazzi.GetInt()),
            isTohfRole: true
        );
    public Paparazzi(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        target = null;
        notifyTarget = null;
        paparazziCount = 0;
        notifyMode = false;
        canAddWin = false;
        roundCount = (byte)OneRoundMaxPaparazzi.GetInt();
        if (roundCount == 0) roundCount = 255;

        PaparazziTookTargets = new();
        PaparazziTookTargetsDuringRound = new();
    }

    enum Opts
    {
        SetTargetCooldown,
        PaparazziCooldown,
        RequiredPaparazziCountForSoloWin,
        RequiredPaparazziCountForAddWin,
        OneRoundMaxPaparazzi,
        ResetsTargetEachRounds
    }

    static OptionItem SetTargetCooldown;
    static OptionItem PaparazziCooldown;
    static OptionItem RequiredPaparazziCountForSoloWin;
    static OptionItem RequiredPaparazziCountForAddWin;
    static OptionItem OneRoundMaxPaparazzi;
    static OptionItem ResetsTargetEachRounds;

    PC target;
    PC notifyTarget;
    HashSet<byte> PaparazziTookTargets; // 撮ったターゲット一覧
    HashSet<byte> PaparazziTookTargetsDuringRound;
    byte paparazziCount;
    bool notifyMode;
    bool canAddWin;
    byte roundCount;

    private static void SetupOptionItem()
    {
        SoloWinOption.Create(RoleInfo, 9, defo: 10);

        SetTargetCooldown = UtilsF.SkillCdOpt(RoleInfo, 10, Opts.SetTargetCooldown);

        PaparazziCooldown = UtilsF.SkillCdOpt(RoleInfo, 11, Opts.PaparazziCooldown);

        RequiredPaparazziCountForAddWin = UtilsF.CountOpt(RoleInfo, 12, Opts.RequiredPaparazziCountForAddWin, 3);

        RequiredPaparazziCountForSoloWin = UtilsF.CountOpt(RoleInfo, 13, Opts.RequiredPaparazziCountForSoloWin, 5);

        OneRoundMaxPaparazzi = UtilsF.CountOpt(RoleInfo, 14, Opts.OneRoundMaxPaparazzi, 3).SetZeroNotation(OptionZeroNotation.Infinity);

        ResetsTargetEachRounds = UtilsF.BoolOpt(RoleInfo, 15, Opts.ResetsTargetEachRounds, true);
    }

    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.PhantomCooldown = PaparazziCooldown.GetFloat();
    }
    public override void StartGameTasks()
    {
        CustomRoleManager.LowerOthers.Add(GetLowerTextOthers);
    }
    public override void OnDestroy() => CustomRoleManager.LowerOthers.Remove(GetLowerTextOthers);
    public float CalculateKillCooldown() => SetTargetCooldown.GetFloat();
    public override string GetLowerText(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
    {
        if (seer == null && seen == null || GameStates.IsMeeting) return "";
        seen ??= seer;
        if (seen.PlayerId != seer.PlayerId) return "";
        if (target == null || notifyTarget == null)
            return isForHud ? "" : "<size=50%>" + "PaparazziSetTargetOnKill".GetString() + "</size>";

        return isForHud ? "" : "<size=50%>" + "PaparazziWithOneClickButton".GetString() + "</size>";
    }
    // BakeCat用
    public void OnCheckMurderDontKill(MurderInfo info)
    {
        UseAbility(info);
    }
    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        info.DoKill = false;
        info.CanKill = false;

        UseAbility(info);
    }
    private void UseAbility(MurderInfo info)
    {
        if (PaparazziTookTargets.Contains(info.AttemptTarget.PlayerId) // 既に撮影済み
            || target != null // 現在の撮影ターゲットがいる
            || roundCount <= 0) return;

        target = info.AttemptTarget;

        Player.ResetKillCooldown();
        Player.RpcResetAbilityCooldown();
        Player.RpcProtectedMurderPlayer();
    }

    public void OnClick(ref bool resetkillcooldown, ref bool? fall)
    {
        if (target == null || roundCount <= 0)
        {
            fall = true;
            return;
        }
        PaparazziTookTargets.Add(target.PlayerId);
        PaparazziTookTargetsDuringRound.Add(target.PlayerId);
        paparazziCount++;
        roundCount--;
        var p = Player.GetPos();
        //Player.RpcProtectedMurderPlayer(target, target);
        Player.RpcSnapToForced(p);

        notifyMode = true;

        UtilsGameLog.AddGameLog("Paparazzi", string.Format("GameLog.Paparazzi".GetString(), Utils.GetPlayerColor(target, true)));
        UtilsGameLog.AddGameLogsub($"\n\t⇐ {Utils.GetPlayerColor(Player, true)}");

        if (Player.IsLocalPlayer())
        {
            Player.ColorFlash(new(255f, 255f, 255f));
            AudioLoader.LoadAndPlayAudio("TownOfHost.Resources.Audios.FromOtoLogic.Paparazzi_Ability.wav");
        }

        Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[0]);

        // 勝利チェック!
        if (paparazziCount >= RequiredPaparazziCountForAddWin.GetInt())
            canAddWin = true;
        if (paparazziCount >= RequiredPaparazziCountForSoloWin.GetInt())
        {
            LogInfo("soloWin!");
            canAddWin = false; // 一応
            CustomWinnerHolder.ResetAndSetAndChWinner(CustomWinner.Paparazzi, Player.PlayerId, false);
        }
        notifyTarget = target;
        target = null;
        _ = new LateTask(() =>
        {
            notifyTarget = null;
            notifyMode = false;
        }, 5f);
    }
    private string GetLowerTextOthers(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
    {
        seen ??= seer;
        if (!notifyMode) return "";
        if (notifyTarget != null && !seer.Is(notifyTarget) || !seen.Is(seer)) return "";

        return isForHud ? "" : "<size=50%>" + string.Format("PaparazziPhotographedNotifyMsg".GetString(), RequiredPaparazziCountForAddWin.GetInt(), RequiredPaparazziCountForSoloWin.GetInt()) + "</size>";
    }
    public override string MeetingAddMessage()
    {
        if (PaparazziTookTargetsDuringRound.Count > 0)
        {
            return string.Format("PaparazziTookTargetsMsg".GetString(), string.Join(',',
                PaparazziTookTargetsDuringRound.ToList().OrderBy(x => x).Select(id => Utils.GetPlayerColor(id.GetPlayerControl(), true))
                ));
        }
        return "";
    }
    public override void AfterMeetingTasks()
    {
        roundCount = (byte)OneRoundMaxPaparazzi.GetInt();
        if (roundCount == 0) roundCount = 255;

        if (ResetsTargetEachRounds.GetBool())
            target = null;

        PaparazziTookTargetsDuringRound.Clear();
    }
    public bool OverrideKillButtonText(out string text)
    {
        text = "PaparazziKilltext".GetString();
        return true;
    }
    public override string GetAbilityButtonText() => "PaparazziAbilitytext".GetString();
    public override bool OverrideAbilityButton(out string text)
    {
        text = "ToritenAndKabosu.Paparazzi_Ability";
        return true;
    }
    public bool OverrideKillButton(out string text)
    {
        text = "ToritenAndKabosu.Paparazzi_Kill";
        return true;
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        if (!Player.Is(seen ?? Player)) return "";
        return canAddWin ? Utils.AdditionalWinnerMark : "";
    }

    public override string GetProgressText(bool comms = false, bool GameLog = false)
    {
        // 追加勝利: 水色
        // 単独勝利: 黄色
        return Utils.ColorString(canAddWin ? Color.cyan : paparazziCount >= RequiredPaparazziCountForSoloWin.GetInt() ? Color.yellow : Color.gray, $"({paparazziCount}/{RequiredPaparazziCountForSoloWin.GetInt()})");
    }

    public bool CancelTeamChange(ref bool cancelKill)
    {
        cancelKill = true;
        return true;
    }

    public bool CheckWin(ref CustomRoles winnerRole) => canAddWin;

    public static Dictionary<int, Achievement> achievements = new();
    [Attributes.DelayPluginModuleInitializer]
    public static void Load()
    {
        var a1 = new Achievement(RoleInfo, 0, 0, 0, Difficulty.Bronze);
        achievements.Add(0, a1);
    }
}