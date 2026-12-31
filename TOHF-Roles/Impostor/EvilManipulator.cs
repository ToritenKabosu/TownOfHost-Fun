using System.Collections.Generic;
using AmongUs.GameOptions;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using UnityEngine;
using static TownOfHost.Modules.SelfVoteManager;

namespace TownOfHost.Roles.Impostor;

public sealed class EvilManipulator : RoleBase, IImpostor, ISelfVoter
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(EvilManipulator),
            player => new EvilManipulator(player),
            CustomRoles.EvilManipulator,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            10000200,
            SetupOptionItem,
            "em",
            OptionSort: (6, 200),
            isTohfRole: true
        );
    public EvilManipulator(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        oneGameSkillCount = (byte)OneGameMaximumSkillUsages.GetInt();
        oneMeetingSkillCount = (byte)OneMeetingMaximumSkillUsages.GetInt();
        target = null;
        votingMode = 0;
        votedTarget = null;
        manipulated = false;
    }

    enum Opts
    {
        ShowTamperNotice
    }

    enum VotingMode
    {
        /// <summary>
        /// 自投票以外なら投票可能
        /// </summary>
        Normal,
        /// <summary>
        /// 操作対象を決定
        /// </summary>
        SetTarget,
        /// <summary>
        /// 操作対象の投票先を決定
        /// </summary>
        SetTargetVote
    }

    static OptionItem OneGameMaximumSkillUsages;
    static OptionItem OneMeetingMaximumSkillUsages;
    static OptionItem ShowTamperNotice;

    byte oneGameSkillCount; // 1ゲームのスキル残り回数
    byte oneMeetingSkillCount; // 1会議のスキル残り回数
    PlayerControl target; // 操作対象のプレイヤー
    VotingMode votingMode; // 投票モード
    PlayerControl votedTarget; // ターゲットの投票先
    bool manipulated;

    private static void SetupOptionItem()
    {
        OneGameMaximumSkillUsages = UtilsF.SkillMaximumCountsOpt_Game(RoleInfo, 10);

        OneMeetingMaximumSkillUsages = UtilsF.SkillMaximumCountsOpt_Meeting(RoleInfo, 11, 1);

        ShowTamperNotice = UtilsF.BoolOpt(RoleInfo, 12, Opts.ShowTamperNotice, true);
    }
    public bool CanUseVoted() => true;
    public override bool CheckVoteAsVoter(byte votedForId, PlayerControl voter)
    {
        if (!Canuseability()) return true;

        if (Is(voter))
        {
            if (CheckSelfVoteMode(Player, votedForId, out var s))
            {
                string VoteStatusStr = (s is VoteStatus.Self) ? "セルフ" : (s is VoteStatus.Skip) ? "スキップ" : "通常投票";
                LogInfo($"CheckSelfVoteModeメソッド使ったよ。ボートステータスは{VoteStatusStr}だよ。");

                if (!voter.Is(CustomRoles.EvilManipulator))
                {
                    LogInfo("通常投票で終わり");
                    return true;
                }
                switch (votingMode)
                {
                    case VotingMode.Normal:
                        // 最大スキル使用回数に達したなら
                        if (oneGameSkillCount <= 0 || oneMeetingSkillCount <= 0)
                        {
                            LogInfo($"モード0:スキル最大使用回数に達したよ。");
                            return true;
                        }

                        if (s is not VoteStatus.Self) // 自投票ではないなら通常投票で終了
                        {
                            LogInfo($"モード0:自投票ではないので通常投票で終わりました");
                            return true;
                        }
                        votingMode = VotingMode.SetTarget;
                        Utils.SendMessage(GetString("ManipulatorVoteMode1Msg"), Player.PlayerId, GetString("ManipulatorVoteMode1Title"));
                        LogInfo($"ボートモード1に移行");
                        break;

                    case VotingMode.SetTarget:
                        if (s is VoteStatus.Self) // 自投票なら通常投票で終了
                        {
                            votingMode = 0;
                            Utils.SendMessage(GetString("ManipulatorSelfVote"), Player.PlayerId, GetString("DefaultSystemMessageTitle"));
                            LogInfo("モード1:自投票だったので終了");
                            return true;
                        }
                        if (s is VoteStatus.Skip) // スキップならモード解除
                        {
                            votingMode = 0;
                            Utils.SendMessage(GetString("ManipulatorSkip"), Player.PlayerId, GetString("DefaultSystemMessageTitle"));
                            LogInfo("モード1:スキップだったので解除");
                            return false;
                        }
                        if (!votedForId.IsPlayerVoted()) // プレイヤーが未投票なら
                        {
                            Utils.SendMessage(GetString("ManipulatorNotVotedYet"), Player.PlayerId, GetString("ManipulatorNotVotedYetTitle"));
                            LogInfo("モード1:プレイヤーが未投票");
                            return false;
                        }
                        target = votedForId.GetPlayerControl();
                        votingMode = VotingMode.SetTargetVote;
                        Utils.SendMessage(string.Format(GetString("ManipulatorVoteMode2Msg"), target.GetRealName()), Player.PlayerId, GetString("ManipulatorVoteMode2Title"));

                        if (MeetingVoteManager.Instance.AllVotes.TryGetValue(target.PlayerId, out var voteData))
                            votedTarget = voteData.VotedFor.GetPlayerControl();

                        LogInfo($"ボートモード2に移行 ターゲット:{target.GetRealName()}");
                        break;

                    case VotingMode.SetTargetVote:
                        if (s is VoteStatus.Skip) // スキップならモード解除
                        {
                            votingMode = 0;
                            Utils.SendMessage(GetString("ManipulatorSkip"), Player.PlayerId, GetString("DefaultSystemMessageTitle"));
                            LogInfo("モード2:スキップだったので解除");
                            return false;
                        }
                        UtilsF.ChangePlayerVote(target, votedForId);
                        oneGameSkillCount--;
                        oneMeetingSkillCount--;
                        Utils.SendMessage(string.Format(GetString("ManipulatorVoteMode3Msg"), target.GetRealName(), votedForId.GetPlayerControl().GetRealName(), oneGameSkillCount, oneMeetingSkillCount), voter.PlayerId, GetString("ManipulatorVoteMode3Title"));
                        LogInfo($"ひょーそーさかんりょー {target.GetRealName()} => {votedForId.GetPlayerControl().GetRealName()}");
                        votingMode = 0;

                        Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[0]);
                        achievements[1].states++;
                        if (achievements[1].states >= achievements[1].step)
                            Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[1]);

                        UtilsGameLog.AddGameLog("VoteManipulating", string.Format("GameLog.VoteManipulating".GetString(), Utils.GetPlayerColor(target, true)));
                        UtilsGameLog.AddGameLogsub($"\n\t{Utils.GetPlayerColor(votedTarget, true)} → {Utils.GetPlayerColor(votedForId.GetPlayerControl(), true)}");
                        UtilsGameLog.AddGameLogsub($"\n\t┗ {Utils.GetPlayerColor(Player, true)}(<color={Player.GetRoleColorCode()}>{"EvilManipulator".GetString()}</color>)");

                        target = null;
                        manipulated = ShowTamperNotice.GetBool();
                        break;
                }
                SetMode(Player, s is VoteStatus.Self);
                return false;
            }
        }
        return true;
    }

    public override string GetProgressText(bool comms = false, bool GameLog = false)
    {
        var isZero = oneGameSkillCount <= 0 || oneMeetingSkillCount <= 0;
        return Utils.ColorString(isZero ? Color.gray : Color.cyan, $"({(isZero ? "0" : $"{Mathf.Min(oneGameSkillCount, oneMeetingSkillCount)}")})");
    }

    public override string GetLowerText(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = true, bool isForHud = false)
    {
        seen ??= seer;
        if (!GameStates.CalledMeeting
            || oneGameSkillCount <= 0
            || oneMeetingSkillCount <= 0
            || seen.PlayerId != seer.PlayerId)
            return "";

        return isForHud ? "" : "<size=75%>" + votingMode switch
        {
            VotingMode.Normal => $"<color={Player.GetRoleColorCode()}>{"SelfVoteRoleInfoMeg".GetString()}</color>",
            VotingMode.SetTarget => $"<color={Player.GetRoleColorCode()}>{"ManipulatorSelectTarget".GetString()}</color>",
            VotingMode.SetTargetVote => $"<color={Player.GetRoleColorCode()}>{"ManipulatorSelectTargetVotingDestination".GetString()}</color>",
            _ => ""
        } + "</size>";
    }

    public override void AfterMeetingTasks()
    {
        oneMeetingSkillCount = (byte)OneMeetingMaximumSkillUsages.GetInt();
        votingMode = VotingMode.Normal;
        target = null;
        votedTarget = null;
    }
    public override string MeetingAddMessage()
    {
        if (manipulated)
        {
            manipulated = false;
            return "ManipulatorTamperMsg".GetString();
        }
        return "";
    }

    public static Dictionary<int, Achievement> achievements = new();
    [Attributes.DelayPluginModuleInitializer]
    public static void Load()
    {
        var n1 = new Achievement(RoleInfo, 0, 0, 0, Difficulty.Bronze);
        var s1 = new Achievement(RoleInfo, 1, 10, 0, Difficulty.Silver);
        achievements.Add(0, n1);
        achievements.Add(1, s1);
    }
}