using System.Collections.Generic;
using TownOfHost.Roles.Core;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public class Transparent : IAddon
    {
        public int Id { get => 18900; }
        public CustomRoles Role { get => CustomRoles.Transparent; }
        public AddonType Type { get => AddonType.Debuff; }
        public string RoleMark { get => "Ｔ"; }
        public string Command { get => "tr"; }
        public List<byte> PlayerIdList { get; set; }
        public static IAddon Instance;

        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.Transparent);
            AddOnsAssignData.Create(Id + 10, CustomRoles.Transparent, true, true, true, true);
        }

        public void Init()
        {
            Instance = this;
        }
    }
}