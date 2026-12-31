using HarmonyLib;
using TMPro;

namespace TownOfHost.Patches;

[HarmonyPatch(typeof(Rewired.UI.ControlMapper.CustomButton))]
public static class CustomButtonPatch
{
    [HarmonyPatch(MethodType.Constructor)]
    [HarmonyPostfix]
    public static void ConstructorPostfix(Rewired.UI.ControlMapper.CustomButton __instance)
    {
        if (!AmongUsControlMapperPatch.active) return;

        TextMeshProUGUI txt =
            __instance.transform.FindChild("GlyphOrText/Object/Text")
            ?.GetComponent<TextMeshProUGUI>();

        if (txt == null) return;
        txt.text = CustomButtonTextReplace(txt.text);
    }
    public static string CustomButtonTextReplace(string txt)
    {
        if (txt.EndsWith("Arrow"))
        {
            txt = txt.Replace(" ", "").GetString();
        }
        return txt;
    }
}