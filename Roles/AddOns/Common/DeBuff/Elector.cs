using System.Collections.Generic;
using TownOfHost.Roles.Core;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public class Elector : IAddon
    {
        public int Id { get => 18400; }
        public CustomRoles Role { get => CustomRoles.Elector; }
        public AddonType Type { get => AddonType.Debuff; }
        public string RoleMark { get => "Ｅ"; }
        public string Command { get => "El"; }
        public List<byte> PlayerIdList { get; set; }

        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.Elector);
            AddOnsAssignData.Create(Id + 10, CustomRoles.Elector, true, true, true, true);
        }
    }
}