using System.Collections.Generic;
using System.Linq;
using System.Text;
using AmongUs.GameOptions;
using Hazel;
using TownOfHost.Attributes;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using UnityEngine;

namespace TownOfHost.Roles.Neutral;

public sealed class DesPair : RoleBase, IAdditionalWinner, ILNKiller
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(DesPair),
            player => new DesPair(player),
            CustomRoles.DesPair,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Neutral,
            10006400,
            SetupOptionItem,
            "dp",
            "#4a2ea6",
            (5, 203),
            true,
            isTohfRole: true,
            assignInfo: new RoleAssignInfo(CustomRoles.DesPair, CustomRoleTypes.Neutral)
            {
                AssignCountRule = (1, 1, 1)
            },
            Desc: () => GetDesc()
        );

    private static string GetDesc()
    {
        StringBuilder sb = new(string.Format("DesPairDesc".GetString(), RealizedExiledCount.GetInt()));
        sb.Append(("DesPairRoot" + (DisableWinConditions2WhenDead.GetBool() ? '2' : '1')).GetString());
        sb.Append(("DesPairPostfix" + (CantWinWhenImpostorsWin.GetBool() ? '2' : '1')).GetString());
        return sb.ToString();
    }

    public DesPair(PlayerControl player)
    : base(
        RoleInfo,
        player,
        () => HasTask.False
    )
    {

    }

    enum Op
    {
        RealizedExiledCount,
        CantWinWhenImpostorsWin,
        DisableWinConditionsTwoWhenDead,
        FixedRole
    }

    static OptionItem
        KillCooldown,
        RealizedExiledCount,
        CantWinWhenImpostorsWin,
        DisableWinConditions2WhenDead
        ;
    static AssignOptionItem Assign;

    public static CustomRoles BeforeRole;

    private static void SetupOptionItem()
    {
        SoloWinOption.Create(RoleInfo, 9, CustomRoles.DesPair, defo: 3);

        KillCooldown = UtilsF.KillCdOpt(RoleInfo, 10, 30);

        RealizedExiledCount = IntegerOptionItem.Create(RoleInfo, 11, Op.RealizedExiledCount, new(0, 15, 1), 3, false);

        CantWinWhenImpostorsWin = UtilsF.BoolOpt(RoleInfo, 12, Op.CantWinWhenImpostorsWin, false);

        DisableWinConditions2WhenDead = UtilsF.BoolOpt(RoleInfo, 13, Op.DisableWinConditionsTwoWhenDead, false);

        Assign = AssignOptionItem.Create(RoleInfo, 14, Op.FixedRole, 0, false, crew: true);
    }

    [GameModuleInitializer]
    public static void Init()
    {
        BeforeRole = CustomRoles.NotAssigned;
    }

    public bool CanUseSabotageButton() => false;
    public float CalculateKillCooldown() => KillCooldown.GetFloat();

    #region 自覚
    public static void CheckAndRealized()
    {
        // ホストのみ
        if (!AmongUsClient.Instance.AmHost) return;

        if (CustomRoles.DesPair.GetChance() > 0)
        {
            _ = new LateTask(() =>
            {
                // 覚醒済みなら処理しない
                if (BeforeRole != CustomRoles.NotAssigned) return;

                if (CheckRealized())
                {
                    if (IRandom.Instance.Next(0, 100) < CustomRoles.DesPair.GetChance())
                    {
                        List<PlayerControl> apc = PlayerCatch.AllAlivePlayerControls?
                            .Where(p => p.GetCustomRole().IsCrewmate() && (Assign.GetBool() ? Assign.RoleValues[AssignOptionItem.Getpresetid()].Contains(p.GetCustomRole()) : true))?.ToList();

                        // 生存しているクルーが存在するかチェック
                        if (apc != null && apc.Count > 0)
                        {
                            BeforeRole = CustomRoles.DesPair;

                            var targetPc = apc[IRandom.Instance.Next(apc.Count)];

                            _ = new LateTask(() =>
                            {
                                if (targetPc == null || !targetPc.IsAlive())
                                {
                                    Logger.Info("ターゲット死んでたのでreturn", "DesPair Assign");
                                    BeforeRole = CustomRoles.NotAssigned; // 覚醒してないので戻す
                                    return;
                                }

                                OnRealized(targetPc.PlayerId);
                                Achievements.RpcCompleteAchievement(targetPc.PlayerId, 0, achievements[0]);
                            }, 1.2f, "DesPair Assign");
                        }
                    }
                }
            }, Main.LagTime);
        }
    }
    /// <summary>
    /// 自覚できるかどうか
    /// </summary>
    /// <returns>自覚できる場合true</returns>
    public static bool CheckRealized()
        // 既にデスペアー覚醒者がいない
        => BeforeRole == CustomRoles.NotAssigned &&
        // インポスターの誰かが死んでいる
        (PlayerCatch.AllPlayerControls.Where(p => p.GetCustomRole().IsImpostor()).Count() - PlayerCatch.AliveImpostorCount != 0
        // 追放で死亡したプレイヤーが一定数以上
        || RealizedExiledCount.GetInt() <= (PlayerCatch.AllDeadPlayerControls?.Where(p => p.CheckDeathReason(CustomDeathReason.Vote)).Count() ?? 0));

    /// <summary>
    /// 自覚時に呼ぶメソッド
    /// </summary>
    /// <param name="id">自覚対象</param>
    public static void OnRealized(byte id)
    {
        var pc = id.GetPlayerControl();
        var role = pc.GetCustomRole();
        Logger.Info($"{role} → DesPair", $"{pc.Data.GetLogPlayerName()}");
        BeforeRole = role;
        pc.RpcSetCustomRole(CustomRoles.DesPair, log: true);
        (pc.GetRoleClass() as DesPair)?.SendRPC();
    }
    #endregion

    // 役職名を上書き
    public override void OverrideTrueRoleName(ref Color roleColor, ref string roleText)
    {
        roleColor = RoleInfo.RoleColor;
        string despairing = "Despairing".GetString();

        if (BeforeRole.IsHiraganaOrKanjiNameRole())
            despairing = "HiraganaOrKanjiDespairing".GetString();

        roleText = despairing + UtilsRoleText.GetRoleName(BeforeRole);
    }

    public bool CheckWin(ref CustomRoles winnerRole)
    {
        /* 勝利条件2 */

        /// 廃村ではない
        /// 既に勝者でない
        /// クルー勝利でない
        if (CustomWinnerHolder.WinnerTeam is not CustomWinner.Draw
            && CustomWinnerHolder.WinnerTeam is not CustomWinner.DesPair
            && CustomWinnerHolder.WinnerTeam is not CustomWinner.Crewmate
            )
        {
            // 自身が死亡している かつ 勝利条件2を無効化するならfalse
            if (DisableWinConditions2WhenDead.GetBool() && !Player.IsAlive()) return false;
            // インポスター勝利 かつ インポスター勝利時追加勝利を無効化するならfalse
            if (CantWinWhenImpostorsWin.GetBool() && CustomWinnerHolder.WinnerTeam is CustomWinner.Impostor) return false;

            Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[1]);

            return true;
        }
        Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[2]);
        return false;
    }

    public void SendRPC()
    {
        // 役職変更RPCより後に届くよう、Reliableで送る
        if (!PlayerCatch.AnyModClient()) return;
        var writer = AmongUsClient.Instance.StartRpcImmediately(PlayerControl.LocalPlayer.NetId, (byte)CustomRPC.CustomRoleSync, SendOption.Reliable, -1);
        writer.Write(Player.PlayerId);
        writer.Write((uint)BeforeRole);
        AmongUsClient.Instance.FinishRpcImmediately(writer);
    }

    public override void ReceiveRPC(MessageReader reader)
    {
        BeforeRole = (CustomRoles)reader.ReadUInt32();
    }

    public static Dictionary<int, Achievement> achievements = new();
    [Attributes.DelayPluginModuleInitializer]
    public static void Load()
    {
        var a1 = new Achievement(RoleInfo, 0, 0, 0, Difficulty.Silver);
        var a2 = new Achievement(RoleInfo, 1, 0, 0, Difficulty.Silver);
        var a3 = new Achievement(RoleInfo, 2, 0, 0, Difficulty.Silver);
        achievements.Add(0, a1);
        achievements.Add(1, a2);
        achievements.Add(2, a3);
    }
}
