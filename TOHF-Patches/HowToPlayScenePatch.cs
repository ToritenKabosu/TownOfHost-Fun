using HarmonyLib;
using UnityEngine;

namespace TownOfHost.Patches;

[HarmonyPatch(typeof(HowToPlayScene))]
public static class HowToPlayScenePatch
{
    [HarmonyPatch(nameof(HowToPlayScene.Start)), HarmonyPostfix]
    public static void StartPostfix(HowToPlayScene __instance)
    {
        if (!Event.April) return;
        var background = new GameObject("Background");
        background.transform.localPosition = new(0f, 0f, 60f);
        background.transform.parent = __instance.transform;
        var sr = background.AddComponent<SpriteRenderer>();
        sr.sprite = UtilsSprite.LoadSprite(AprilManager.GetAprilMenubackgroundPath());
    }
}
