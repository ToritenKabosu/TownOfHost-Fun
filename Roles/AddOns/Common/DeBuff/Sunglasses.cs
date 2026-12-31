using System.Collections.Generic;
using TownOfHost.Roles.Core;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public class Sunglasses : IAddon
    {
        public int Id => 24200;
        public CustomRoles Role => CustomRoles.Sunglasses;
        public AddonType Type => AddonType.Debuff;
        public string RoleMark => "Ｓ";
        public string Command => "sgs";
        public List<byte> PlayerIdList { get; set; }
        public static OptionItem SunglassesVisionmagnification;

        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.Sunglasses, fromtext: UtilsOption.GetFrom(From.TheOtherRoles));
            AddOnsAssignData.Create(Id + 10, CustomRoles.Sunglasses, true, true, true, true);
            SunglassesVisionmagnification = FloatOptionItem.Create(Id + 50, "SunglassesVisionmagnification", new(1f, 100f, 1f), 75, TabGroup.Addons, false).SetSubRoleOptionItem(CustomRoles.Sunglasses).SetValueFormat(OptionFormat.Percent)
            .SetTooltip(() => string.Format(Translator.GetString("SunglassesVisionmagnification_Info"), Main.NormalOptions.CrewLightMod, Main.NormalOptions.CrewLightMod * SunglassesVisionmagnification.GetFloat() * 0.01f, Main.NormalOptions.ImpostorLightMod, Main.NormalOptions.ImpostorLightMod * SunglassesVisionmagnification.GetFloat() * 0.01f));
        }
    }
}