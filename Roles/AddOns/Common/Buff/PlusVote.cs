using System.Collections.Generic;
using TownOfHost.Roles.Core;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public class PlusVote : IAddon
    {
        public int Id { get => 17500; }
        public CustomRoles Role { get => CustomRoles.PlusVote; }
        public AddonType Type { get => AddonType.Buff; }
        public string RoleMark { get => "р"; }
        public string Command { get => "Pv"; }
        public From From { get => From.TownOfHost_Y; }
        public List<byte> PlayerIdList { get; set; }
        public static OptionItem AdditionalVote;

        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.PlusVote, fromtext: UtilsOption.GetFrom(From.TownOfHost_Y));
            AddOnsAssignData.Create(Id + 10, CustomRoles.PlusVote, true, true, true, true);
            ObjectOptionitem.Create(Id + 51, "AddonOption", true, "", TabGroup.Addons).SetOptionName(() => "Role Option").SetSubRoleOptionItem(CustomRoles.PlusVote);
            AdditionalVote = IntegerOptionItem.Create(Id + 50, "MayorAdditionalVote", new(1, 99, 1), 1, TabGroup.Addons, false).SetValueFormat(OptionFormat.Votes).SetSubRoleOptionItem(CustomRoles.PlusVote);
        }
    }
}