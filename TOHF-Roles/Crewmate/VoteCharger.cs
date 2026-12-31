// 考案: ぷりんさん
using System.Collections.Generic;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using UnityEngine;
using static TownOfHost.Modules.SelfVoteManager;

namespace TownOfHost.Roles.Crewmate;

public sealed class VoteCharger : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
            SimpleRoleInfo.Create(
                typeof(VoteCharger),
                player => new VoteCharger(player),
                CustomRoles.VoteCharger,
                () => RoleTypes.Crewmate,
                CustomRoleTypes.Crewmate,
                10004200,
                SetupOptionItem,
                "vc",
                "#444d42",
                (3, 201),
                isTohfRole: true
            );
    public VoteCharger(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        numberOfCharges = (byte)FirstNumberOfCharges.GetInt();
    }

    enum Opts
    {
        MaxNumberOfCharges,
        FirstNumberOfCharges
    }

    static OptionItem
        MaxNumberOfCharges,
        FirstNumberOfCharges
        ;

    byte numberOfCharges; // 現在のチャージ数

    private static void SetupOptionItem()
    {
        MaxNumberOfCharges = IntegerOptionItem.Create(RoleInfo, 10, Opts.MaxNumberOfCharges, new(1, 20, 1), 6, false);
        FirstNumberOfCharges = IntegerOptionItem.Create(RoleInfo, 11, Opts.FirstNumberOfCharges, new(0, 20, 1), 1, false);
    }

    public override (byte? votedForId, int? numVotes, bool doVote) ModifyVote(byte voterId, byte sourceVotedForId, bool isIntentional)
    {
        // 既定値
        var (votedForId, numVotes, doVote) = base.ModifyVote(voterId, sourceVotedForId, isIntentional);

        if (voterId != Player.PlayerId) return (votedForId, numVotes, doVote);

        // 戻り値は自投票モードのトグル結果なので処理の分岐に使わず、statusだけで判断する
        _ = CheckSelfVoteMode(voterId.GetPlayerControl(), sourceVotedForId, out VoteStatus status);
        switch (status)
        {
            case VoteStatus.Self:
                numberOfCharges += (byte)(numVotes ?? 1);
                numVotes = 0;
                if (numberOfCharges > MaxNumberOfCharges.GetInt())
                {
                    numberOfCharges = (byte)MaxNumberOfCharges.GetInt();
                }
                Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[0]);
                break;

            default:
                numVotes = numberOfCharges;
                numberOfCharges = 1;
                break;
        }

        return (votedForId, numVotes, doVote);
    }

    public override string GetProgressText(bool comms = false, bool GameLog = false)
        => GameStates.CalledMeeting ? Utils.ColorString(Color.cyan, $"({numberOfCharges})") : "";

    public override string GetLowerText(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
    {
        seen ??= seer;
        if (Is(seen) && GameStates.CalledMeeting)
        {
            return isForHud ? "" : "<size=50%>" + Utils.ColorString(StringHelper.CodeColor("#444d42"), "VoteChargerSelfVoteMsg".GetString()) + "</size>";
        }
        return "";
    }

    public static Dictionary<int, Achievement> achievements = new();
    [Attributes.DelayPluginModuleInitializer]
    public static void Load()
    {
        var a1 = new Achievement(RoleInfo, 0, 0, 0, Difficulty.Bronze);
        achievements.Add(0, a1);
    }
}
