// 考案: yukiさん

// 気づいたらコードが300行超えてた...
using System;
using System.Collections.Generic;
using System.Text;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;

namespace TownOfHost.Roles.Impostor;

// IKillerにしておこう...
internal class StepShifter : RoleBase, IKiller
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(StepShifter),
            player => new StepShifter(player),
            CustomRoles.StepShifter,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            10003600,
            SetupOptionItem,
            "pl",
            "#ff1919",
            (8, 200),
            Desc: () =>
            string.Format("StepShifterDesc".GetString(),
                (ReleaseAbilitysValue.GetValue(Stage1.GetValue()) + "_Desc").GetString(),
                (ReleaseAbilitysValue.GetValue(Stage2.GetValue()) + "_Desc").GetString(),
                (ReleaseAbilitysValue.GetValue(Stage3.GetValue()) + "_Desc").GetString(),
                (ReleaseAbilitysValue.GetValue(Stage4.GetValue()) + "_Desc").GetString(),
                (ReleaseAbilitysValue.GetValue(Stage5.GetValue()) + "_Desc").GetString(),
                (ReleaseAbilitysValue.GetValue(Stage6.GetValue()) + "_Desc").GetString(),
                (ReleaseAbilitysValue.GetValue(Stage7.GetValue()) + "_Desc").GetString()
                ),
            isCantSeeTeammates: true,
            isTohfRole: true
        );
    public StepShifter(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        turns = 0;
        IsImpostorVision = false;
        CanVent = false;
        CanKill = false;
        CanIdentifyFellowImpostors = false;
        CanUseSabotage = false;
        msg = string.Empty;

        BuilderMark = new StringBuilder("");
        mark = "";
        count = 0;
        NowColorCode = "";
    }

    static OptionItem Stage1;
    static OptionItem Stage2;
    static OptionItem Stage3;
    static OptionItem Stage4;
    static OptionItem Stage5;
    static OptionItem Stage6;
    static OptionItem Stage7;

    enum Opts
    {
        Stage1,
        Stage2,
        Stage3,
        Stage4,
        Stage5,
        Stage6,
        Stage7
    }

    enum ReleaseAbilitys
    {
        //None = -1,
        StepShifterDefaultCrew = 0,
        StepShifterImpostorVision,
        StepShifterCanVent,
        StepShifterImpostorCount,
        StepShifterCanKill,
        StepShifterCanIdentifyFellowImpostors,
        StepShifterCanUseSabotage
    }

    byte turns; // ターン数
    bool IsImpostorVision; // インポスターの視界かどうか
    bool CanVent;
    public static List<byte> ImpostorCountStepShifters = new(); // インポスターカウントのピーラーの数

    [Attributes.GameModuleInitializer]
    public static void ResetOnGameStart()
    {
        ImpostorCountStepShifters.Clear();
    }
    bool CanKill;
    public bool CanIdentifyFellowImpostors;
    bool CanUseSabotage;
    static Array ReleaseAbilitysValue = EnumHelper.GetAllValues<ReleaseAbilitys>(); // Descで使う用

    StringBuilder BuilderMark; // StringBuiderのマーク
    string mark; // マーク。毎フレーム?ToString呼び出すのは流石に重そうなので
    byte count; // 解放した能力数。最大6初期値0
    string NowColorCode; // カラーコード。毎フレーム?switchは流石に重そうなので

    string msg;
    ReleaseAbilitys release;

    private static void SetupOptionItem()
    {
        var names = EnumHelper.GetAllNames<ReleaseAbilitys>();

        Stage1 = StringOptionItem.Create(RoleInfo, 10, Opts.Stage1, names, 0, true);
        Stage2 = StringOptionItem.Create(RoleInfo, 11, Opts.Stage2, names, 1, true);
        Stage3 = StringOptionItem.Create(RoleInfo, 12, Opts.Stage3, names, 2, true);
        Stage4 = StringOptionItem.Create(RoleInfo, 13, Opts.Stage4, names, 3, true);
        Stage5 = StringOptionItem.Create(RoleInfo, 14, Opts.Stage5, names, 4, true);
        Stage6 = StringOptionItem.Create(RoleInfo, 15, Opts.Stage6, names, 5, true);
        Stage7 = StringOptionItem.Create(RoleInfo, 16, Opts.Stage7, names, 6, true);
    }

    // インポスターの視界
    public override void ApplyGameOptions(IGameOptions opt)
    {
        opt.SetVision(IsImpostorVision);

        if (CanVent && !(CanIdentifyFellowImpostors || CanKill))
        {
            AURoleOptions.EngineerInVentMaxTime = float.MaxValue;
            AURoleOptions.EngineerCooldown = 0.0000000001f;
        }
    }
    public override bool CanClickUseVentButton => CanVent;
    // IKillerの既定実装(CanKill=true等)を、解放状態に合わせて上書きする
    bool IKiller.CanKill => CanKill;
    bool IKiller.CanUseImpostorVentButton() => CanVent;
    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (!CanKill)
            info.DoKill = false;
    }
    public override void OnStartMeeting()
    {
        turns++;
        ReleaseAbility(out var r);
        _ = new LateTask(() =>
        {
            if (r is not /*ReleaseAbilitys.None or */ReleaseAbilitys.StepShifterDefaultCrew)
            {
                //msg = release.GetStringV2();
                release = r;
            }

            if (CanIdentifyFellowImpostors || CanKill)
                RoleTypeToImpostor();


        }, 1f, "StepShifter SetRole");
    }
    public override void OnSpawn(bool initialState = false)
    {
        if (release is not ReleaseAbilitys.StepShifterDefaultCrew)
        {
            msg = release.GetStringV2();
        }

        _ = new LateTask(() =>
        {
            msg = string.Empty;

        }, 5f, "StepShifter msg");

        if (CanIdentifyFellowImpostors || CanKill)
            RoleTypeToImpostor();

    }

    public override void AfterMeetingTasks()
    {

    }

    // 能力解放の処理
    private void ReleaseAbility(out ReleaseAbilitys release)
    {
        release = ReleaseAbilitys.StepShifterDefaultCrew;
        if (turns == 0 || turns > 7) return;

        switch (turns)
        {
            case 1:
                Release(Stage1);
                release = (ReleaseAbilitys)Stage1.GetValue();
                break;
            case 2:
                Release(Stage2);
                release = (ReleaseAbilitys)Stage2.GetValue();
                break;
            case 3:
                Release(Stage3);
                release = (ReleaseAbilitys)Stage3.GetValue();
                break;
            case 4:
                Release(Stage4);
                release = (ReleaseAbilitys)Stage4.GetValue();
                break;
            case 5:
                Release(Stage5);
                release = (ReleaseAbilitys)Stage5.GetValue();
                break;
            case 6:
                Release(Stage6);
                release = (ReleaseAbilitys)Stage6.GetValue();
                break;
            case 7:
                Release(Stage7);
                release = (ReleaseAbilitys)Stage7.GetValue();

                Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[0]);
                break;
        }
        void Release(OptionItem opt)
        {
            count++;
            NowColorCode = GetNowStageColorCode();
            BuilderMark.Append($"<color={NowColorCode}>");
            switch ((ReleaseAbilitys)opt.GetValue())
            {
                case ReleaseAbilitys.StepShifterDefaultCrew:
                    BuilderMark.Append("Ⓓ");
                    break;
                case ReleaseAbilitys.StepShifterImpostorVision:
                    IsImpostorVision = true;
                    BuilderMark.Append("⒱");
                    break;
                case ReleaseAbilitys.StepShifterCanVent:
                    CanVent = true;
                    BuilderMark.Append("Ⓥ");
                    break;
                case ReleaseAbilitys.StepShifterImpostorCount:
                    ImpostorCountStepShifters.Add(Player.PlayerId);
                    BuilderMark.Append("Ⓒ");
                    break;
                case ReleaseAbilitys.StepShifterCanKill:
                    CanKill = true;
                    RoleTypeToImpostor();
                    BuilderMark.Append("Ⓚ");
                    break;
                case ReleaseAbilitys.StepShifterCanIdentifyFellowImpostors:
                    CanIdentifyFellowImpostors = true;
                    BuilderMark.Append("Ⓕ");
                    RoleTypeToImpostor();
                    break;
                case ReleaseAbilitys.StepShifterCanUseSabotage:
                    CanUseSabotage = true;
                    BuilderMark.Append("Ⓢ");
                    break;
            }
            BuilderMark.Append("</color>");
            mark = BuilderMark.ToString();
        }
    }

    /// <summary>
    /// 今の段階の色を返す
    /// </summary>
    private string GetNowStageColorCode()
        => count switch
        {
            0 => "#8cffff",
            1 => "#9fd6e5",
            2 => "#b2adcc",
            3 => "#c584b2",
            4 => "#d85b99",
            5 => "#eb327f",
            6 => "#ff1919",
            _ => "#ff1919"
        };

    /// <summary>
    /// PlayerのRoleTypeをImpostorに<br/>
    /// CanIdentifyFellowImpostorsならImpostorからは見える
    /// </summary>
    private void RoleTypeToImpostor()
    {
        // Saviorから
        RoleTypes type = RoleTypes.Impostor;

        foreach (var pc in PlayerCatch.AllAlivePlayerControls)
        {
            var role = pc.GetCustomRole();
            if (Is(pc) || (CanIdentifyFellowImpostors && pc.GetCustomRole().IsImpostor()))
                pc.RpcSetRoleDesync(type, Player.GetClientId());

            if (!Is(pc) && !CanIdentifyFellowImpostors)
                pc.RpcSetRoleDesync(RoleTypes.Scientist, Player.GetClientId());
        }

        if (Is(PlayerControl.LocalPlayer))
        {
            PlayerControl.LocalPlayer.StartCoroutine(PlayerControl.LocalPlayer.CoSetRole(type, Main.SetRoleOverride));
            RoleManager.Instance.SetRole(PlayerControl.LocalPlayer, type);
        }

        Player.SetKillCooldown(Main.NormalOptions.KillCooldown);
        LogInfo("RoleTypeをImpにしました");
    }

    public override string GetLowerText(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
        => Is(seer) && Is(seen ?? seer) && msg != string.Empty ?
        isForHud ? "" : "<size=50%>" + (string.Format("StepShifterAbilityReleaseMsg".GetString(), msg)) + "</size>"
        : "";

    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        // 自分にだけ表示する
        if (!Is(seer) || !Is(seen ?? seer)) return "";
        return mark is not "" ? mark : "<color=#8cffff>Ⓓ</color>";
    }

    public bool CanUseSabotageButton() => CanUseSabotage;

    public override void CheckWinner(GameOverReason reason)
    {
        if (CustomWinnerHolder.WinnerTeam is CustomWinner.Impostor && !CanKill)
            Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[1]);
    }

    public static Dictionary<int, Achievement> achievements = new();
    [Attributes.DelayPluginModuleInitializer]
    public static void Load()
    {
        var a1 = new Achievement(RoleInfo, 0, 0, 0, Difficulty.Bronze);
        var a2 = new Achievement(RoleInfo, 1, 0, 0, Difficulty.Silver);
        achievements.Add(0, a1);
        achievements.Add(1, a2);
    }
}