using System.Collections.Generic;
using TownOfHost.Roles.Core;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public class Autopsy : IAddon
    {
        public int Id { get => 16600; }
        public CustomRoles Role { get => CustomRoles.Autopsy; }
        public AddonType Type { get => AddonType.Buff; }
        public string RoleMark { get => "Å"; }
        public string Command { get => "Au"; }
        public From From { get => From.TOR_GM_Edition; }
        public List<byte> PlayerIdList { get; set; }
        public static OptionItem CanUseActiveComms;
        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.Autopsy, fromtext: UtilsOption.GetFrom(From.TownOfHost_Y));
            AddOnsAssignData.Create(Id + 10, CustomRoles.Autopsy, true, true, true, true);
            ObjectOptionitem.Create(Id + 51, "AddonOption", true, "", TabGroup.Addons).SetOptionName(() => "Role Option").SetSubRoleOptionItem(CustomRoles.Autopsy);
            CanUseActiveComms = BooleanOptionItem.Create(Id + 50, "CanUseActiveComms", true, TabGroup.Addons, false).SetSubRoleOptionItem(CustomRoles.Autopsy);
        }
    }
}