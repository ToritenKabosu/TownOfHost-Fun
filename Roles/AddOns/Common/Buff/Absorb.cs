using System.Collections.Generic;
using TownOfHost.Roles.Core;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public class Absorb : IAddon
    {
        public int Id => 24900;
        public CustomRoles Role => CustomRoles.Absorb;
        public AddonType Type => AddonType.Buff;
        public string RoleMark => "Г";
        public string Command => "Abs";
        public List<byte> PlayerIdList { get; set; }
        private static OptionItem OptionAddGuard;
        private static OptionItem OptionGuardPower;
        private static OptionItem OptionDisableDay;
        private static OptionItem OptionDisablePlayerCount;
        public static int HaveGuard, DisableDay, DisablePlayerCount;
        public static ByteIntDict AbsorbGuard;
        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.Absorb);
            AddOnsAssignData.Create(Id + 10, CustomRoles.Absorb, true, true, true, true);
            ObjectOptionitem.Create(Id + 55, "AddonOption", true, "", TabGroup.Addons).SetOptionName(() => "Role Option").SetSubRoleOptionItem(CustomRoles.Absorb);
            OptionAddGuard = IntegerOptionItem.Create(Id + 50, "AddGuardCount", new(1, 10, 1), 1, TabGroup.Addons, false).SetSubRoleOptionItem(CustomRoles.Absorb);
            OptionGuardPower = Utils.CreateGuardPowerOption(CustomRoles.Absorb, Id + 51, "GuardPower", TabGroup.Addons, 1).SetSubRoleOptionItem(CustomRoles.Absorb);
            OptionDisableDay = IntegerOptionItem.Create(Id + 52, "AbsorbDisableDay", new(0, 30, 1), 3, TabGroup.Addons, false).SetSubRoleOptionItem(CustomRoles.Absorb).SetZeroNotation(OptionZeroNotation.Off);
            OptionDisablePlayerCount = IntegerOptionItem.Create(Id + 53, "AbsorbDisablePlayerCount", new(0, 15, 1), 6, TabGroup.Addons, false).SetSubRoleOptionItem(CustomRoles.Absorb).SetZeroNotation(OptionZeroNotation.Off);
        }
        public void Init()
        {
            AbsorbGuard = new();
            HaveGuard = OptionAddGuard.GetInt();
            DisableDay = OptionDisableDay.GetInt();
            DisablePlayerCount = OptionDisablePlayerCount.GetInt();
        }
        public void Add(byte playerId)
        {
            AbsorbGuard.TryAdd(playerId, HaveGuard);
        }

        public static bool IsActive()
        {
            // offではなく、無効化される人数より生存人数がおおい
            if (0 < DisablePlayerCount && DisablePlayerCount < PlayerCatch.AllAlivePlayersCount) return true;
            // offではなく、無効化される日数に達してない
            if (0 < DisableDay && UtilsGameLog.day < DisableDay) return true;

            return false;
        }
    }
}