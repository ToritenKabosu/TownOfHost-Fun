using System;
using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using UnityEngine;

namespace TownOfHost.Roles.Neutral;

public sealed class Seeker : RoleBase, IKiller, IUsePhantomButton, ICancelSchrodingerCat
{
    public static readonly SimpleRoleInfo RoleInfo =
            SimpleRoleInfo.Create(
                typeof(Seeker),
                player => new Seeker(player),
                CustomRoles.Seeker,
                () => RoleTypes.Phantom,
                CustomRoleTypes.Neutral,
                10005500,
                SetupOptionItem,
                "sek",
                "#bc1fff",
                (5, 202),
                true,
                Desc: () => string.Format("SeekerDesc".GetString(), InquiryDuration.GetFloat(), NumberOfCorrectRoleGuessesForWin.GetInt()),
                isTohfRole: true
            );
    public Seeker(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        nowUse = false;
        nowUseInquiry = false;
        nowInfo = null;
        inquiryTargets = new();
        succsesTargets = new();

        count = (byte)NumberOfCorrectRoleGuessesForWin.GetInt();
        inquiryRemainingCount = (byte)InquiryMax.GetInt();
        failed = false;

        ExileWaitPlayer = 255;

        nickName = "";
    }

    enum Op
    {
        InquiryCooldown,
        InquiryDuration,
        InquiryRange,
        InquiryMax,
        DeductionMeetingCooldown,
        DeductionMeetingTime,
        DeductionMeetingCantChatOpt,
        NoMeetingsDuringCommsSabotage,
        NumberOfCorrectRoleGuessesForWin
    }

    public static OptionItem
        InquiryCooldown,
        InquiryDuration,
        InquiryRange,
        InquiryMax,
        DeductionMeetingCooldown,
        DeductionMeetingTime,
        DeductionMeetingCantChat,
        NoMeetingsDuringCommsSabotage,
        NumberOfCorrectRoleGuessesForWin
        ;
    public static byte ExileWaitPlayer; // 追放待ちプレイヤー

    private bool _nowUse;

    // 特殊会議中か
    public bool nowUse
    {
        get => _nowUse;
        set
        {
            _nowUse = value;
            SendSyncNowUseRpc(value);
        }
    }
    public static PlayerControl GetSeeker() => PlayerCatch.AllPlayerControls.FirstOrDefault(pc => pc.Is(CustomRoles.Seeker));
    public static bool NowUse(PlayerControl pc) => (pc.GetRoleClass() as Seeker)?.nowUse ?? false;
    public static void SetNowUse(PlayerControl pc, bool nowUse) => (pc.GetRoleClass() as Seeker)?.nowUse = nowUse;

    bool nowUseInquiry;
    InquityTimerInfo nowInfo;
    HashSet<byte> inquiryTargets;
    HashSet<byte> succsesTargets;

    public byte count; // 推測成功回数
    byte inquiryRemainingCount; // 探求残り回数
    public bool failed; // 推測失敗したか

    string nickName;

    public class InquityTimerInfo
    {
        public PlayerControl target;
        public float timer;
        public InquityTimerInfo(PlayerControl target, float timer)
        {
            this.target = target;
            this.timer = timer;
        }
    }

    enum Rpc_types
    {
        SyncNowInfo,
        SetInquryTarget,
        SyncNowUse
    }

    private static void SetupOptionItem()
    {
        SoloWinOption.Create(RoleInfo, 9, CustomRoles.Seeker);
        InquiryCooldown = UtilsF.SkillCdOpt(RoleInfo, 10, Op.InquiryCooldown, 25f);
        InquiryDuration = UtilsF.SkillCdOpt(RoleInfo, 11, Op.InquiryDuration, 3f);
        InquiryRange = FloatOptionItem.Create(RoleInfo, 12, Op.InquiryRange, new(1.25f, 5f, 0.25f), 1.75f, false).SetValueFormat(OptionFormat.Multiplier);
        InquiryMax = UtilsF.SkillMaximumCountsOpt_Game(RoleInfo, 13, 4, Op.InquiryMax);
        DeductionMeetingCooldown = UtilsF.SkillCdOpt(RoleInfo, 14, Op.DeductionMeetingCooldown, 40);
        DeductionMeetingTime = IntegerOptionItem.Create(RoleInfo, 15, Op.DeductionMeetingTime, new(1, 180, 1), 30, false);
        DeductionMeetingCantChat = UtilsF.BoolOpt(RoleInfo, 16, Op.DeductionMeetingCantChatOpt, false);
        NoMeetingsDuringCommsSabotage = UtilsF.BoolOpt(RoleInfo, 17, Op.NoMeetingsDuringCommsSabotage, false);
        NumberOfCorrectRoleGuessesForWin = UtilsF.CountOpt(RoleInfo, 18, Op.NumberOfCorrectRoleGuessesForWin, 3);
    }

    public bool CancelTeamChange(ref bool cancelKill) => true;
    public float CalculateKillCooldown() => nowUseInquiry ? InquiryDuration.GetFloat() : InquiryCooldown.GetFloat();
    public bool CanUseSabotageButton() => false;
    public override bool CanClickUseVentButton => false;
    public override void ApplyGameOptions(IGameOptions opt)
    {
        opt.SetVision(false);
        AURoleOptions.PhantomCooldown = DeductionMeetingCooldown.GetFloat();
    }

    // 探求
    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        info.DoKill = false;
        if (!nowUseInquiry && inquiryRemainingCount > 0)
        {
            LogInfo($"{info.AttemptTarget.GetRealName()}を探求開始");
            nowInfo = new(info.AttemptTarget, InquiryDuration.GetFloat());
            SendSyncNowInfoRpc(info.AttemptTarget.PlayerId, false, InquiryCooldown.GetFloat());
            nowUseInquiry = true;
            Player.ResetKillCooldown();
            Player.RpcProtectedMurderPlayer();
        }
    }
    public override void OnFixedUpdate(PlayerControl player)
    {
        try
        {
            if (nowInfo is not null)
            {
                if (nowInfo.target == null || nowInfo.target.Data == null || nowInfo.target.Data.Disconnected)
                {
                    nowInfo = null;
                    nowUseInquiry = false;
                    return;
                }

                if (InquiryRange.GetFloat() < nowInfo.target.GetDis(Player))
                {
                    LogInfo($"{Player.GetRealName()}:{nowInfo.target.GetRealName()}が離れたのでキャンセル");
                    nowInfo = null;
                    nowUseInquiry = false;
                    return;
                }
                else nowInfo.timer -= Time.fixedDeltaTime;

                if (nowInfo.timer <= 0f)
                {
                    LogInfo($"{Player.GetRealName()}: 探求完了");
                    if (inquiryRemainingCount > 0) inquiryRemainingCount--;
                    var id = nowInfo.target.PlayerId;
                    inquiryTargets.Add(id);
                    SendSetInquryTargetRpc(id);
                    nowInfo = null;
                    SendSyncNowInfoRpc(id, true, 0f); // 一応正しいId送るけど255にしてもいい
                    Player.ResetKillCooldown();
                    Player.RpcProtectedMurderPlayer();
                    _ = new LateTask(() =>
                    {
                        UtilsNotifyRoles.NotifyRoles();
                    }, 0.8f, "Seeker_Update Name");
                    nowUseInquiry = false;
                    LogInfo($"{Player.GetRealName()}: 探求処理終了");

                    Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[0]);
                }
            }
        }
        catch (NullReferenceException ex)
        {
            LogError($"Null例外: {ex.Message} | {ex.StackTrace}");
        }
    }
    public override void OverrideDisplayRoleNameAsSeer(PlayerControl seen, ref bool enabled, ref Color roleColor, ref string roleText, ref bool addon)
    {
        if (!inquiryTargets.Contains(seen.PlayerId)) return;
        enabled = true;
        var team = seen.GetCustomRole().GetRoleInfo().CustomRoleType;
        if (team == CustomRoleTypes.Madmate) team = CustomRoleTypes.Impostor;
        roleColor = team switch
        {
            CustomRoleTypes.Impostor => ModColors.ImpostorRed,
            //CustomRoleTypes.Madmate => ModColors.ImpostorRed,
            CustomRoleTypes.Crewmate => ModColors.CrewMateBlue,
            CustomRoleTypes.Neutral => ModColors.NeutralGray,
            _ => ModColors.CrewMateBlue
        };
        roleText = team.GetStringV2() + "Team".GetString();
        addon = false;
    }

    // 推測会議
    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        AdjustKillCooldown = false;
        ResetCooldown = false;
        if (NoMeetingsDuringCommsSabotage.GetBool() && Utils.IsActive(SystemTypes.Comms))
        {
            Logger.Info($"Seeker OnClick blocked by Comms: CanUseAbility={Main.CanUseAbility}", "SeekerDiag");
            return;
        }

        Logger.Info($"Seeker OnClick: CanUseAbility={Main.CanUseAbility}, Comms={Utils.IsActive(SystemTypes.Comms)}, host={UtilsF.GetHost()?.GetRealName() ?? "null"}", "SeekerDiag");
        nowUse = true;
        var host = UtilsF.GetHost();
        ReportDeadBodyPatch.ExReportDeadBody(host, host.GetNetworkedPlayerInfo(), false, "SeekerDeductionMeeting".GetString(), RoleInfo.RoleColorCode);
    }
    public override void OnStartMeeting()
    {
        if (nowUse)
            _ = new LateTask(() =>
            Utils.SendMessage((!DeductionMeetingCantChat.GetBool() ? "DeductionMeetingDesc1" : "DeductionMeetingDesc2").GetString(), title: "DeductionMeetingTitle".GetString())
            , 1.8f, "Seeker_Send_DeductionMeetingMsg");
    }

    // キャンセルしない: false
    // キャンセルする: true
    // 会議終わらせる: null
    public static bool? CheckGuess(PlayerControl user, string text)
    {
        if (!NowUse(user)) return false;
        if (!user.Is(CustomRoles.Seeker)) return false;

        text = text.ToLower().TrimStart().TrimEnd();

        bool bt = false;
        string[] args = text.Split(' ');
        if (args[0] != "/cmd" || args.Length <= 1)
        {
            return false;
        }
        args = args.Skip(1).ToArray();
        if (args[0].StartsWith("/") is false) args[0] = $"/{args[0]}";
        if (args[0].StartsWith("/bt")) bt = true;

        if (user.GetRoleClass() is Seeker seeker)
        {
            if (bt)
            {
                if (!GuessManager.MsgToPlayerAndRole(text, out byte targetId, out CustomRoles role, out string error))
                {
                    seeker.LogInfo($"ゲスエラー: {error}");
                    Utils.SendMessage(error, user.PlayerId, "<#e6b422>" + GetString("GuessErrortitle") + "</color>");
                    return true;
                }

                if (seeker.succsesTargets.Contains(targetId)) return true;

                var target = targetId.GetPlayerControl();
                var tarRole = target.GetCustomRole();
                if (user.PlayerId == target.PlayerId)
                {
                    seeker.LogInfo($"自身を推測");
                    Utils.SendMessage(GetString("SeekerGuesssuicide"), user.PlayerId, Utils.ColorString(Color.cyan, GetString("Guesssuicidetitle")));
                    return true;
                }

                // 役職チェック
                if (role.IsSubRole())
                {
                    seeker.LogInfo("SubRoleなのでキャンセル");
                    return true;
                }

                if (((int)role) == ((int)tarRole))
                {
                    seeker.LogInfo($"{user.GetRealName()}: {target.GetRealName()}を{role}で推測して成功");
                    if (seeker.count > 0) seeker.count--;
                    seeker.succsesTargets.Add(target.PlayerId);
                    Achievements.RpcCompleteAchievement(seeker.Player.PlayerId, 0, achievements[1]);

                    // 勝利した時自身を追放
                    if (seeker.count <= 0)
                    {
                        if (CustomWinnerHolder.ResetAndSetAndChWinner(CustomWinner.Seeker, seeker.Player.PlayerId, false))
                            CustomWinnerHolder.NeutralWinnerIds?.Add(seeker.Player.PlayerId);

                        ExileWaitPlayer = user.PlayerId;
                        seeker.nickName = user.GetRealName().RemoveHtmlTags();
                        string exiledmsg = "SeekerExiledForWin".GetString() + "<size=0>";

                        if (user.IsHost())
                            Main.nickName = exiledmsg;
                        else
                            user.RpcSetName(exiledmsg);

                        Achievements.RpcCompleteAchievement(seeker.Player.PlayerId, 0, achievements[3]);
                    }

                    return null;
                }
                else
                {
                    seeker.LogInfo($"{user.GetRealName()}: {target.GetRealName()}({target.GetCustomRole()})を{role}で推測して失敗....");
                    seeker.failed = true;
                    ExileWaitPlayer = user.PlayerId;

                    seeker.nickName = user.GetRealName().RemoveHtmlTags();
                    string exiledmsg = "SeekerFailed".GetString() + "<size=0>";

                    if (user.IsHost())
                        Main.nickName = exiledmsg;
                    else
                        user.RpcSetName(exiledmsg);

                    //user.Suicide(deathReason: CustomDeathReason.Vote);
                    user.RpcExileV2();

                    Achievements.RpcCompleteAchievement(seeker.Player.PlayerId, 0, achievements[2]);
                    return null;
                }
            }
        }
        return bt;
    }

    // 元々失敗/勝利時に自身を追放するつもりだったけど、色々バグるので辞めた
    public override void OnExileWrapUp(NetworkedPlayerInfo exiled, ref bool DecidedWinner)
    {/*
        if (exiled == null) return;
        // 自分が吊られて勝利条件満たしてる
        if ((exiled?.PlayerId ?? 255) == (Player?.PlayerId ?? 254) && count <= 0)
        {
            DecidedWinner = true;
            if (CustomWinnerHolder.ResetAndSetAndChWinner(CustomWinner.Seeker, Player.PlayerId, false))
                CustomWinnerHolder.NeutralWinnerIds?.Add(Player.PlayerId);
        }*/
    }


    public override void AfterMeetingTasks()
    {
        nowUse = false;
        if (!AmongUsClient.Instance.AmHost) return;
        if (failed)
        {
            Player.RpcExileV2();
            failed = false;
        }
        if (nickName != "")
        {
            if (Player.IsHost())
                Main.nickName = nickName;
            else
                Player.RpcSetName(nickName);

            nickName = "";
        }
    }
    public override void CheckWinner(GameOverReason reason)
    {
        nowUse = false;
    }
    public override void OnLeftPlayer(PlayerControl player)
    {
        if (player.IsHost())
            nowUse = false;
    }

    public static void MeetingEnd(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost) return;
        if (MeetingVoteManager.Instance == null || MeetingVoteManager.Instance.IsEndingMeeting) return;

        _ = new LateTask(() =>
        {
            if (MeetingVoteManager.Instance == null || MeetingVoteManager.Instance.IsEndingMeeting) return;

            Main.CanUseAbility = false;
            AntiBlackout.SetRole();
            AntiBlackout.voteresult = null;
            MeetingVoteManager.Voteresult = GetString("SeekerSkip");
            UtilsGameLog.AddGameLog("Seeker", GetString("Log.SeekerSkip") + "※Host");
            GameStates.CalledMeeting = false;
            ExileControllerWrapUpPatch.AntiBlackout_LastExiled = null;

            _ = new LateTask(() =>
            {
                Seeker.SetNowUse(player, false);
            }, 1.2f, "Seeker_nowUse to false");

            MeetingVoteManager.Instance.ClearAndEndMeeting();
        }, 1.2f, "Seeker_FinishMeeting");
    }

    public override bool CheckVoteAsVoter(byte votedForId, PlayerControl voter)
    {
        if (nowUse) return false;

        return base.CheckVoteAsVoter(votedForId, voter);
    }

    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        if (!Is(seer)) return "";
        if (!isForMeeting || !GameStates.CalledMeeting) return "";
        return $" <color={RoleInfo.RoleColorCode}>{seen.PlayerId}</color>";
    }

    // カスタムボタン
    public bool OverrideKillButtonText(out string text)
    {
        text = "SeekerKilltext".GetString();
        return true;
    }
    public bool OverrideKillButton(out string text)
    {
        text = "ToritenAndKabosu.Seeker_Kill";
        return true;
    }
    public override string GetAbilityButtonText() => "SeekerAbilitytext".GetString();
    public override bool OverrideAbilityButton(out string text)
    {
        text = "ToritenAndKabosu.Seeker_Ability";
        return true;
    }

    // RPC
    public override void ReceiveRPC(MessageReader reader)
    {
        var targetId = reader.ReadByte();
        var rpcType = (Rpc_types)reader.ReadByte();
        switch (rpcType)
        {
            case Rpc_types.SyncNowInfo:
                var @null = reader.ReadBoolean();
                if (@null)
                {
                    nowInfo = null;
                    nowUseInquiry = false;
                }
                else
                {
                    var timer = reader.ReadSingle();
                    nowInfo = new(targetId.GetPlayerControl(), timer);
                    nowUseInquiry = true;
                }
                UtilsNotifyRoles.NotifyRoles();
                break;

            case Rpc_types.SetInquryTarget:
                if (!inquiryTargets.Contains(targetId))
                    inquiryTargets.Add(targetId);
                break;

            case Rpc_types.SyncNowUse:
                nowUse = reader.ReadBoolean();
                break;
        }
    }

    private void SendSyncNowInfoRpc(byte targetId, bool @null, float timer)
    {
        using var sender = CreateSender();
        sender.Writer.Write(targetId);
        sender.Writer.Write((byte)Rpc_types.SyncNowInfo);
        sender.Writer.Write(@null);
        sender.Writer.Write(timer);
    }

    private void SendSetInquryTargetRpc(byte targetId)
    {
        using var sender = CreateSender();
        sender.Writer.Write(targetId);
        sender.Writer.Write((byte)Rpc_types.SetInquryTarget);
    }

    private void SendSyncNowUseRpc(bool nowUse)
    {
        using var sender = CreateSender();
        sender.Writer.Write(255);
        sender.Writer.Write((byte)Rpc_types.SyncNowUse);
        sender.Writer.Write(nowUse);
    }

    public static Dictionary<int, Achievement> achievements = new();
    [Attributes.DelayPluginModuleInitializer]
    public static void Load()
    {
        var a1 = new Achievement(RoleInfo, 0, 0, 0, Difficulty.Bronze);
        var a2 = new Achievement(RoleInfo, 1, 0, 0, Difficulty.Bronze);
        var a3 = new Achievement(RoleInfo, 2, 0, 0, Difficulty.Bronze);
        var a4 = new Achievement(RoleInfo, 3, 0, 0, Difficulty.Bronze);
        achievements.Add(0, a1);
        achievements.Add(1, a2);
        achievements.Add(2, a3);
        achievements.Add(3, a4);
    }
}
