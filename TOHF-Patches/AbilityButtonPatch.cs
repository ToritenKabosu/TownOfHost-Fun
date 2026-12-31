using System.Collections.Generic;
using AmongUs.GameOptions;
using HarmonyLib;
using UnityEngine;

namespace TownOfHost.Patches;

[HarmonyPatch(typeof(AbilityButton))]
public static class AbilityButtonPatch
{
    public static Dictionary<RoleTypes, Sprite> RoleAbilitySprites { get; set; } = new();

    [HarmonyPatch(typeof(RoleManager), nameof(RoleManager.SetRole))]
    [HarmonyPostfix]
    public static void OnRoleSetPostfix(PlayerControl targetPlayer, RoleTypes roleType)
    {
        if (targetPlayer != PlayerControl.LocalPlayer) return;

        var role = targetPlayer.Data?.Role;
        if (role == null) return;

        var image = role.Ability?.Image;
        if (image != null && !RoleAbilitySprites.ContainsKey(roleType))
            RoleAbilitySprites[roleType] = image;
    }
}
