using System.Collections.Generic;
using TownOfHost.Roles.Core;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public class Betrayal : IAddon
    {
        public int Id { get => 10004000; }
        public CustomRoles Role { get => CustomRoles.BetrayalAddon; }
        public AddonType Type { get => AddonType.Buff; }
        public string RoleMark { get => "≠"; }
        public string Command { get => "Bet"; }
        public List<byte> PlayerIdList { get; set; }
        public static IAddon Instance;

        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.BetrayalAddon, new(1, 3, 1));
            AddOnsAssignData.Create(Id + 10, CustomRoles.BetrayalAddon, false, false, true, false);
        }
        public void Init()
        {
            Instance = this;
        }
    }
}
