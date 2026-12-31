using System.Collections.Generic;
using TownOfHost.Roles.Core;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public class InfoPoor : IAddon
    {
        public int Id { get => 18500; }
        public CustomRoles Role { get => CustomRoles.InfoPoor; }
        public AddonType Type { get => AddonType.Debuff; }
        public string RoleMark { get => "Ｉ"; }
        public string Command { get => "IP"; }
        public From From { get => From.TownOfHost_Y; }
        public List<byte> PlayerIdList { get; set; }

        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.InfoPoor, fromtext: UtilsOption.GetFrom(From.TownOfHost_Y));
            AddOnsAssignData.Create(Id + 10, CustomRoles.InfoPoor, true, true, true, true);
        }
    }
}