using System.Collections.Generic;
using TownOfHost.Roles.Core;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public class Lighting : IAddon
    {
        public int Id { get => 17000; }
        public CustomRoles Role { get => CustomRoles.Lighting; }
        public AddonType Type { get => AddonType.Buff; }
        public string RoleMark { get => "＊"; }
        public string Command { get => "Li"; }
        public From From { get => From.TownOfHost_Y; }
        public List<byte> PlayerIdList { get; set; }
        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.Lighting, fromtext: UtilsOption.GetFrom(From.TownOfHost_Y));
            AddOnsAssignData.Create(Id + 10, CustomRoles.Lighting, true, true, false, true);
        }
    }
}