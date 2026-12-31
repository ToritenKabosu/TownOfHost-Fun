using System.Collections.Generic;
using TownOfHost.Roles.Core;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public class Opener : IAddon
    {
        public int Id { get => 17400; }
        public CustomRoles Role { get => CustomRoles.Opener; }
        public AddonType Type { get => AddonType.Buff; }
        public string RoleMark { get => "п"; }
        public string Command { get => "Oe"; }
        public List<byte> PlayerIdList { get; set; }
        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.Opener);
            AddOnsAssignData.Create(Id + 10, CustomRoles.Opener, true, true, true, true);
        }
    }
}