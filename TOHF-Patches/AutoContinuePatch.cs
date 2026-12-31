using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using HarmonyLib;
using TownOfHost.Modules.Extensions;
using TownOfHost.Templates;
using UnityEngine;

namespace TownOfHost.Patches
{
    [HarmonyPatch(typeof(EndGameManager), nameof(EndGameManager.SetEverythingUp))]
    public static class AutoContinuePatch
    {
        public static ConfigEntry<bool> AutoContinueEnabled;
        public static ConfigEntry<float> AutoContinueDelay;

        static void Postfix(EndGameManager __instance)
        {
            if (Options.AutoContinue.GetBool() || (DebugModeManager.AmDebugger && AutoContinueEnabled != null && AutoContinueEnabled.Value))
            {
                if (!AmongUsClient.Instance.AmHost) return;

                float delay = (DebugModeManager.AmDebugger ? (AutoContinueDelay != null ? AutoContinueDelay.Value : 8f) : Options.AutoContinueDelay.GetFloat()) + 4f;

                var delaytext = TMPTemplate.Create(
                    "DelayText",
                    "",
                    Palette.AcceptedGreen,
                    2.5f,
                    setActive: true,
                    parent: __instance.transform
                    );
                delaytext.transform.localPosition = new(0f, 2.5f, -19f);

                __instance.StartCoroutine(AutoContinue().SafeWrap().WrapToIl2Cpp());
                System.Collections.IEnumerator AutoContinue()
                {
                    while (delay > 0f)
                    {
                        delay -= 1f;
                        delaytext.text = string.Format("AutoContinueDelayText".GetString(), delay.ToString());
                        yield return new WaitForSeconds(1f);
                    }
                    var nav = __instance?.Navigation;
                    if (nav == null) yield break;
                    nav.NextGame();
                }
            }
        }
    }
}