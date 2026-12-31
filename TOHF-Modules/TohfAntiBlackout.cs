using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using TownOfHost.Attributes;
using TownOfHost.Roles.Impostor;
using UnityEngine;

namespace TownOfHost
{
    public static class TohfAntiBlackout
    {
        static bool killhostmode;

        public static bool IsKillHostMode() => killhostmode;

        [GameModuleInitializer]
        public static void Init()
        {
            killhostmode = false;
        }

        /// <summary>
        /// 全プレイヤーにホストをキルさせてホストを生き返らせる。
        /// </summary>
        public static void KillHost()
        {
            if (Options.AfterEveryMeetingKillAndReviveTheHost?.GetBool() ?? false) return;
            return;
            var host = UtilsF.GetHost();
            if (host == null)
            {
                Logger.Warn("hostがnull", "TohfAntiBlackout_KillHost");
                return;
            }
            bool isAlive = host.IsAlive();
            var cRole = host.GetCustomRole();
            var hPos = host.GetPos();
            var cRoleType = host.Data.Role.Role;
            Dictionary<byte, Vector2> pcPoss = new();
            _ = new LateTask(() =>
            {
                host.RpcSnapToForced(SharedVector.offMap);

                //UtilsF.RpcImmobilizeAllAlivePlayer();
                _ = new LateTask(() =>
                {
                    Dictionary<byte, float> speeds = new();
                    //host.SetDeathReason(CustomDeathReason.KillHost);
                    foreach (var pc in PlayerCatch.AllPlayerControls)
                    {
                        speeds[pc.PlayerId] = pc.GetSpeed();
                        pcPoss.Add(pc.PlayerId, pc.GetPos());
                        if (pc.Is(host)) continue;
                        pc.RpcMurderPlayerDesyncAsKiller(host, Hazel.SendOption.Reliable);
                        Logger.Info($"{pc.Data?.GetLogPlayerName()}が{host.Data?.GetLogPlayerName()}をキル", "TohfAntiBlackout_KillHost");
                    }
                    _ = new LateTask(() =>
                    {
                        if (isAlive)
                        {
                            try
                            {
                                /*
                                host.RpcReviveK();
                                host.RpcRevive();
                                */
                            }
                            catch (System.Exception ex)
                            {
                                Logger.Error($"蘇生中にエラー: {ex.Message} StackTrace: {ex.StackTrace}", "TohfAntiBlackout_KillHost");
                            }
                        }

                        host.RpcSetCustomRole(cRole, log: true);

                        host.RpcSnapToForced(hPos);

                        float late = 0.2f;

                        killhostmode = true;

                        var players = PlayerControl.AllPlayerControls
                            .ToArray()
                            .Where(p => p != null && p.PlayerId <= 15 && !p.IsHost())
                            .ToList();

                        foreach (var (pc, index) in players.Select((p, i) => (p, i)))
                        {
                            _ = new LateTask(() =>
                            {
                                pc.RpcSnapToForced(pcPoss[pc.PlayerId]);
                                pc.RpcChangeSpeed(speeds[pc.PlayerId]);
                                if (index == players.Count - 1)
                                    killhostmode = false;

                                Logger.Info($"pcの位置: {pc.GetTruePosition()} | index: {index} | killhostmode: {KillHost}", "TohfAntiBlackout_KillHost");
                            }, late, $"modosu (late: {late})");
                            late += 0.2f;
                        }

                        _ = new LateTask(() =>
                        {
                            foreach (var pc in PlayerCatch.AllPlayerControls)
                            {
                                if (pc.Is(host) ||
                                // インポスターの場合
                                (cRole.IsImpostor() && pc.GetCustomRole().IsImpostor() && !pc.Is(CustomRoles.RuthlessWolf) && StepShifter.ImpostorCountStepShifters?.Contains(pc.PlayerId) == true)
                                )
                                    pc.RpcSetRoleDesync(cRoleType, host.GetClientId());
                                else
                                    pc.RpcSetRoleDesync(RoleTypes.Scientist, host.GetClientId());
                            }
                        }, late + 0.4f, "host roletype set");

                        _ = new LateTask(() =>
                        {
                            float mobilizeLate = 0.2f;
                            foreach (var pc in PlayerControl.AllPlayerControls.ToArray().Where(p => p != null && p.PlayerId <= 15 && !p.IsHost() && p.GetDis(SharedVector.offMap) >= 5.5f))
                            {
                                Logger.Warn($"まだ{pc.Data?.GetLogPlayerName()}がマップ外にいます。マップ内にTPさせます。", "TohfAntiBlackout_KillHost_Mobilize");
                                _ = new LateTask(() =>
                                {
                                    _ = new LateTask(() =>
                                    {
                                        pc.RpcSnapToForced(pcPoss[pc.PlayerId], Hazel.SendOption.Reliable); // Reliableで送る
                                    }, mobilizeLate, $"mobilize modosu mobilizeLate: {mobilizeLate}");

                                    mobilizeLate += 0.2f;

                                }, 1f + Main.LagTime, "offmapPlayer-TP");
                            }

                            /*
                            _ = new LateTask(() =>
                            {
                                UtilsF.RpcMobilizeAllAlivePlayer();
                            }, 1.5f, "___Modilize___");
                            */

                        }, 1f + Main.LagTime + late, "Mobilize");
                    }, 0.5f);

                }, 0.5f, "KillHost");
            }, 2f);
        }
        /*
        [GameModuleInitializer]
        public static void CoStartGame()
        {
            KillHost();
        }
        */
    }
}
