using HarmonyLib;
using Hazel;
using TownOfHost.Roles.AddOns.Common;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Impostor;
using TownOfHost.Roles.Neutral;

namespace TownOfHost
{
    // 参考: TownOfHost_ForE様
    public static class PetPatch
    {
        [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.TryPet))]
        class HostOrClient
        {
            public static void Prefix(PlayerControl __instance)
            {
                PetAction(__instance, true);

                if (!PetMaster.UseSkill && !NicePetMaster.UseSkill && __instance.GetRoleClass() is IPet ipet && ipet.CancelPet(__instance))
                {
                    __instance.MyPhysics.CancelPet();
                }
            }
        }

        [HarmonyPatch(typeof(PlayerPhysics), nameof(PlayerPhysics.HandleRpc))]
        class NonClient
        {
            public static void Prefix(PlayerPhysics __instance, [HarmonyArgument(0)] byte callId,
                [HarmonyArgument(1)] MessageReader reader)
            {
                var rpcType = callId == 51 ? RpcCalls.Pet : (RpcCalls)callId;
                if (rpcType != RpcCalls.Pet) return;

                /*
                if (!PetMaster.UseSkill && !NicePetMaster.UseSkill && __instance.myPlayer?.GetRoleClass() is IPet ipet && ipet.CancelPet(__instance.myPlayer))
                {
                    __instance.CancelPet();
                }
                */

                PetAction(__instance.myPlayer, false);
            }
        }
        /// <summary>
        /// プレイヤーがペットを持っているか確認して、持っていなかった場合ペットをセットします。
        /// </summary>
        public static void CheckAndSetPet(this PlayerControl player)
        {
            // アンチチートの影響でスキン変更が出来ない。
            //player.RpcSetPet("pet_HolidayHamPet");
        }

        private static void PetAction(PlayerControl player, bool isLocalAction)
        {
            if ((GameStates.IsInGame || GameStates.InGame) && !PetMaster.UseSkill && !NicePetMaster.UseSkill)
            {
                DesPair.CheckAndRealized();
                (player.GetRoleClass() as IPet)?.OnPetButton(player);

                if (isLocalAction
                    && (player.Is(CustomRoles.AddonToilet) || RoleAddAddons.GetRoleAddon(player.GetCustomRole(), out var data, player, subrole: CustomRoles.AddonToilet) && data.GiveToilet.GetBool())
                     && Main.NormalOptions.MapId is (byte)CustomMapNames.Airship)
                    Toilet.OnToilet(player);
            }
        }
    }

}
