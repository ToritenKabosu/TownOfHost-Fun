using System.Collections.Generic;
using TownOfHost.Roles.Core;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public class Tiebreaker : IAddon
    {
        public int Id { get => 18000; }
        public CustomRoles Role { get => CustomRoles.Tiebreaker; }
        public AddonType Type { get => AddonType.Buff; }
        public string RoleMark { get => "т"; }
        public string Command { get => "tb"; }
        public From From { get => From.TheOtherRoles; }
        public List<byte> PlayerIdList { get; set; }
        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.Tiebreaker, fromtext: "<color=#000000>From:</color><color=#ff0000>The Other Roles</color></size>");
            AddOnsAssignData.Create(Id + 10, CustomRoles.Tiebreaker, true, true, true, true);
        }
    }
}