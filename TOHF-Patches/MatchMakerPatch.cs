using HarmonyLib;
using TMPro;
using TownOfHost.Modules.ClientOptions;
using UnityEngine;

namespace TownOfHost.Patches
{
    [HarmonyPatch(typeof(MatchMaker))]
    public static class MatchMakerPatch
    {
        [HarmonyPatch(nameof(MatchMaker.Start)), HarmonyPostfix]
        public static void StartPostfix(MatchMaker __instance)
        {
            GameObject hh = null;
            if ((hh = GameObject.Find("Host Header")) != null)
            {
                if (ModFeatures.CustomizeMatchmakingMenu.IsEnabled())
                {
                    var ct = hh.transform.FindChild("CreateText")?.gameObject;
                    var createbtn = hh.transform.FindChild("CreateGameButton")?.gameObject;
                    if (ct != null && createbtn != null)
                    {
                        ct.SetActive(false);
                        createbtn.transform.position = new(-0.3268f, 1.233f, -2f);
                        var tmp = createbtn.transform.FindChild("Text_TMP")?.GetComponent<TextMeshPro>();
                        var ctTmp = ct.GetComponent<TextMeshPro>();
                        if (tmp != null && ctTmp != null) tmp.text = ctTmp.text;
                    }
                }

                if (ModFeatures.MainMenuBackground.IsEnabled())
                {
                    var MenuBackground = new GameObject("MenuBackground");
                    MenuBackground.transform.localPosition = new Vector3(0f, 0f, 600f);
                    var spriteRenderer = MenuBackground.AddComponent<SpriteRenderer>();
                    spriteRenderer.sprite = UtilsSprite.LoadSprite(Event.April ? AprilManager.GetAprilMenubackgroundPath() : "TownOfHost.Resources.MenuBackground.png", 190f);
                }
            }
        }
    }
}