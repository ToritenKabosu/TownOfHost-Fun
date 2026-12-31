using System.Collections.Generic;
using TownOfHost.Roles.Core;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    internal class Taking
    {
        public int Id { get => 10001700; }
        public CustomRoles Role { get => CustomRoles.Taking; }
        public AddonType Type { get => AddonType.Buff; }
        public string RoleMark { get => "þ"; }
        public string Command { get => "tkg"; } // 卵かけごはん...(^q^)
        public List<byte> PlayerIdList { get; set; }
        public static OptionItem CanSeeComms;

        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.Taking);
            AddOnsAssignData.Create(Id + 10, CustomRoles.Taking, true, true, true, true);
            CanSeeComms = BooleanOptionItem.Create(Id + 50, "CanUseActiveComms", true, TabGroup.Addons, false).SetParent(CustomRoleSpawnChances[CustomRoles.Taking]).SetParentRole(CustomRoles.Taking);
        }
    }
}
