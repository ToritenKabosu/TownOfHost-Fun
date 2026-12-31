using HarmonyLib;
using Hazel;
using TownOfHost.Modules;
using TownOfHost.Roles.AddOns.Common;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;

namespace TownOfHost.Patches.ISystemType;

[HarmonyPatch(typeof(ReactorSystemType), nameof(ReactorSystemType.UpdateSystem))]
public static class ReactorSystemTypeUpdateSystemPatch
{
    public static bool Prefix(ReactorSystemType __instance, [HarmonyArgument(0)] PlayerControl player, [HarmonyArgument(1)] MessageReader msgReader, ref byte __state /* amount */)
    {
        byte amount;
        {
            var newReader = MessageReader.Get(msgReader);
            amount = newReader.ReadByte();
            newReader.Recycle();
        }
        __state = amount;
        if (!AmongUsClient.Instance.AmHost || Utils.NowKillFlash || GameStates.CalledMeeting)
        {
            return true;
        }
        if (amount.HasBit(SwitchSystem.DamageSystem))
        {
            return true;
        }

        if (player.Is(CustomRoles.Slacker))
        {
            return false;
        }
        if (Options.CurrentGameMode is CustomGameMode.SuddenDeath or CustomGameMode.MurderMystery) return false;
        if (RoleAddAddons.GetRoleAddon(player.GetCustomRole(), out var data, player, subrole: CustomRoles.Slacker) && data.GiveSlacker.GetBool()) return false;

        if (Amnesia.CheckAbility(player))
            if (player.GetRoleClass() is ISystemTypeUpdateHook systemTypeUpdateHook && !systemTypeUpdateHook.UpdateReactorSystem(__instance, amount))
            {
                return false;
            }
        foreach (var roleclass in CustomRoleManager.AllActiveRoles)
        {
            roleclass.Value.OnFixSabotage(player, Main.SabotageType, amount);
        }
        return true;
    }
    public static void Postfix(ReactorSystemType __instance, byte __state /* amount */ )
    {
        // サボタージュ発動時
        if (__state == ReactorSystemType.StartCountdown)
        {
            switch (Options.CurrentGameMode)
            {
                case CustomGameMode.SuddenDeath: __instance.Countdown = SuddenDeathMode.SuddenDeathReactortime.GetFloat(); return;
                case CustomGameMode.MurderMystery: __instance.Countdown = 60; return;
            }
            if (!Options.SabotageActivetimerControl.GetBool())
            {
                return;
            }
            var duration = (CustomMapNames)Main.NormalOptions.MapId switch
            {
                CustomMapNames.Skeld => Options.SkeldReactorTimeLimit.GetFloat(),
                CustomMapNames.MiraHQ => Options.MiraReactorTimeLimit.GetFloat(),
                CustomMapNames.Polus => Options.PolusReactorTimeLimit.GetFloat(),
                CustomMapNames.Fungle => Options.FungleReactorTimeLimit.GetFloat(),
                _ => float.NaN,
            };
            if (!float.IsNaN(duration))
            {
                __instance.Countdown = duration;
            }
        }
    }
}
