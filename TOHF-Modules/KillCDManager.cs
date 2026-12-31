// 動いてないのでさよなら
/*
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using InnerNet;
using TownOfHost.Attributes;
using UnityEngine;

namespace TownOfHost
{
    public static class KillCDManager
    {
        private static Dictionary<byte, float> AllPlayersKillCD;

        [GameModuleInitializer]
        public static void CoStartGame()
        {
            return;
            AllPlayersKillCD = new();
            AllPlayersKillCD.Clear();
            foreach (var pc in PlayerCatch.AllAlivePlayerControls)
            {
                AllPlayersKillCD[pc.PlayerId] = Main.AllPlayerKillCooldown[pc.PlayerId];
            }
        }
        // -------------------------------------------------------------------------------- //
        public static void OnFixedUpdate()
        {
            return;
            if (GameStates.IsMeeting || GameStates.IsLobby || GameStates.IsCountDown || GameStates.Intro || GameStates.introDestroyed || !GameStates.IsInGame) return;
            foreach (var pc in PlayerCatch.AllAlivePlayerControls)
            {
                if (pc.SpawnFlags is SpawnFlags.None) continue;
                AllPlayersKillCD[pc.PlayerId] -= Time.fixedDeltaTime;
            }
        }
        public static void AfterMeetingTasks()
        {
            return;
            foreach (var pc in PlayerCatch.AllAlivePlayerControls)
            {
                AllPlayersKillCD[pc.PlayerId] = Main.AllPlayerKillCooldown[pc.PlayerId];
            }
        }
        public static void OnResetKillCD(PlayerControl pc)
        {
            return;
            if (GameStates.IsMeeting || GameStates.IsLobby || GameStates.IsCountDown || GameStates.Intro || GameStates.introDestroyed) return;
            AllPlayersKillCD[pc.PlayerId] = Main.AllPlayerKillCooldown[pc.PlayerId];
        }

        public static float GetNowKillCD(this PlayerControl pc) => 0f; //AllPlayersKillCD[pc.PlayerId];
    }
}

*/