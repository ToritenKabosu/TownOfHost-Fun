using HarmonyLib;
using TMPro;
using static TownOfHost.Modules.ClientOptions.SoundSettingsScreen;

namespace TownOfHost.Patches;

[HarmonyPatch(typeof(AmongUsControlMapper))]
public static class AmongUsControlMapperPatch
{
    public static bool active = false;
    [HarmonyPatch(nameof(AmongUsControlMapper.OnEnable)), HarmonyPostfix, HarmonyPriority(Priority.VeryLow)]
    public static void OnEnablePostfix(AmongUsControlMapper __instance)
    {
        active = true;
        _ = new LateTask(() =>
        {
            if (Music != null) Music.gameObject.SetActive(false);
            if (Sound != null) Sound.gameObject.SetActive(false);
            if (Ambience != null) Ambience.gameObject.SetActive(false);
            if (MapTheme != null) MapTheme.gameObject.SetActive(false);
            // 翻訳
            var translatearray = new string[]
            {
            "MapToggle_Sabotage",
            "UseVentasImpostor",
            "Interact_Pet(Hold)",
            "Kill",
            "Report",
            "RoleAbility",
            "MoveLeft",
            "MoveRight",
            "MoveDown",
            "MoveUp",
            "QuickChatFavorite",
            "QuickChatClear",
            "QuickChatOpen",
            "ChatSend",
            "RightStickPress",
            "LeftStickPress"
            };
            var maincontentinner = __instance.transform.FindChild("Canvas/MainPageGroup/MainContent/MainContentInner");
            if (maincontentinner == null) return;
            var headers = maincontentinner.FindChild("InputGridGroup/InputGridContainer/Container/HeadersGroup").GetComponentsInChildren<TextMeshProUGUI>();
            foreach (var header in headers)
            {
                header.text = header.transform.parent.gameObject.name.GetString();
            }
            var texts = maincontentinner.FindChild("InputGridGroup/InputGridContainer/Container/ScrollRect/InputGridInnerGroup/ActionLabelColumn").GetComponentsInChildren<TextMeshProUGUI>();
            var loop = 0;
            foreach (var text in texts)
            {
                if (loop >= translatearray.Length) break;
                text.text = (translatearray[loop] + "Control").GetString();
                loop++;
            }
            var donebtntxt = maincontentinner.FindChild("Buttons/DoneButton/TextMeshPro Text").GetComponent<TextMeshProUGUI>();
            donebtntxt.text = "DoneButton".GetString();
            var restoredefaultbtntxt = maincontentinner.FindChild("Buttons/RestoreDefaultsButton/TextMeshPro Text").GetComponent<TextMeshProUGUI>();
            restoredefaultbtntxt.text = "RestoreDefaultsButton".GetString();
        }, 0.002f);
    }
    [HarmonyPatch(nameof(AmongUsControlMapper.OnDisable)), HarmonyPostfix]
    public static void OnDisablePostfix(AmongUsControlMapper __instance)
    {
        active = false;
        if (Music != null) Music.gameObject.SetActive(true);
        if (Sound != null) Sound.gameObject.SetActive(true);
        if (Ambience != null) Ambience.gameObject.SetActive(true);
        if (MapTheme != null) MapTheme.gameObject.SetActive(true);
    }
}
