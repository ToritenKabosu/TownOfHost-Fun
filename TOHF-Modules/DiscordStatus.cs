using System;
using Discord;
using HarmonyLib;
using UnityEngine.SceneManagement;

namespace TownOfHost.Modules
{
    // 参考: LaunchpadReloaded
    // https://github.com/All-Of-Us-Mods/LaunchpadReloaded/blob/master/LaunchpadReloaded/Patches/Generic/DiscordManagerPatch.cs
    [HarmonyPatch]
    public static class DiscordStatus
    {
        private const long CLIENT_ID = 1431508664061136927;
        private const uint STEAM_APP_ID = 945360;
        [HarmonyPatch(typeof(DiscordManager), nameof(DiscordManager.Start))]
        class DiscordManagerStartPatch
        {
            private static bool Prefix(DiscordManager __instance)
            {
                DiscordManager.ClientId = CLIENT_ID;
                // Android対応は流石にしないよね...?
                __instance.presence = new Discord.Discord(CLIENT_ID, 1UL);
                var activityManager = __instance.presence.GetActivityManager();

                activityManager.RegisterSteam(STEAM_APP_ID);
                activityManager.add_OnActivityJoin((Action<string>)__instance.HandleJoinRequest);
                SceneManager.add_sceneLoaded((Action<Scene, LoadSceneMode>)((scene, _) =>
                {
                    __instance.OnSceneChange(scene.name);
                }));
                __instance.SetInMenus();

                return false;
            }

        }

        [HarmonyPatch(typeof(ActivityManager), nameof(ActivityManager.UpdateActivity))]
        class ActivityManagerUpdateActivityPatch
        {
            private static void Prefix(ActivityManager __instance,
                [HarmonyArgument(0)] ref Activity activity)
            {
                activity.Details = $"TOH-F v{Main.PluginVersionWithDebugNumber}" +
                    (activity.Details != null ? " | " : "") +
                    (activity.Details ?? "");

                if (SubmergedPatch.IsPluginLoaded)
                    activity.State += "(Submerged)";
            }
        }
    }
}
