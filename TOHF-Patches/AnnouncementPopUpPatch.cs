using HarmonyLib;
using TMPro;

namespace TownOfHost.Patches;

[HarmonyPatch(typeof(AnnouncementPopUp))]
public static class AnnouncementPopUpPatch
{
    [HarmonyPatch(nameof(AnnouncementPopUp.UpdateAnnouncementText)), HarmonyPostfix]
    public static void UpdateAnnouncementTextPostfix(AnnouncementPopUp __instance)
    {
        var headertext = __instance.transform.FindChild("Sizer/Header/Title_Text").gameObject.GetComponent<TextMeshPro>();
        headertext.DestroyTranslator();

        if (__instance.AnnouncementBodyText.text.StartsWith($"<size=0%>{Main.ForkId}_MOD</size>"))
        {
            headertext.text = "ModAnnouncement".GetString();
        }
        else
        {
            headertext.text = Translator.GetString(StringNames.AmongUsAnnouncements);
        }
    }
}
