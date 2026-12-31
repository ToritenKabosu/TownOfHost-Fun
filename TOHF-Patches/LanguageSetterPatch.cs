using System;
using System.Linq;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace TownOfHost.Patches
{
    [HarmonyPatch(typeof(LanguageSetter))]
    public static class LanguageSetterPatch
    {
        public static int[] modsupportedlangs = new int[]
                {
                (int)SupportedLangs.English,
                (int)SupportedLangs.Brazilian,
                (int)SupportedLangs.Portuguese,
                (int)SupportedLangs.Russian,
                (int)SupportedLangs.Japanese,
                (int)SupportedLangs.SChinese,
                (int)SupportedLangs.TChinese
                };
        static bool opened;
        [HarmonyPatch(nameof(LanguageSetter.Start)), HarmonyPostfix]
        public static void StartPostfix(LanguageSetter __instance)
        {
            opened = false;
            var backdrop = __instance.transform.FindChild("Backdrop").position = new(0f, 0.08f, -741.5f);
        }

        [HarmonyPatch(nameof(LanguageSetter.OnEnable)), HarmonyPostfix]
        public static void OnEnablePostfix(LanguageSetter __instance)
        {
            _ = new LateTask(() =>
            {
                if (opened) return;
                opened = true;
                var slider = __instance.transform.FindChild("Slider");
                var inner = slider.FindChild("Inner");
                var slider_sc = slider.gameObject.GetComponent<Scroller>();
                var langbtns = inner.gameObject.GetComponentsInChildren<LanguageButton>();
                var mod_supportedlang_btns = langbtns
                    .Where((btn, index) => modsupportedlangs.Contains(index))
                    .ToArray();
                var mod_unsupportedlang_btns = langbtns
                    .Where((btn, index) => !modsupportedlangs.Contains(index))
                    .ToArray();
                var localy = 2f;
                var YboundsMax = -0.2f;
                foreach (var btn in mod_supportedlang_btns)
                {
                    btn.transform.SetLocalY(localy);
                    localy -= 0.5f;
                    YboundsMax += 0.2f;
                }
                slider_sc.ContentYBounds.max = YboundsMax;
                foreach (var btn in mod_unsupportedlang_btns)
                {
                    btn.gameObject.SetActive(false);
                    UnityEngine.Object.Destroy(btn.gameObject);
                }

                // SortingOrderを変更
                __instance.GetComponentsInChildren<SpriteRenderer>().Do(sr => sr.sortingOrder = 40);
                __instance.GetComponentsInChildren<TextMeshPro>().Do(tmp => tmp.sortingOrder = 40);
            }, 0.05f);
        }
        [HarmonyPatch(nameof(LanguageSetter.SetLanguage)), HarmonyPostfix]
        public static void SetLanguagePostfix(LanguageSetter __instance,
            [HarmonyArgument(0)] LanguageButton selected)
        {
            if (TranslationController.Instance.currentLanguage.languageID == SupportedLangs.Japanese
                || !DisconnectPopup.InstanceExists) return;

            var timeoutable = UnityEngine.Object.FindObjectOfType<TimeOutableScreen>(true);
            if (timeoutable == null || !timeoutable.gameObject.activeSelf)
            {
                DisconnectPopup.Instance.ShowCustom(Translator.GetString("ThisLanguageOnlyPartiallySupported", TranslationController.Instance.currentLanguage.languageID));
            }
        }
    }
}
