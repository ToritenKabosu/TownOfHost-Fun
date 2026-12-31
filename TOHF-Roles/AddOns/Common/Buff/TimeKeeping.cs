using System.Collections.Generic;
using TownOfHost.Roles.Core;
using UnityEngine;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public class TimeKeeping : IAddon
    {
        public int Id { get => 10004400; }
        public CustomRoles Role { get => CustomRoles.TimeKeeping; }
        public AddonType Type { get => AddonType.Buff; }
        public string RoleMark { get => "Τ"; }
        public string Command { get => "Tkp"; }
        public List<byte> PlayerIdList { get; set; }
        private static IAddon Instance;

        public static float time;

        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.TimeKeeping);
            AddOnsAssignData.Create(Id + 10, CustomRoles.TimeKeeping, true, true, true, true);
        }
        public void Init()
        {
            Instance = this;
            // AirshipだったらOnSpawnでリセット
            if (Main.NormalOptions.MapId != (byte)CustomMapNames.Airship)
            {
                _ = new LateTask(() =>
                {
                    time = 0f;
                }, 12f + Main.LagTime, "TimeKeeping ResetTime");
            }
        }
        public static void OnSpawn()
        {
            time = 0f;
        }
        public static void OnStartMeeting()
        {
            if (!AmongUsClient.Instance.AmHost) return;
            if (Instance?.PlayerIdList == null || Instance.PlayerIdList.Count == 0) return;
            _ = new LateTask(() =>
                Instance.PlayerIdList.Do(id => Utils.SendMessage(string.Format("TimeKeepingThisTurnTimeMsg".GetString(), Mathf.Ceil(time)), id, "TimeKeepingTitle".GetString()))
            , 0.8f, "TimeKeeping SendMsg");
        }
    }
}
