// 移植: ExtremeRoles様
using System;
using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using UnityEngine;

namespace TownOfHost.Roles.Neutral;

internal class Yandere : RoleBase, ILNKiller, ICancelSchrodingerCat, ICustomizeRoleHint
{
    // (RoleInfoの定義等は元のまま変更なしのため省略せずに記載します)
    public static readonly SimpleRoleInfo RoleInfo =
    SimpleRoleInfo.Create(
        typeof(Yandere),
        player => new Yandere(player),
        CustomRoles.Yandere,
        () => RoleTypes.Impostor,
        CustomRoleTypes.Neutral,
        10002100,
        SetupOptionItem,
        "yd",
        "#d52d87",
        (5, 201),
        true,
        assignInfo: new RoleAssignInfo(CustomRoles.Yandere, CustomRoleTypes.Neutral),
        from: From.ExtremeRoles,
        countType: CountTypes.Yandere,
        Desc: () => string.Format("YandereDesc".GetString()
            , DistanceFromCrushToRegisterJamaMono.GetFloat()
            , TimeToRegisterJamaMono.GetInt()
            , YandereDefaultKillCooldown.GetInt()
            , KillCooldownReductionWhenKillJamaMono.GetInt()
            , KillCooldownPenaltyWhenKillNotJamaMono.GetInt()
            , TimeFromLoseJamaMonoToGoMad.GetInt()
            ),
        introSound: () => GetIntroSound(RoleTypes.Impostor),
        isTohfRole: true
    );

    public Yandere(PlayerControl player)
    : base(
        RoleInfo,
        player,
        () => HasTask.False
    )
    {
        Crush = UtilsF.RandomPlayer(Player);
        LogInfo($"{Player.GetRealName()}の片思いの人は{Crush.GetRealName()}です");

        if (CanKill == null) CanKill = new Dictionary<byte, bool>();
        CanKill[Player.PlayerId] = false;

        JamaMonoIds = new List<byte>();

        IsMadMode = false;
        IsPendingMadMode = false;
        IsMadModeFromTimer = false;

        killCool = YandereDefaultKillCooldown.GetFloat();
        Seconds = new Dictionary<byte, float>();
        WithoutJamamonoSeconds = 0f;

        CrushArrow = "";
        arrowscount = 0;

        CustomRoleManager.MarkOthers.Add(GetMarkOthers);
    }

    public string GetRoleHint() => string.Format("YandereCHint".GetString(), Crush.GetNetworkedPlayerInfo().GetLogPlayerName());

    enum Opts
    {
        HasDifferentVisionSettings,
        YandereVision,
        GiveMoonYandere,
        KillCooldownReductionWhenKillJamaMono,
        KillCooldownPenaltyWhenKillNotJamaMono,
        DistanceFromCrushToRegisterJamaMono,
        TimeToRegisterJamaMono,
        TimeFromLoseJamaMonoToGoMad,
        ShowArrowToCrush,
        ShowArrowToJamaMono,
        TimeUntilRampageWithoutJamaMono,
        YandereDefaultKillCooldown,
        CanVent,
        IfSuitorConfessed,
        IfSuitorConfessedAndSuitorIsJamamono
    }

    static OptionItem HasDifferentVisionSettings;
    static OptionItem Vision;
    static OptionItem GiveMoon;
    static OptionItem KillCooldownReductionWhenKillJamaMono;
    static OptionItem KillCooldownPenaltyWhenKillNotJamaMono;
    static OptionItem DistanceFromCrushToRegisterJamaMono;
    static OptionItem TimeToRegisterJamaMono;
    static OptionItem TimeFromLoseJamaMonoToGoMad;
    static OptionItem ShowArrowToCrush;
    static OptionItem ShowArrowToJamaMono;
    static OptionItem YandereDefaultKillCooldown;
    static OptionItem CanVent;

    public PC Crush;
    public List<byte> JamaMonoIds;

    // 暴走モード管理用フラグを整理
    bool IsMadMode; // 現在暴走しているか
    bool IsPendingMadMode; // 次の会議終了後に暴走する待機状態か
    bool IsMadModeFromTimer; // タイマー発動による一時的な暴走か（次の次の会議で解除するため）

    float killCool;
    ByteFloatDict Seconds;
    float WithoutJamamonoSeconds;

    string CrushArrow;
    byte arrowscount;
    public static ByteBoolDict CanKill;

    private static void SetupOptionItem()
    {
        SoloWinOption.Create(RoleInfo, 9, defo: 10);
        HasDifferentVisionSettings = BooleanOptionItem.Create(RoleInfo, 10, Opts.HasDifferentVisionSettings, false, false);
        Vision = FloatOptionItem.Create(RoleInfo, 11, Opts.YandereVision, new(0.1f, 10f, 0.1f), 3f, false).SetParent(HasDifferentVisionSettings).SetValueFormat(OptionFormat.Multiplier);
        GiveMoon = BooleanOptionItem.Create(RoleInfo, 12, Opts.GiveMoonYandere, true, false);
        KillCooldownReductionWhenKillJamaMono = FloatOptionItem.Create(RoleInfo, 13, Opts.KillCooldownReductionWhenKillJamaMono, new(0.1f, 60f, 0.1f), 5f, false).SetValueFormat(OptionFormat.Seconds);
        KillCooldownPenaltyWhenKillNotJamaMono = FloatOptionItem.Create(RoleInfo, 14, Opts.KillCooldownPenaltyWhenKillNotJamaMono, new(0.1f, 60f, 0.1f), 8f, false).SetValueFormat(OptionFormat.Seconds);
        DistanceFromCrushToRegisterJamaMono = FloatOptionItem.Create(RoleInfo, 15, Opts.DistanceFromCrushToRegisterJamaMono, new(0.1f, 10f, 0.1f), 2f, false).SetValueFormat(OptionFormat.Multiplier);
        TimeToRegisterJamaMono = IntegerOptionItem.Create(RoleInfo, 16, Opts.TimeToRegisterJamaMono, new(0, 20, 1), 5, false).SetValueFormat(OptionFormat.Seconds);
        TimeFromLoseJamaMonoToGoMad = IntegerOptionItem.Create(RoleInfo, 17, Opts.TimeFromLoseJamaMonoToGoMad, new(0, 180, 5), 100, false).SetValueFormat(OptionFormat.Seconds);
        ShowArrowToCrush = BooleanOptionItem.Create(RoleInfo, 18, Opts.ShowArrowToCrush, true, false);
        ShowArrowToJamaMono = BooleanOptionItem.Create(RoleInfo, 19, Opts.ShowArrowToJamaMono, true, false);
        YandereDefaultKillCooldown = FloatOptionItem.Create(RoleInfo, 21, Opts.YandereDefaultKillCooldown, new(5f, 180f, 1f), 35f, false).SetValueFormat(OptionFormat.Seconds);
        CanVent = BooleanOptionItem.Create(RoleInfo, 22, Opts.CanVent, false, false);
    }

    public bool CanUseSabotageButton() => false;
    public override bool CanClickUseVentButton => CanVent.GetBool();
    public override bool OnEnterVent(PlayerPhysics physics, int ventId) => CanVent.GetBool();
    public override bool CanVentMoving(PlayerPhysics physics, int ventId) => !CanVent.GetBool();

    public override void ApplyGameOptions(IGameOptions opt)
    {
        if (HasDifferentVisionSettings.GetBool())
            opt.SetFloat(FloatOptionNames.ImpostorLightMod, Vision.GetFloat());
        if (GiveMoon.GetBool() && !Player.Is(CustomRoles.Moon))
            Player.RpcSetCustomRole(CustomRoles.Moon);
    }

    public override void StartGameTasks()
    {
        if (Crush == null) Crush = UtilsF.RandomPlayer(Player);
        TargetArrow.Remove(Player.PlayerId, Crush.PlayerId);
        TargetArrow.Add(Player.PlayerId, Crush.PlayerId);
        CrushArrow = TargetArrow.GetArrows(Player, Crush.PlayerId);
        arrowscount++;

        UtilsGameLog.AddGameLog("Yandere", string.Format("GameLog.YandereCrush".GetString(), Utils.GetPlayerColor(Crush, true), Utils.GetPlayerColor(Player, true)));
    }

    public override void OnSpawn(bool initialState)
    {
        if (JamaMonoIds.Any() || IsMadMode)
            Player.SetKillCooldown(killCool);
        else
            Player.SetKillCooldown(255f);
    }

    public override void OnStartMeeting()
    {
        killCool = YandereDefaultKillCooldown.GetFloat();

        // タイマーによる暴走モードは「次の次の会議開始まで」なのでここで解除
        if (IsMadModeFromTimer)
        {
            IsMadMode = false;
            IsMadModeFromTimer = false;
            LogInfo($"{Player.GetRealName()}の時限式暴走状態を解除");
            UtilsGameLog.AddGameLog("YandereLiftedMadMode", string.Format("GameLog.YandereLiftedMadMode".GetString(), Utils.GetPlayerColor(Player, true)));
        }
    }

    public override void AfterMeetingTasks()
    {
        // タイマーによる暴走待機状態だった場合、この会議終了後から暴走開始
        if (IsPendingMadMode)
        {
            IsPendingMadMode = false;
            IsMadMode = true;
            IsMadModeFromTimer = true; // 解除フラグ用
            Player.SetKillCooldown(YandereDefaultKillCooldown.GetFloat());
            Player.RpcProtectedMurderPlayer();
            LogInfo($"{Player.GetRealName()}が時限式暴走状態に突入");

            UtilsGameLog.AddGameLog("YandereGoesMadMode", string.Format("GameLog.YandereGoesMadMode".GetString(), Utils.GetPlayerColor(Player, true)));
        }
    }

    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        if (seer.PlayerId == Player.PlayerId && seen.PlayerId == Crush.PlayerId)
            return $" <color={UtilsRoleText.GetRoleColorCode(CustomRoles.Yandere)}>♥</color>";
        if (seer.PlayerId == Player.PlayerId && JamaMonoIds.Contains(seen.PlayerId))
            return $" <color=#3d3d3d>×</color>";

        if (seer.PlayerId != Player.PlayerId || seen.PlayerId != Player.PlayerId) return "";
        if (!ShowArrowToCrush.GetBool() && !ShowArrowToJamaMono.GetBool()) return "";

        string mark = "\n";
        if (ShowArrowToCrush.GetBool())
        {
            var arrow = TargetArrow.GetArrows(seer, Crush.PlayerId);
            if (!string.IsNullOrEmpty(arrow) && arrow.Length >= 1)
                mark += $"<color={UtilsRoleText.GetRoleColorCode(CustomRoles.Yandere)}>{arrow[..1]}</color> ";
        }
        if (ShowArrowToJamaMono.GetBool() && JamaMonoIds.Any())
        {
            // 矢印ごとに色タグを付けると名前が長くなりすぎるため、色タグは1回だけにする
            mark += "\n<#ff0000>";
            foreach (byte jamamonoId in JamaMonoIds)
                mark += $"{TargetArrow.GetArrows(seer, jamamonoId)} ";
            mark += "</color>";
        }
        return mark;
    }

    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (Crush.Is(info.AttemptTarget) || (!JamaMonoIds.Any() && !IsMadMode))
        {
            info.CanKill = false;
            info.DoKill = false;
            return;
        }
    }

    public bool CancelTeamChange(ref bool cancelKill)
    {
        cancelKill = false;
        return true;
    }

    public void OnMurderPlayerAsKiller(MurderInfo info)
    {
        OnMurderTasks(info.AttemptTarget);
    }

    public override bool GetTemporaryName(ref string name, ref bool NoMarker, bool isForMeeting, PlayerControl seer, PlayerControl seen = null)
    {
        seen ??= seer;
        if (seer.PlayerId != Player.PlayerId || !Crush.IsAlive()) return false;

        for (int loop = 0; loop < arrowscount; loop++)
            name += "\n";

        name += $"\n<size=30%>\n</size>{Player.GetRealName().RemoveHtmlTags()}";
        return true;
    }

    bool lastCrushAlive = true;

    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!GameStates.IsInGame || !GameStates.introDestroyed || !AmongUsClient.Instance.AmHost) return;

        bool crushAlive = Crush != null && Crush.IsAlive();
        if (crushAlive != lastCrushAlive)
        {
            lastCrushAlive = crushAlive;
            UtilsNotifyRoles.NotifyRoles(OnlyMeName: true, ForceLoop: false, SpecifySeer: Player);
        }

        // 片思いの人が死んだ際の暴走チェック
        if (!crushAlive && !IsMadMode)
        {
            IsMadMode = true;
            IsPendingMadMode = false; // 待機状態も上書き
            IsMadModeFromTimer = false; // 永続なのでタイマーフラグは解除
            Player.SetKillCooldown(YandereDefaultKillCooldown.GetFloat());
            Player.RpcProtectedMurderPlayer();
            LogInfo($"片思いの人が死んだため、{Player.GetRealName()}が永続暴走状態になった");
            UtilsGameLog.AddGameLog("YandereGoesMadMode", string.Format("GameLog.YandereGoesMadMode".GetString(), Utils.GetPlayerColor(Player, true)));
        }

        var pos = Player.GetPos();

        // 邪魔者チェック
        foreach (var pc in PlayerCatch.AllAlivePlayerControls)
        {
            try
            {
                if (JamaMonoIds.Contains(pc.PlayerId) || pc.PlayerId == Player.PlayerId || pc.PlayerId == Crush.PlayerId)
                    continue;

                var pcPos = pc.GetPos();
                if (Vector2.Distance(pos, pcPos) > DistanceFromCrushToRegisterJamaMono.GetFloat())
                    continue;

                if (!Seconds.ContainsKey(pc.PlayerId)) Seconds.Add(pc.PlayerId, 0f);
                Seconds[pc.PlayerId] += Time.fixedDeltaTime;

                if (Seconds[pc.PlayerId] >= TimeToRegisterJamaMono.GetFloat())
                {
                    SetNewJamaMono(pc.PlayerId);
                    LogInfo($"{pc.GetRealName()}が{Player.GetRealName()}の邪魔者になった");
                }
            }
            catch (Exception ex)
            {
                LogError($"OnFixedUpdateでエラーが!!\n{ex.Message}\n{ex.StackTrace}");
            }
        }

        if (!JamaMonoIds.Any())
        {
            WithoutJamamonoSeconds += Time.fixedDeltaTime;

            // 規定秒数経過 かつ まだ暴走していない かつ 待機状態でもない場合
            if (WithoutJamamonoSeconds >= TimeFromLoseJamaMonoToGoMad.GetFloat() && !IsMadMode && !IsPendingMadMode)
            {
                IsPendingMadMode = true;
                LogInfo($"{Player.GetRealName()}：邪魔者が{TimeFromLoseJamaMonoToGoMad.GetInt()}秒間発生しなかったため、次回の会議終了後から暴走します");
            }
        }
        else
        {
            WithoutJamamonoSeconds = 0f;
        }

        CanKill[Player.PlayerId] = JamaMonoIds.Any() || IsMadMode;
    }

    public override void CheckWinner(GameOverReason reason)
    {
        if (CustomWinnerHolder.WinnerRoles.Contains(CustomRoles.NotAssigned) || CustomWinnerHolder.WinnerTeam == CustomWinner.Draw) return;
        TargetArrow.Remove(Player.PlayerId, Crush.PlayerId);

        // 自分以外の生存者を取得
        var others = PlayerCatch.AllAlivePlayerControls
            .Where(pc => pc.PlayerId != Player.PlayerId && pc.PlayerId != Crush.PlayerId)
            .ToList();

        // 自分が生存しているか
        bool isYandereAlive = Player.IsAlive();
        // 片思いの人が生存しているか
        bool isCrushAlive = Crush.IsAlive();
        // インポスター陣営及びキル陣営が全滅しているか
        bool noOtherKillers = !others.Any(pc => pc.GetCustomRole().IsImpostor() || pc.IsNeutralKiller());
        // 生存者が無害陣営のみか(クルーなど)
        bool allOthersAreSafe = others.All(pc => !pc.GetCustomRole().IsImpostor() && !pc.IsNeutralKiller());

        // 単独勝利チェック(残り2人 かつ 相手が無害)
        if (PlayerCatch.AllAlivePlayersCount == 2 && isYandereAlive && others.Count == 1 && noOtherKillers)
        {
            CustomWinnerHolder.ResetAndSetAndChWinner(CustomWinner.Yandere, Player.PlayerId);
            return; // 単独勝利なのでここで終了
        }

        // 共存勝利チェック(条件1～4をすべて満たす)
        if (isYandereAlive && isCrushAlive && noOtherKillers && allOthersAreSafe)
        {
            CustomWinnerHolder.ResetAndSetAndChWinner(CustomWinner.Yandere, Player.PlayerId);
            if (!CustomWinnerHolder.WinnerIds.Contains(Player.PlayerId))
                CustomWinnerHolder.WinnerIds.Add(Player.PlayerId);
            if (!CustomWinnerHolder.WinnerIds.Contains(Crush.PlayerId))
                CustomWinnerHolder.WinnerIds.Add(Crush.PlayerId);
        }
    }

    private void SetNewJamaMono(byte id)
    {
        if (JamaMonoIds.Contains(id)) return;
        JamaMonoIds.Add(id);

        Player.KillFlash();
        Seconds.Remove(id);

        TargetArrow.Add(Player.PlayerId, id);
        arrowscount++;

        if (JamaMonoIds.Count == 1 && !IsMadMode) // 暴走モード中でなければキルクールリセット
            Player.SetKillCooldown(killCool);

        UtilsGameLog.AddGameLog("JamaMono", string.Format("GameLog.SetNewJamaMono".GetString(), Utils.GetPlayerColor(Player, true), Utils.GetPlayerColor(id.GetPlayerControl(), true)));
        UtilsNotifyRoles.NotifyRoles(OnlyMeName: true, ForceLoop: false, SpecifySeer: Player);
    }

    private void OnMurderTasks(PlayerControl target)
    {
        // 邪魔者キル時の処理
        if (JamaMonoIds.Contains(target.PlayerId))
        {
            killCool -= KillCooldownReductionWhenKillJamaMono.GetFloat();
            killCool = Mathf.Max(0f, killCool); // マイナスにならないように
            Player.SetKillCooldown(killCool);

            JamaMonoIds.Remove(target.PlayerId);
            TargetArrow.Remove(Player.PlayerId, target.PlayerId);
            arrowscount--;
            UtilsNotifyRoles.NotifyRoles(OnlyMeName: true, ForceLoop: false, SpecifySeer: Player);
        }
        else // 邪魔者以外キル時のペナルティ
        {
            killCool += KillCooldownPenaltyWhenKillNotJamaMono.GetFloat();
            Player.SetKillCooldown(killCool);
        }

        // 邪魔者がいなくなり、かつ暴走モードでなければキル不可に
        if (!JamaMonoIds.Any() && !IsMadMode)
        {
            Player.SetKillCooldown(255f);
        }
    }

    private string GetMarkOthers(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        if (seer.IsAlive()) return ""; // 生きてる人は見えないように

        if (seen.PlayerId == Crush.PlayerId)
            return $" <color={UtilsRoleText.GetRoleColorCode(CustomRoles.Yandere)}>♥</color>";
        if (JamaMonoIds.Contains(seen.PlayerId))
            return $" <color=#3d3d3d>×</color>";

        return "";
    }
}