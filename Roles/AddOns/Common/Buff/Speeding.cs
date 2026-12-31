using System.Collections.Generic;
using TownOfHost.Roles.Core;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public class Speeding : IAddon
    {
        public int Id { get => 17900; }
        public CustomRoles Role { get => CustomRoles.Speeding; }
        public AddonType Type { get => AddonType.Buff; }
        public string RoleMark { get => "∈"; }
        public string Command { get => "sd"; }
        public List<byte> PlayerIdList { get; set; }

        private static OptionItem OptionSpeed;
        public static float Speed;
        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.Speeding);
            AddOnsAssignData.Create(Id + 10, CustomRoles.Speeding, true, true, true, true);
            ObjectOptionitem.Create(Id + 51, "AddonOption", true, "", TabGroup.Addons).SetOptionName(() => "Role Option").SetSubRoleOptionItem(CustomRoles.Speeding);
            OptionSpeed = FloatOptionItem.Create(Id + 50, "AddSpeed", new(0.25f, 10f, 0.25f), 0.5f, TabGroup.Addons, false).SetSubRoleOptionItem(CustomRoles.Speeding);
        }

        public void Init()
        {
            Speed = OptionSpeed.GetFloat();
        }
    }
}