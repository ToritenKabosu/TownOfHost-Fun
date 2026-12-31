using System.Collections.Generic;
using TownOfHost.Roles.Core;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public class SabotageLock : IAddon
    {
        public int Id { get => 10005800; }
        public CustomRoles Role { get => CustomRoles.SabotageLock; }
        public AddonType Type { get => AddonType.Debuff; }
        public string RoleMark { get => "[S]"; }
        public string Command { get => "Sbl"; }
        public List<byte> PlayerIdList { get; set; }

        public static OptionItem
            LockDuringReactor,
            LockDuringComms,
            LockDuringElec,
            LockDuringMms
            ;

        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, Role, new(1, 3, 1));
            AddOnsAssignData.Create(Id + 10, Role, true, true, true, true);
            LockDuringReactor = BooleanOptionItem.Create(Id + 50, "LockDuringReactor", false, TabGroup.Addons, false).SetParent(CustomRoleSpawnChances[Role]).SetParentRole(Role);
            LockDuringComms = BooleanOptionItem.Create(Id + 51, "LockDuringComms", false, TabGroup.Addons, false).SetParent(CustomRoleSpawnChances[Role]).SetParentRole(Role);
            LockDuringElec = BooleanOptionItem.Create(Id + 52, "LockDuringElec", false, TabGroup.Addons, false).SetParent(CustomRoleSpawnChances[Role]).SetParentRole(Role);
            LockDuringMms = BooleanOptionItem.Create(Id + 53, "LockDuringMms", false, TabGroup.Addons, false).SetParent(CustomRoleSpawnChances[Role]).SetParentRole(Role);
        }

        public static bool OnEnterVent()
            => !(
            ((Utils.IsActive(SystemTypes.Reactor) || Utils.IsActive(SystemTypes.Laboratory) || Utils.IsActive(SystemTypes.HeliSabotage) || Utils.IsActive(SystemTypes.LifeSupp)) && LockDuringReactor.GetBool())
            || (Utils.IsActive(SystemTypes.Comms) && LockDuringComms.GetBool())
            || (Utils.IsActive(SystemTypes.Electrical) && LockDuringElec.GetBool())
            || (Utils.IsActive(SystemTypes.MushroomMixupSabotage) && LockDuringMms.GetBool())
            );
    }
}
