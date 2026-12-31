using System.Collections.Generic;
using TownOfHost.Roles.Core;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public class NonCounting : IAddon
    {
        public int Id { get => 10002800; }
        public CustomRoles Role { get => CustomRoles.NonCounting; }
        public AddonType Type { get => AddonType.Buff; }
        public string RoleMark { get => "Nc"; }
        public string Command { get => "Nnc"; }
        public List<byte> PlayerIdList { get; set; }
        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.NonCounting);
            AddOnsAssignData.Create(Id + 10, CustomRoles.NonCounting, true, true, true, true);
        }
    }
}
