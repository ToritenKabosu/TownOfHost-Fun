using System.Collections.Generic;
using TownOfHost.Roles.Core;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public class Revenger : IAddon
    {
        public int Id { get => 17600; }
        public CustomRoles Role { get => CustomRoles.Revenger; }
        public AddonType Type { get => AddonType.Buff; }
        public string RoleMark { get => "Я"; }
        public string Command { get => "Re"; }
        public From From { get => From.TownOfHost_Y; }
        public List<byte> PlayerIdList { get; set; }
        public static OptionItem RevengeToImpostor;
        public static OptionItem RevengeToCrewmate;
        public static OptionItem RevengeToMadmate;
        public static OptionItem RevengeToNeutral;
        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.Revenger, fromtext: UtilsOption.GetFrom(From.TownOfHost_Y));
            AddOnsAssignData.Create(Id + 10, CustomRoles.Revenger, true, true, true, true);
            ObjectOptionitem.Create(Id + 54, "AddonOption", true, "", TabGroup.Addons).SetOptionName(() => "Role Option").SetSubRoleOptionItem(CustomRoles.Revenger);
            RevengeToImpostor = BooleanOptionItem.Create(Id + 50, "NekoKabochaImpostorsGetRevenged", true, TabGroup.Addons, false).SetSubRoleOptionItem(CustomRoles.Revenger);
            RevengeToCrewmate = BooleanOptionItem.Create(Id + 51, "RevengeToCrewmate", true, TabGroup.Addons, false).SetSubRoleOptionItem(CustomRoles.Revenger);
            RevengeToMadmate = BooleanOptionItem.Create(Id + 52, "NekoKabochaMadmatesGetRevenged", true, TabGroup.Addons, false).SetSubRoleOptionItem(CustomRoles.Revenger);
            RevengeToNeutral = BooleanOptionItem.Create(Id + 53, "RevengeToNeutral", true, TabGroup.Addons, false).SetSubRoleOptionItem(CustomRoles.Revenger);
        }
    }
}