using System.Collections.Generic;
using TownOfHost.Roles.Core;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public class Guarding : IAddon
    {
        public int Id { get => 16800; }
        public CustomRoles Role { get => CustomRoles.Guarding; }
        public AddonType Type { get => AddonType.Buff; }
        public string RoleMark { get => "ζ"; }
        public string Command { get => "gi"; }
        public From From { get => From.TownOfHost_Y; }
        public List<byte> PlayerIdList { get; set; }
        private static OptionItem OptionAddGuard;
        public static OptionItem GuardPower;
        public static int HaveGuard;
        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.Guarding, fromtext: UtilsOption.GetFrom(From.TownOfHost_Y));
            AddOnsAssignData.Create(Id + 10, CustomRoles.Guarding, true, true, true, true);
            ObjectOptionitem.Create(Id + 52, "AddonOption", true, "", TabGroup.Addons).SetOptionName(() => "Role Option").SetSubRoleOptionItem(CustomRoles.Guarding);
            OptionAddGuard = IntegerOptionItem.Create(Id + 50, "AddGuardCount", new(1, 10, 1), 1, TabGroup.Addons, false).SetSubRoleOptionItem(CustomRoles.Guarding);
            GuardPower = Utils.CreateGuardPowerOption(Role, Id + 51, "GuardPower", TabGroup.Addons, 1).SetSubRoleOptionItem(CustomRoles.Guarding);
        }
        public void Init()
        {
            HaveGuard = OptionAddGuard.GetInt();
        }
    }
}