using BepInEx.Unity.IL2CPP.Utils.Collections;
using HarmonyLib;
using TownOfHost.Modules.Extensions;

namespace TownOfHost.Patches;

[HarmonyPatch(typeof(MainMenuManager))]
public static class AnnouncementBoardPatch
{
    [HarmonyPatch(nameof(MainMenuManager.Start)), HarmonyPostfix]
    public static void StartPostfix(MainMenuManager __instance)
    {
        __instance.StartCoroutine(AnnouncementBoard.Run().SafeWrap().WrapToIl2Cpp());
    }

}
