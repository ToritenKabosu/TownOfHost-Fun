using BepInEx.Unity.IL2CPP.Utils.Collections;
using HarmonyLib;
using TownOfHost.Modules.Extensions;
using static TownOfHost.CustomSpawnEditor;

namespace TownOfHost;

public static class ModdedTutorialManager
{
    public static bool ActiveTutorialMode;
    [HarmonyPatch]
    class ModdedTurorialManagerPatches
    {
        [HarmonyPatch(typeof(TutorialManager), nameof(TutorialManager.Awake)), HarmonyPostfix]
        public static void RunTutorialPatch(TutorialManager __instance)
        {
            if (ActiveEditMode) return;
            __instance.StartCoroutine(Awake().SafeWrap().WrapToIl2Cpp());
        }

        public static System.Collections.IEnumerator Awake()
        {
            ActiveTutorialMode = true;
            ChangeRoleSettings.Postfix(AmongUsClient.Instance);
            yield return null;
        }
    }
}
