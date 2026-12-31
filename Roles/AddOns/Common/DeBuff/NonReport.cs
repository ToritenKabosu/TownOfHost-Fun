using System.Collections.Generic;
using TownOfHost.Roles.Core;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public class NonReport : IAddon
    {
        public int Id { get => 18600; }
        public CustomRoles Role { get => CustomRoles.NonReport; }
        public AddonType Type { get => AddonType.Debuff; }
        public string RoleMark { get => "Ｒ"; }
        public string Command { get => "Nr"; }
        public From From { get => From.TownOfHost_Y; }
        public List<byte> PlayerIdList { get; set; }
        public static OptionItem OptionNonReportMode;
        public static NonReportMode Mode;
        public enum NonReportMode
        {
            NotButton,
            NotReport,
            NonReportModeAll,
        }
        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.NonReport, fromtext: UtilsOption.GetFrom(From.TownOfHost_Y));
            AddOnsAssignData.Create(Id + 10, CustomRoles.NonReport, true, true, true, true);
            ObjectOptionitem.Create(Id + 51, "AddonOption", true, "", TabGroup.Addons).SetOptionName(() => "Role Option").SetSubRoleOptionItem(CustomRoles.NonReport);
            OptionNonReportMode = StringOptionItem.Create(Id + 50, "ConverMode", EnumHelper.GetAllNames<NonReportMode>(), 0, TabGroup.Addons, false)
            .SetSubRoleOptionItem(CustomRoles.NonReport);
        }
        public void Init()
        {
            Mode = (NonReportMode)OptionNonReportMode.GetValue();
        }
    }
}