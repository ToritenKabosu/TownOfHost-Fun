using System.Collections.Generic;
using TownOfHost.Roles.Core;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public class Connecting : IAddon
    {
        public int Id { get => 16700; }
        public CustomRoles Role { get => CustomRoles.Connecting; }
        public AddonType Type { get => AddonType.Buff; }
        public string RoleMark { get => "Ψ"; }
        public string Command { get => "Cn"; }
        public List<byte> PlayerIdList { get; set; }
        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.Connecting, new(2, 15, 1));
            AddOnsAssignDataTeamImp.Create(Id + 10, CustomRoles.Connecting, true, true, true);
        }
    }
}