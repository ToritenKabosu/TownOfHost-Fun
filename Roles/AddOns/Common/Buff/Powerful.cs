using System.Collections.Generic;
using TownOfHost.Roles.Core;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public class Powerful : IAddon
    {
        public int Id => 24600;
        public CustomRoles Role => CustomRoles.Powerful;
        public AddonType Type => AddonType.Buff;
        public string RoleMark => "∠";
        public string Command => "pw";
        public List<byte> PlayerIdList { get; set; }

        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.Powerful);
            AddOnsAssignDataOnlyKiller.Create(Id + 10, CustomRoles.Powerful, true, true, true, true);
        }
    }
}