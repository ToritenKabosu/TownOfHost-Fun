using HarmonyLib;
using TMPro;
using UnityEngine;

namespace TownOfHost.Modules;

[HarmonyPatch(typeof(FriendsListUI))]
public static class FriendsListUIPatch
{
    [HarmonyPatch(typeof(FriendsListUI), nameof(FriendsListUI.OpenTab))]
    [HarmonyPostfix]
    public static void OpenTabPostfix(FriendsListUI __instance)
    {
        // SortingOrderを変更
        __instance.GetComponentsInChildren<SpriteRenderer>().Do(sr => sr.sortingOrder = 40);
        __instance.GetComponentsInChildren<TextMeshPro>().Do(tmp => tmp.sortingOrder = 40);
    }
}
