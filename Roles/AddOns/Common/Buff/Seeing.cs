using System.Collections.Generic;
using TownOfHost.Roles.Core;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public class Seeing : IAddon
    {
        public int Id { get => 17700; }
        public CustomRoles Role { get => CustomRoles.Seeing; }
        public AddonType Type { get => AddonType.Buff; }
        public string RoleMark { get => "☯"; }
        public string Command { get => "See"; }
        public From From { get => From.TownOfHost_Y; }
        public List<byte> PlayerIdList { get; set; }
        public static OptionItem OptionCanSeeActiveComms;
        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.Seeing, fromtext: UtilsOption.GetFrom(From.TownOfHost_Y));
            AddOnsAssignData.Create(Id + 10, CustomRoles.Seeing, true, true, true, true);
            ObjectOptionitem.Create(Id + 51, "AddonOption", true, "", TabGroup.Addons).SetOptionName(() => "Role Option").SetSubRoleOptionItem(CustomRoles.Seeing);
            OptionCanSeeActiveComms = BooleanOptionItem.Create(Id + 50, "CanUseActiveComms", true, TabGroup.Addons, false).SetSubRoleOptionItem(CustomRoles.Seeing);
        }
    }
}