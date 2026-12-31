using HarmonyLib;
using TMPro;

namespace TownOfHost.Patches;

[HarmonyPatch(typeof(Rewired.UI.ControlMapper.Window))]
public static class WindowPatch
{
    [HarmonyPatch(nameof(__instance.OnEnable)), HarmonyPostfix]
    public static void ConstructorPostfix(Rewired.UI.ControlMapper.Window __instance)
    {
        if (!AmongUsControlMapperPatch.active) return;
        _ = new LateTask(() =>
        {
            var content = __instance.transform.FindChild("Content");
            if (content == null) return;
            var title = content.FindChild("Title Text")?.GetComponent<TextMeshProUGUI>();
            if (title == null) return;
            title.text = (title.text.Replace(" ", "").Replace("/", "_") + "Control").GetString();

            var content_txt = content.FindChild("Content Text")?.GetComponent<TextMeshProUGUI>();
            if (content_txt == null) return;
            if (content_txt.text.StartsWith("Press a key to assign it to "))
            {
                content_txt.text = string.Format("PressAssign".GetString(), title.text);
            }
            else if (content_txt.text.StartsWith("This will restore the default input configuration."))
            {
                content_txt.text = string.Format("RestoreDefault".GetString(), title.text);
            }
            else if (content_txt.text.EndsWith(" is already in use cannot be replaced."))
            {
                content_txt.text = string.Format("AlreadyUseCannotReplace".GetString(), CustomButtonPatch.CustomButtonTextReplace(content_txt.text.Replace(" is already in use cannot be replaced.", "")));
            }
            else if (content_txt.text.EndsWith("Do you want to replace it?"))
            {
                content_txt.text = string.Format("DoYouWantToReplace".GetString(), CustomButtonPatch.CustomButtonTextReplace(content_txt.text.Replace(" is already in use. Do you want to replace it?", "")));
            }
            var buttons = content.gameObject.GetComponentsInChildren<Rewired.UI.ControlMapper.CustomButton>();
            foreach (var btn in buttons)
            {
                var btnTmp = btn.GetComponentInChildren<TextMeshProUGUI>();
                if (btnTmp != null) btnTmp.text = btnTmp.text.GetString();
            }

        }, 0.02f);
    }
}
