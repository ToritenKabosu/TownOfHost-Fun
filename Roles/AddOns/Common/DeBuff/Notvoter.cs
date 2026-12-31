using System.Collections.Generic;
using TownOfHost.Roles.Core;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public class Notvoter : IAddon
    {
        public int Id { get => 18700; }
        public CustomRoles Role { get => CustomRoles.Notvoter; }
        public AddonType Type { get => AddonType.Debuff; }
        public string RoleMark { get => "Ｖ"; }
        public string Command { get => "nv"; }
        public List<byte> PlayerIdList { get; set; }

        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.Notvoter);
            AddOnsAssignData.Create(Id + 10, CustomRoles.Notvoter, true, true, true, true);
        }
    }
}