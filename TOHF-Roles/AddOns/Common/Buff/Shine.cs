using System.Collections.Generic;
using TownOfHost.Roles.Core;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public class Shine : IAddon
    {
        public int Id { get => 10003200; }
        public CustomRoles Role { get => CustomRoles.Shine; }
        public AddonType Type { get => AddonType.Buff; }
        public string RoleMark { get => "※"; }
        public string Command { get => "Sne"; }
        public List<byte> PlayerIdList { get; set; }

        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.Shine);
            AddOnsAssignData.Create(Id + 10, CustomRoles.Shine, false, true, true, false);
        }
    }
}
