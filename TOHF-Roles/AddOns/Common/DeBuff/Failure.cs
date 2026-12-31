using System.Collections.Generic;
using TownOfHost.Roles.Core;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public class Failure : IAddon
    {
        public int Id { get => 10002000; }
        public CustomRoles Role { get => CustomRoles.Failure; }
        public AddonType Type { get => AddonType.Debuff; }
        public string RoleMark { get => "℉"; }
        public string Command { get => "Fal"; }
        public List<byte> PlayerIdList { get; set; }

        public static OptionItem ProbabilityOfFailure;

        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.Failure, new(1, 3, 1));
            AddOnsAssignDataOnlyKiller.Create(Id + 10, CustomRoles.Failure, true, true, true, true);
            ProbabilityOfFailure = IntegerOptionItem.Create(Id + 50, "ProbabilityOfFailure", new(0, 100, 1), 30, TabGroup.Addons, false).SetParent(CustomRoleSpawnChances[CustomRoles.Failure]).SetParentRole(CustomRoles.Failure).SetValueFormat(OptionFormat.Percent);
        }
    }
}
