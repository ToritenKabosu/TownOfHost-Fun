/*
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using HarmonyLib;
using InnerNet;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Options;

namespace TownOfHost;

public static class FC
{
    public static HashSet<byte> Clients = new(); // チェックが通ったクライアント一覧

    [Attributes.GameModuleInitializer]
    public static void Start()
    {
        if (!AllowModClient.GetBool()) return;
        var deley = 0f;
        foreach (var client in Clients)
        {
            _ = new LateTask(() =>
            {
                FCRpcSender.Start(FCRpcCalls.StartGame, client)
                .EndAndSend();

            }, deley, $"FC_StartGame deley: {deley}f");
            deley += 0.15f;
        }
    }

    public static void SyncCustomRole(byte targetId, CustomRoles role)
    {
        if (!AllowModClient.GetBool()) return;
        if (targetId.IsNotClient()) return;
        FCRpcSender.Start(FCRpcCalls.SyncCustomRole, targetId)
            .WritePacked((int)role)
            .EndAndSend();

        {
            var pc = targetId.GetPlayerControl();
            var roleclass = pc.GetRoleClass();
            // アビリティボタンのスプライト更新
            if (roleclass.OverrideAbilityButton(out string text) && text != default)
            {
                FCRpcSender.Start(FCRpcCalls.OverrideButton, targetId)
                    .Write(true)
                    .Write(true)
                    .Write(text)
                    .EndAndSend();
            }
            // アビリティボタンのラベル更新
            string abilityLabel;
            if ((abilityLabel = roleclass.GetAbilityButtonText()) != "Invalid")
            {
                FCRpcSender.Start(FCRpcCalls.OverrideButton, targetId)
                       .Write(false)
                       .Write(true)
                       .Write(abilityLabel)
                       .EndAndSend();

            }
            if (roleclass is IKiller ikiller && ikiller != null)
            {
                // キルボタンのスプライト更新
                if (ikiller.OverrideKillButton(out string textK))
                {
                    FCRpcSender.Start(FCRpcCalls.OverrideButton, targetId)
                        .Write(true)
                        .Write(false)
                        .Write(textK)
                        .EndAndSend();
                }
                // キルボタンのラベル更新
                if (ikiller.OverrideKillButtonText(out string textKL))
                {
                    FCRpcSender.Start(FCRpcCalls.OverrideButton, targetId)
                        .Write(false)
                        .Write(false)
                        .Write(textKL)
                        .EndAndSend();
                }
            }
        }

    }

    // ----------------------------------------------------------------------------------------------------------------

    // Clients処理
    // ここでは、AllowModClient設定 関係なしに処理を行う。
    /// <summary>
    /// プレイヤーがクライアント専用dllを導入しているかどうかチェックします。
    /// </summary>
    /// <param name="playerId">チェック対象のId</param>
    /// <returns>クライアントかどうか</returns>
    public static bool IsClient(this byte playerId) => Clients.Contains(playerId);
    /// <summary>
    /// pcがクライアント専用dllを導入しているかどうかチェックします。
    /// </summary>
    /// <param name="pc">チェック対象</param>
    /// <returns>クライアントかどうか</returns>
    public static bool IsClient(this PlayerControl pc) => Clients.Contains(pc.PlayerId);
    /// <summary>
    /// プレイヤーがクライアント専用dllを導入していないかどうかチェックします。
    /// </summary>
    /// <param name="playerId">チェック対象のId</param>
    /// <returns>クライアントでなければtrue</returns>
    public static bool IsNotClient(this byte playerId) => !Clients.Contains(playerId);
    /// <summary>
    /// pcがクライアント専用dllを導入していないかどうかチェックします。
    /// </summary>
    /// <param name="pc">チェック対象</param>
    /// <returns>クライアントでなければtrue</returns>
    public static bool IsNotClient(this PlayerControl pc) => !Clients.Contains(pc?.PlayerId ?? 255);

    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnPlayerJoined))]
    class AmongUsClientOnPlayerJoinedPatch
    {
        public static void Postfix(AmongUsClient __instance, [HarmonyArgument(0)] ClientData data)
        {
            if (__instance?.AmHost ?? false)
            {
                // RPC送信(クライアントチェック)(プレイヤーがすでにクライアントでない場合のみ)
                if (data?.Character?.IsNotClient() ?? false)
                {
                    FCRpcSender.Start(FCRpcCalls.CheckFC, data.Character.PlayerId)
                        .EndAndSend();
                }
            }
        }
    }

    // 抜けた時、Clientsから削除
    public static void OnPlayerLeft(byte playerId)
    {
        if (playerId.IsClient())
            Clients.Remove(playerId);
    }
}
*/