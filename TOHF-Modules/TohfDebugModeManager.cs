#if DEBUG
using HarmonyLib;
using static TownOfHost.Utils;

namespace TownOfHost
{
    public static class TohfDebugModeManager
    {
        /// <summary>FのデバッグモードがOnかどうか コマンドでOnにする</summary>
        public static bool IsPowerfulDebuggingMode = false;

        [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Start))]
        public static class WhenMeetingHud
        {
            public static void Prefix()
            {
                if (!DebugModeManager.AmDebugger) return;
                if (!DebugModeManager.IsDebugMode) return;
                if (!IsPowerfulDebuggingMode) return;

                SendMessage(GetAllPlayersRolesAndSubRoles(), byte.MaxValue, "【全プレイヤーの役職】");
            }
        }

        private static string GetAllPlayersRolesAndSubRoles()
        {
            string text = "";
            foreach (var pc in PlayerCatch.AllPlayerControls)
            {
                text += $"\n{GetPlayerColor(pc)}</color>: <color={pc.GetRoleColorCode()}>{pc.GetRoleName()}</color>";
                // サブロール多いのでさよなら
                /*if (pc.GetCustomSubRoles().Any() || pc.GetCustomRole() is not CustomRoles.NotAssigned)
                {
                    text += "\n<size=60%>";
                    foreach (var role in pc.GetCustomSubRoles())
                    {
                        text += "\n";
                    }
                    text += "</size>";
                }*/
            }
            return text += "\n\n_";
        }
    }
}
#endif