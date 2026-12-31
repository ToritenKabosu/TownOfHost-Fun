// 考案: yukiさん
using System.Collections.Generic;
using System.Text;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using UnityEngine;
using static TownOfHost.Modules.SelfVoteManager;

namespace TownOfHost.Roles.Crewmate;

public sealed class MeetingReporter : RoleBase, ISelfVoter
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(MeetingReporter),
            player => new MeetingReporter(player),
            CustomRoles.MeetingReporter,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            10003400,
            SetupOptionItem,
            "mr",
            "#ADD8E6",
            (3, 200),
            isTohfRole: true
        );
    public MeetingReporter(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        count = 0;
        DeadPlayersRoom = new();
        DeadPlayersRoom.Clear();
        CustomRoleManager.OnMurderPlayerOthers.Add(OnMurderPlayerOthers);
        Max = (byte)MaxOpt.GetInt();
        Awakened = !OptAwakening.GetBool();
    }

    public override void OnDestroy()
    {
        CustomRoleManager.OnMurderPlayerOthers.Remove(OnMurderPlayerOthers);
    }

    enum Opts
    {
        RequiredTasksCount
    }

    static OptionItem RequiredTasksCount;
    static OptionItem MaxOpt;

    static OptionItem OptAwakening;
    static OptionItem OptAwakeningTaskcount;

    byte count;
    Dictionary<byte, string> DeadPlayersRoom; // 死人のいた場所
    byte Max;
    bool Awakened;

    private static void SetupOptionItem()
    {
        MaxOpt = UtilsF.SkillMaximumCountsOpt_Game(RoleInfo, 10, 2);

        RequiredTasksCount = IntegerOptionItem.Create(RoleInfo, 11, Opts.RequiredTasksCount, new(0, 30, 1), 6, false)
            .SetValueFormat(OptionFormat.Times);

        OptAwakening = BooleanOptionItem.Create(RoleInfo, 12, GeneralOption.TaskAwakening, false, false);
        OptAwakeningTaskcount = IntegerOptionItem.Create(RoleInfo, 13, GeneralOption.AwakeningTaskcount, new(1, 255, 1), 5, false, OptAwakening);
    }
    // 能力発動条件を満たさない状態で投票を能力用にロックされると、以降投票できなくなるため条件を揃える
    public bool CanUseVoted() => Canuseability() && Awakened && MyTaskState.HasCompletedEnoughCountOfTasks(RequiredTasksCount.GetInt()) && Max > count;
    private void OnMurderPlayerOthers(MurderInfo info)
    {
        var target = info.AttemptTarget;
        DeadPlayersRoom[target.PlayerId] = target.GetShipRoomName();
    }

    public override bool CheckVoteAsVoter(byte votedForId, PlayerControl voter)
    {
        if (!Awakened) return true;

        if (Is(voter))
        {
            if (!Canuseability())
            {
                LogInfo("アビリティ使用不可");
                return true;
            }
            if (!MyTaskState.HasCompletedEnoughCountOfTasks(RequiredTasksCount.GetInt()))
            {
                LogInfo("タスク数が足りない");
                return true;
            }
            if (Max <= count) return true;

            _ = CheckSelfVoteMode(Player, votedForId, out var s);
            string VoteStatusStr = (s is VoteStatus.Self) ? "セルフ" : (s is VoteStatus.Skip) ? "スキップ" : "通常投票";
            LogInfo($"CheckSelfVoteModeメソッドを使ったよ。Statusは{VoteStatusStr}だよ。");

            if (s is VoteStatus.Self)
            {
                // ここからミーティングレポート処理
                StringBuilder msg = new(); // Builderの方が良さそう
                foreach (var dict in DeadPlayersRoom)
                    msg.AppendLine($"{Utils.GetPlayerColor(dict.Key.GetPlayerControl())}: {dict.Value}");
                count++;
                Utils.SendMessage(msg.ToString(), voter.PlayerId, "MeetingReporterTitle".GetString());

                LogInfo($"スキル使用 残り: {Max - count}");
                Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[0]);
                return false;
            }
            else
            {
                LogInfo("自投票でない");
            }
        }
        return true;
    }

    public override string GetLowerText(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
    {
        seen ??= seer;
        if (!GameStates.IsMeeting || count >= Max || seen.PlayerId != seer.PlayerId) return "";
        return isForHud ? "" : "<size=50%>" + $"<color={Player.GetRoleColorCode()}>{"SelfVoteRoleInfoMeg".GetString()}</color>" + "</size>";
    }

    public override void AfterMeetingTasks()
    {
        DeadPlayersRoom.Clear();
    }

    public override string GetProgressText(bool comms = false, bool GameLog = false)
        => Utils.ColorString(Max - count != 0 ? Color.cyan : Color.gray, $"({Max - count})");

    // 自覚設定
    public override CustomRoles Misidentify() => Awakened ? CustomRoles.NotAssigned : CustomRoles.Crewmate;
    public override bool OnCompleteTask(uint taskid)
    {
        if (MyTaskState.HasCompletedEnoughCountOfTasks(OptAwakeningTaskcount.GetInt()))
        {
            if (!Awakened)
                if (!Utils.RoleSendList.Contains(Player.PlayerId))
                    Utils.RoleSendList.Add(Player.PlayerId);
            Awakened = true;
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
