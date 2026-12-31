// アイデア元: SuperNewRoles様
using System.Collections.Generic;
using TownOfHost.Roles.Core;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public sealed class Toilet : IAddon
    {
        public int Id { get => 10001600; }
        public CustomRoles Role { get => CustomRoles.AddonToilet; }
        public AddonType Type { get => AddonType.Buff; }
        public string RoleMark { get => "π"; }
        public string Command { get => "Til"; }
        public List<byte> PlayerIdList { get; set; }

        public static OptionItem CanSeeComms;
        public static bool imaaketa;
        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.AddonToilet);
            AddOnsAssignData.Create(Id + 10, CustomRoles.AddonToilet, true, true, true, true);
            CanSeeComms = BooleanOptionItem.Create(Id + 50, "CanseeComms", true, TabGroup.Addons, false).SetParent(CustomRoleSpawnChances[CustomRoles.AddonToilet]).SetParentRole(CustomRoles.AddonToilet);
        }
        public void Init()
        {
            imaaketa = false;
        }
        public static void OnToilet(PlayerControl player)
        {
            if (Utils.IsActive(SystemTypes.Comms) && !CanSeeComms.GetBool()) { }
            else
            {
                Logger.Info($"{player.GetRealName()}が、Toiletでドアを全開けしたよ。", "ShipStatusUpdateSystemPatch_HarmonyPatch(ShipStatus.UpdateSystem)_Prefix_=>_Toilet_OnToilet");
                imaaketa = true;
                ShipStatus.Instance.RpcUpdateSystem(SystemTypes.Doors, 79);
                ShipStatus.Instance.RpcUpdateSystem(SystemTypes.Doors, 80);
                ShipStatus.Instance.RpcUpdateSystem(SystemTypes.Doors, 81);
                ShipStatus.Instance.RpcUpdateSystem(SystemTypes.Doors, 82);
                _ = new LateTask(() =>
                {
                    imaaketa = false;
                }, 0.5f, "imaaketa kaizyo");
            }

        }
    }
}