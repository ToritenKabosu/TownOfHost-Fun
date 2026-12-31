using System.Collections.Generic;
using TownOfHost.Roles.Core;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public class Clumsy : IAddon
    {
        public int Id { get => 18300; }
        public CustomRoles Role { get => CustomRoles.Clumsy; }
        public AddonType Type { get => AddonType.Debuff; }
        public string RoleMark { get => "Ｃ"; }
        public string Command { get => "lb"; }
        public From From { get => From.TownOfHost_Y; }
        public List<byte> PlayerIdList { get; set; }

        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.Clumsy, fromtext: UtilsOption.GetFrom(From.TownOfHost_Y));
            AddOnsAssignData.Create(Id + 10, CustomRoles.Clumsy, true, true, true, true);
        }
    }
}