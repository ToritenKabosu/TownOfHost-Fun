using System.Linq;
using HarmonyLib;

namespace TownOfHost.Patches;

[HarmonyPatch(typeof(NotificationPopper))]
public static class NotificationPopperPatch
{
    [HarmonyPatch(nameof(NotificationPopper.AddDisconnectMessage))]
    [HarmonyPatch(nameof(NotificationPopper.AddRoleSettingsChangeMessage))]
    [HarmonyPostfix]
    public static void ReceiveMessagePostfix(NotificationPopper __instance)
    {
        if (GameSettingMenuStartPatch.ModSettingsButton == null) return;
        if (__instance.activeMessages.Count >= (4 + 1))
        {
            var first = __instance.activeMessages.ToArray().First();
            __instance.activeMessages.Remove(first);
            UnityEngine.Object.Destroy(first.gameObject);
        }
    }
}
