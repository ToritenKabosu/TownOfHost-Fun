using System;
using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using TownOfHost.Roles.Ghost;
using UnityEngine;
using static TownOfHost.Options;

namespace TownOfHost.Roles.Neutral;

// 考案: ぷりんさん
// お菓子をくれなきゃ悪戯しちゃうぞーψ(｀∇´)ψ
public sealed class MischievousGhost : RoleBase, IKiller, ICancelSchrodingerCat
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(MischievousGhost),
            player => new MischievousGhost(player),
            CustomRoles.MischievousGhost,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Neutral,
            10005100,
            SetUpOptionItem,
            "mg",
            "#fffb04",
            OptionSort: (0, 50),
            Desc: () => string.Format("MischievousGhostDesc".GetString(), GetSweetsRequestKillCount.GetInt(), GetSweetsRequestTasksCount.GetInt(), SweetsCountForWin.GetInt()),
            isTohfRole: true
        );

    public MischievousGhost(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        sweetsCount = 0;
        roundSweetsCount = 0;
        nowRoundGetSweet = false;
    }

    enum Opts
    {
        SweetsCountForWin,
        OneRoundMaxSweets,
        GetSweetsRequestKillCount,
        GetSweetsRequestTasksCount,
        ChangeToBlindGhostWhenDead
    }

    public static OptionItem
        KillCd,
        CanVent,
        CanUseSabotage,
        SweetsCountForWin,
        OneRoundMaxSweets,
        GetSweetsRequestKillCount,
        GetSweetsRequestTasksCount,
        ChangeToBlindGhostWhenDead;


    byte sweetsCount; // お菓子の数
    byte roundSweetsCount; // このターンのお菓子の数
    bool nowRoundGetSweet; // このターンにお菓子を入手したか 会議でメッセージ送信後にfalseにする

    private static void SetUpOptionItem()
    {
        SoloWinOption.Create(RoleInfo, 9, CustomRoles.MischievousGhost);
        KillCd = UtilsF.KillCdOpt(RoleInfo, 10, 35);
        CanVent = UtilsF.BoolOpt(RoleInfo, 11, GeneralOption.CanVent, true);
        CanUseSabotage = UtilsF.BoolOpt(RoleInfo, 12, GeneralOption.CanUseSabotage, false);
        SweetsCountForWin = CountOpt(13, Opts.SweetsCountForWin, 3, 15);
        OneRoundMaxSweets = CountOpt(14, Opts.OneRoundMaxSweets, 2, 5);
        GetSweetsRequestKillCount = CountOpt(15, Opts.GetSweetsRequestKillCount, 2, 8, OptionFormat.Players).SetInfo("NoMischievousGhost".GetString());
        GetSweetsRequestTasksCount = CountOpt(16, Opts.GetSweetsRequestTasksCount, 5, 30).SetInfo("NoMischievousGhost".GetString());
        ChangeToBlindGhostWhenDead = UtilsF.BoolOpt(RoleInfo, 17, Opts.ChangeToBlindGhostWhenDead, false);
        BlindGhost.SetupCustomOption(ChangeToBlindGhostWhenDead);

        OptionItem CountOpt(byte offset, Enum name, byte defo, byte max, OptionFormat format = OptionFormat.Times, OptionItem parent = null)
       => parent == null ? IntegerOptionItem.Create(RoleInfo, offset, name, new(0, max, 1), defo, false).SetValueFormat(format)
       : IntegerOptionItem.Create(RoleInfo, offset, name, new(0, max, 1), defo, false, parent).SetValueFormat(format);
    }

    public bool CanUseSabotageButton() => CanUseSabotage.GetBool();
    public override bool CanClickUseVentButton => CanVent.GetBool();
    public float CalculateKillCooldown() => KillCd.GetFloat();

    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        var target = info.AttemptTarget;
        if (roundSweetsCount >= OneRoundMaxSweets.GetInt()) { info.DoKill = false; return; }
        if (CheckGetSweets(target))
        {
            info.CanKill = false;
            sweetsCount++;
            roundSweetsCount++;
            nowRoundGetSweet = true;
            // 勝利
            if (sweetsCount >= SweetsCountForWin.GetInt())
            {
                CustomWinnerHolder.ResetAndSetAndChWinner(CustomWinner.MischievousGhost, Player.PlayerId, false);
            }
        }
    }

    public override void OnMurderPlayerAsTarget(MurderInfo info)
    {
        if (ChangeToBlindGhostWhenDead.GetBool())
        {
            Player.GetState().SetGhostRole(CustomRoles.BlindGhost);
            if (PlayerCatch.AnyModClient())
            {
                MessageWriter writer = AmongUsClient.Instance.StartRpcImmediately(PlayerControl.LocalPlayer.NetId, (byte)CustomRPC.SetCustomRole, Hazel.SendOption.Reliable, -1);
                writer.Write(Player.PlayerId);
                writer.WritePacked((int)CustomRoles.BlindGhost);
                writer.Write(2);
                AmongUsClient.Instance.FinishRpcImmediately(writer);
            }
        }
    }

    // お菓子がもらえるか
    private bool CheckGetSweets(PlayerControl tar)
    {
        switch (tar.GetCustomRole().GetRoleInfo().CustomRoleType)
        {
            case CustomRoleTypes.Impostor:
                return tar.GetState().GetKillCount() >= GetSweetsRequestKillCount.GetInt();

            case CustomRoleTypes.Crewmate:
                return tar.GetState().GetTaskState().HasCompletedEnoughCountOfTasks(GetSweetsRequestTasksCount.GetInt());

            default:
                return false;
        }
    }

    public override string MeetingAddMessage()
    {
        bool send = nowRoundGetSweet;
        nowRoundGetSweet = false;
        roundSweetsCount = 0;
        return send ? "MischievousGhostGetSweetMsg".GetString() : "";
    }

    public bool CancelTeamChange(ref bool cancelKill) => true;
}

// オバケの死亡時の変化先
public class BlindGhost
{
    static GhostRoleAssingData Data;
    private static readonly int Id = 10005400;
    public static List<byte> playerIdList = new();

    public static Dictionary<byte, byte> Counts; // スキル使用回数
    public static Dictionary<byte, float> BlindPlayers; // 暗転させたプレイヤー達 時間を減らしていく

    public static OptionItem CoolDown;
    public static OptionItem NumberOfBlindsForWin;
    public static OptionItem BlindDuration;

    public static void SetupCustomOption(OptionItem parent)
    {
        SetupRoleOptions(Id, TabGroup.GhostRoles, CustomRoles.BlindGhost, new(1, 1, 1));
        Data = GhostRoleAssingData.Create(Id + 1, CustomRoles.BlindGhost, CustomRoleTypes.Neutral);
        CoolDown = FloatOptionItem.Create(Id + 2, "Cooldown", new(0f, 180f, 0.5f), 25f, TabGroup.GhostRoles, false).SetValueFormat(OptionFormat.Seconds).SetParent(parent).SetParentRole(CustomRoles.MischievousGhost);
        NumberOfBlindsForWin = IntegerOptionItem.Create(Id + 3, "NumberOfBlindsForWin", new(0, 8, 1), 3, TabGroup.MainSettings, false).SetValueFormat(OptionFormat.Times).SetParent(parent).SetParentRole(CustomRoles.MischievousGhost);
        BlindDuration = FloatOptionItem.Create(Id + 4, "BlindDuration", new(0f, 180f, 0.5f), 20f, TabGroup.GhostRoles, false).SetValueFormat(OptionFormat.Seconds).SetParent(parent).SetParentRole(CustomRoles.MischievousGhost);
    }

    public static void Init()
    {
        playerIdList = new();
        Counts = new();
        BlindPlayers = new();

        if (!CustomRoleManager.OnFixedUpdateOthers.Contains(OnFixedUpdate))
            CustomRoleManager.OnFixedUpdateOthers.Add(OnFixedUpdate);
    }

    public static void Add(byte playerId)
    {
        playerIdList.Add(playerId);
        Counts.Add(playerId, 0);
    }

    public static void UseAbility(PlayerControl pc, PlayerControl target)
    {
        if (pc.Is(CustomRoles.BlindGhost))
        {
            if (Counts[pc.PlayerId] >= NumberOfBlindsForWin.GetInt()) return;

            BlindPlayers[target.PlayerId] = BlindDuration.GetFloat();
            Counts[pc.PlayerId]++;
            Logger.Info($"{target.GetRealName()}を暗転させます", "BlindGhost");

            PlayerState.GetByPlayerId(target.PlayerId).IsBlackOut = false;
            target.MarkDirtySettings();
        }
    }

    public static void OnReportDeadBody()
    {
        foreach (var dict in BlindPlayers.ToList())
        {
            var id = dict.Key;
            var target = id.GetPlayerControl();
            BlindPlayers[id] -= Time.deltaTime;
            if (BlindPlayers[id] <= 0)
            {
                BlindPlayers.Remove(id);
                if (target == null) continue;

                PlayerState.GetByPlayerId(target.PlayerId).IsBlackOut = false;
                target.MarkDirtySettings();
            }
        }
    }

    private static void OnFixedUpdate(PlayerControl pc)
    {
        if (!pc.IsHost()) return;
        foreach (var dict in BlindPlayers.ToList())
        {
            var id = dict.Key;
            var target = id.GetPlayerControl();
            BlindPlayers[id] -= Time.deltaTime;
            if (BlindPlayers[id] <= 0)
            {
                BlindPlayers.Remove(id);
                if (target == null) continue;

                PlayerState.GetByPlayerId(target.PlayerId).IsBlackOut = false;
                target.MarkDirtySettings();
            }
        }
    }

    public static bool CheckWin(PlayerControl player) => Counts[player.PlayerId] >= NumberOfBlindsForWin.GetInt();
}