using System.Collections.Generic;
using TownOfHost.Roles.Core;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public class MagicHand : IAddon
    {
        public int Id { get => 17100; }
        public CustomRoles Role { get => CustomRoles.MagicHand; }
        public AddonType Type { get => AddonType.Buff; }
        public string RoleMark { get => "ж"; }
        public string Command { get => "MaH"; }
        public List<byte> PlayerIdList { get; set; }
        public static OptionItem KillDistance;
        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.MagicHand);
            AddOnsAssignDataOnlyKiller.Create(Id + 10, CustomRoles.MagicHand, true, true, true, true);
            ObjectOptionitem.Create(Id + 8, "AddonOption", true, "", TabGroup.Addons).SetOptionName(() => "Role Option").SetSubRoleOptionItem(CustomRoles.MagicHand);
            KillDistance = StringOptionItem.Create(Id + 9, "KillRenge", EnumHelper.GetAllNames<OverrideKilldistance.KillDistance>(), 0, TabGroup.Addons, false).SetSubRoleOptionItem(CustomRoles.MagicHand);
        }
    }
}