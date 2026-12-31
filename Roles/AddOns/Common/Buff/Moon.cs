using System.Collections.Generic;
using TownOfHost.Roles.Core;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public class Moon : IAddon
    {
        public int Id { get => 17300; }
        public CustomRoles Role { get => CustomRoles.Moon; }
        public AddonType Type { get => AddonType.Buff; }
        public string RoleMark { get => "э"; }
        public string Command { get => "Mo"; }
        public List<byte> PlayerIdList { get; set; }
        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.Moon);
            AddOnsAssignData.Create(Id + 10, CustomRoles.Moon, true, true, false, true);
        }
    }
}