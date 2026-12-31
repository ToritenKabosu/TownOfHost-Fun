using System.Collections.Generic;
using TownOfHost.Roles.Core;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public class Management : IAddon
    {
        public int Id { get => 17200; }
        public CustomRoles Role { get => CustomRoles.Management; }
        public AddonType Type { get => AddonType.Buff; }
        public string RoleMark { get => "θ"; }
        public string Command { get => "Dr"; }
        public From From { get => From.TownOfHost_Y; }
        public List<byte> PlayerIdList { get; set; }

        private static OptionItem OptionPercentGage;
        private static OptionItem OptionCanSeeActivecomms;
        public static OptionItem Meeting;
        public static OptionItem OptionRoughPercentage;

        public static bool CanSeeActiveComms;
        public static bool PercentGage;
        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.Management, fromtext: UtilsOption.GetFrom(From.TownOfHost_Y));
            AddOnsAssignData.Create(Id + 10, CustomRoles.Management, true, true, true, true);
            ObjectOptionitem.Create(Id + 57, "AddonOption", true, "", TabGroup.Addons).SetOptionName(() => "Role Option").SetSubRoleOptionItem(CustomRoles.Management);
            OptionPercentGage = BooleanOptionItem.Create(Id + 50, "PercentGage", true, TabGroup.Addons, false).SetSubRoleOptionItem(CustomRoles.Management);
            OptionRoughPercentage = BooleanOptionItem.Create(Id + 51, "RoughPercentage", true, TabGroup.Addons, false).SetParent(OptionPercentGage).SetParentRole(CustomRoles.Management);
            OptionCanSeeActivecomms = BooleanOptionItem.Create(Id + 55, "CanUseActiveComms", true, TabGroup.Addons, false).SetSubRoleOptionItem(CustomRoles.Management);
            Meeting = BooleanOptionItem.Create(Id + 56, "CanseeMeeting", true, TabGroup.Addons, false).SetSubRoleOptionItem(CustomRoles.Management);
        }
        public static void Init()
        {
            PercentGage = OptionPercentGage.GetBool();
            CanSeeActiveComms = OptionCanSeeActivecomms.GetBool();
        }
    }
}