using System.Collections.Generic;
using TownOfHost.Roles.Core;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public class Slacker : IAddon
    {
        public int Id { get => 18800; }
        public CustomRoles Role { get => CustomRoles.Slacker; }
        public AddonType Type { get => AddonType.Debuff; }
        public string RoleMark { get => "ＳＬ"; }
        public string Command { get => "Sl"; }
        public List<byte> PlayerIdList { get; set; }
        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.Slacker);
            AddOnsAssignData.Create(Id + 10, CustomRoles.Slacker, true, true, true, true);
        }
    }
}