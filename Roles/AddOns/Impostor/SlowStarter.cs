using System.Collections.Generic;
using TownOfHost.Roles.Core;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public class SlowStarter : IAddon
    {
        public int Id { get => 19500; }
        public CustomRoles Role { get => CustomRoles.SlowStarter; }
        public AddonType Type { get => AddonType.Debuff; }
        public string RoleMark { get => "Ｓs"; }
        public string Command { get => "sls"; }
        public List<byte> PlayerIdList { get; set; }

        private static OptionItem CanKillImpostorCount;
        private static OptionItem CanKillDay;
        public static bool cankill;
        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.SlowStarter, new(1, 3, 1));
            AddOnsAssignData.Create(Id + 10, CustomRoles.SlowStarter, false, false, true, false);
            ObjectOptionitem.Create(Id + 52, "AddonOption", true, "", TabGroup.Addons).SetOptionName(() => "Role Option").SetSubRoleOptionItem(CustomRoles.SlowStarter);
            CanKillImpostorCount = IntegerOptionItem.Create(Id + 50, "MafiaCanKillImpostorCount", new(1, 3, 1), 2, TabGroup.Addons, false).SetSubRoleOptionItem(CustomRoles.SlowStarter);
            CanKillDay = IntegerOptionItem.Create(Id + 51, "MafiaCanKillDay", new(0, 30, 1), 0, TabGroup.Addons, false).SetZeroNotation(OptionZeroNotation.Off).SetSubRoleOptionItem(CustomRoles.SlowStarter).SetValueFormat(OptionFormat.day);
        }
        static int cankillcount;
        public void Init()
        {
            cankillcount = CanKillImpostorCount.GetInt();
            cankill = false;
        }
        public static bool CanUseKill() => PlayerCatch.AliveImpostorCount <= cankillcount || cankill;
        public static void OnStartMeeting()
        {
            if (CanKillDay.GetInt() == 0) return;

            if (CanKillDay.GetInt() <= UtilsGameLog.day) cankill = true;
        }
    }
}