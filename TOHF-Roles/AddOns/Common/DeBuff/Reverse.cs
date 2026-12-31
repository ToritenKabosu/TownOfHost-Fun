#if DEBUG
// リバースは永久に封印
// さよならさよなら
/*
using System;
using System.Collections.Generic;
using UnityEngine;
using TownOfHost.Roles.Core;
using static TownOfHost.Options;


namespace TownOfHost.Roles.AddOns.Common
{
    internal class Reverse
    {
        private static readonly int Id = 10002400;
        private static Color RoleColor = UtilsRoleText.GetRoleColor(CustomRoles.Reverse);
        public static string SubRoleMark = Utils.ColorString(RoleColor, "R");
        public static List<byte> playerIdList = new();

        public static void SetupCustomOption()
        {
            return;
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.Reverse, new(1, 3, 1));
            AddOnsAssignData.Create(Id + 10, CustomRoles.Reverse, false, false, true, false);
        }
        public static void Init()
        {
            return;
            playerIdList = new();
            CustomRoleManager.OnMurderPlayerOthers.Add(OnMurderPlayer);
        }
        public static void Add(byte playerId)
        {
            return;
            playerIdList.Add(playerId);
        }
        public static void OnSpawn(PlayerControl player)
        {
            return;
            if (!playerIdList.Contains(player.PlayerId)) return;
            if (!player.IsAlive()) return;
            _ = new LateTask(() =>
            {
                var speed = Main.AllPlayerSpeed[player.PlayerId];
                LogInfo($"speed = {speed}   speed - (speed * 2) = {speed - (speed * 2)}");
                
                player.RpcChangeSpeed(speed - (speed * 2), true);
                AURoleOptions.PlayerSpeedMod = speed - (speed * 2);
            }, 1.5f, "Change Speed Deley");
        }
        public static void OnMurderPlayer(MurderInfo info)
        {
            return;
            var killer = info.AttemptKiller;
            var target = info.AttemptTarget;
            if (playerIdList.Contains(target.PlayerId)) // 殺されたなら
            {
                // 元に戻す
                _ = new LateTask(() =>
                {
                    var speed = Main.AllPlayerSpeed[target.PlayerId];
                    LogInfo($"speed = {speed}   speed - (speed * 2) = {speed - (speed * 2)}");
                    target.RpcChangeSpeed(speed - (speed * 2), true);
                    AURoleOptions.PlayerSpeedMod = speed - (speed * 2);

                }, 0.4f, "Change Speed Deley As Target");
            }
            if (playerIdList.Contains(killer.PlayerId)) ;
            {
                _ = new LateTask(() =>
                {
                    var speed = Main.AllPlayerSpeed[target.PlayerId];
                    LogInfo($"speed = {speed}   speed - (speed * 2) = {speed - (speed * 2)}");
                    target.RpcChangeSpeed(speed - (speed * 2), true);
                    AURoleOptions.PlayerSpeedMod = speed - (speed * 2);

                    _ = new LateTask(() =>
                    {
                        var speed = Main.AllPlayerSpeed[killer.PlayerId];
                        LogInfo($"speed = {speed}   speed - (speed * 2) = {speed - (speed * 2)}");

                        killer.RpcChangeSpeed(speed - (speed * 2), true);

                        killer.RpcChangeSpeed(speed - (speed * 2), true);

                    }, 1.5f, "Change Speed Deley");

                }, 0.4f, "Change Speed Deley As Killer");
            }
        }
    }
}
*/
#endif