using System.Collections.Generic;
using TownOfHost.Roles.Core;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public class Water : IAddon
    {
        public int Id { get => 19000; }
        public CustomRoles Role { get => CustomRoles.Water; }
        public AddonType Type { get => AddonType.Debuff; }
        public string RoleMark { get => "Ｗ"; }
        public string Command { get => "wt"; }
        public List<byte> PlayerIdList { get; set; }
        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.Water);
            AddOnsAssignData.Create(Id + 10, CustomRoles.Water, true, true, true, true);
        }
    }
}