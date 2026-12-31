using HarmonyLib;
using static TownOfHost.MainMenuManagerPatch;

namespace TownOfHost.Patches;

[HarmonyPatch(typeof(StoreMenu))]
public static class StoreMenuPatch
{
    [HarmonyPatch(nameof(StoreMenu.Start)), HarmonyPostfix]
    public static void StartPostfix(StoreMenu __instance)
    {
        if (Statistics_ScrollStuff == null || Statistics_ScrollStuff.gameObject == null)
        {
            var sc = __instance.transform.FindChild("Background/Scroll Stuff").gameObject;
            Statistics_ScrollStuff = UnityEngine.Object.Instantiate(sc, UnityEngine.Object.FindObjectOfType<MainMenuManager>().transform);
            Statistics_ScrollStuff.gameObject.name = "stscroll";
            Statistics_ScrollStuff.transform.SetX(-2.2903f);
            Statistics_ScrollStuff.transform.localScale = new(0.88f, 0.88f, 1f);
            var Scroller = Statistics_ScrollStuff.transform.GetChild(0);
            Scroller.GetChild(3).DestroyChildren();//inner全削除
            Statistics_ScrollStuff.gameObject.SetActive(false);
            var Scroller_sc = Scroller.GetComponent<Scroller>();
            Scroller_sc.ScrollbarYBounds.max += 0.12f;
        }
    }
}
