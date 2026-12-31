using System.Collections.Generic;
using TownOfHost.Roles.Core;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public class Serial : IAddon
    {
        public int Id { get => 17800; }
        public CustomRoles Role { get => CustomRoles.Serial; }
        public AddonType Type { get => AddonType.Buff; }
        public string RoleMark { get => "∂"; }
        public string Command { get => "Se"; }
        public List<byte> PlayerIdList { get; set; }
        public static OptionItem KillCooldown;

        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.Serial);
            AddOnsAssignDataOnlyKiller.Create(Id + 10, CustomRoles.Serial, true, true, true, true);
            ObjectOptionitem.Create(Id + 51, "AddonOption", true, "", TabGroup.Addons).SetOptionName(() => "Role Option").SetSubRoleOptionItem(CustomRoles.Serial);
            KillCooldown = FloatOptionItem.Create(Id + 50, "KillCooldown", new(0f, 180f, 0.5f), 25f, TabGroup.Addons, false).SetValueFormat(OptionFormat.Seconds).SetSubRoleOptionItem(CustomRoles.Serial);
        }
    }
}