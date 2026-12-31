using System.Collections.Generic;
using System.Linq;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using TownOfHost.Roles.Neutral;
using UnityEngine;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public class Spark : IAddon
    {
        public int Id => 10007300;
        public CustomRoles Role => CustomRoles.Spark;
        public AddonType Type => AddonType.Debuff;
        public string RoleMark => "ξ";
        public string Command => "spk";
        public Color RoleColor => UtilsRoleText.GetRoleColor(Role);
        public List<byte> PlayerIdList { get; set; }
        private static IAddon Instance;

        public static OptionItem
            TimeLimit,
            StartTimerOnFirstKill
            ;
        static ByteFloatDict timer;
        static ByteIntDict befoneFloorTimer;
        static float limit;
        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.Spark);
            AddOnsAssignData.Create(Id + 10, CustomRoles.Spark, true, true, true, true);
            TimeLimit = FloatOptionItem.Create(Id + 50, "SerialKillerLimit", new(5f, 900f, 1f), 60f, TabGroup.Addons, false).SetParent(CustomRoleSpawnChances[CustomRoles.Spark]).SetParentRole(CustomRoles.Spark).SetValueFormat(OptionFormat.Seconds);
            StartTimerOnFirstKill = BooleanOptionItem.Create(Id + 51, "StartTimerOnFirstKill", true, TabGroup.Addons, false).SetParent(CustomRoleSpawnChances[CustomRoles.Spark]).SetParentRole(CustomRoles.Spark);
        }

        public void Init()
        {
            limit = TimeLimit.GetFloat();
            timer = new();
            befoneFloorTimer = new();
            Instance = this;
            CustomRoleManager.MarkOthers.Add(GetMarkOthers);

            // AirshipだったらOnSpawnでリセット
            if (Main.NormalOptions.MapId != (byte)CustomMapNames.Airship)
            {
                _ = new LateTask(() =>
                {
                    foreach (var pc in PlayerCatch.AllPlayerControls.Where(p => p.Is(CustomRoles.Spark)))
                    {
                        timer[pc.PlayerId] = StartTimerOnFirstKill.GetBool() || !CheckCanKill(pc) ? float.MinValue : 0f;
                        befoneFloorTimer[pc.PlayerId] = StartTimerOnFirstKill.GetBool() || !CheckCanKill(pc) ? int.MinValue : 0;
                    }
                }, 12f + Main.LagTime, "TimeKeeping ResetTime");
            }
        }

        public static void OnSpawn(byte playerId)
        {
            // リセット
            timer[playerId] = StartTimerOnFirstKill.GetBool() || !CheckCanKill(playerId.GetPlayerControl()) ? float.MinValue : 0f;
            befoneFloorTimer[playerId] = StartTimerOnFirstKill.GetBool() || !CheckCanKill(playerId.GetPlayerControl()) ? int.MinValue : 0;
        }

        public static void OnFixedUpdateOthers(PlayerControl player)
        {
            if (!GameStates.introDestroyed) return;
            if (!Instance.PlayerIdList.Contains(player.PlayerId) || !AmongUsClient.Instance.AmHost || ExileController.Instance) return;
            var playerId = player.PlayerId;
            if (timer[playerId] != float.MinValue && CheckCanKill(player))
            {
                timer[playerId] += Time.fixedDeltaTime;
                // FloorTimer
                if (Mathf.FloorToInt(timer[playerId]) != befoneFloorTimer[playerId])
                {
                    UtilsNotifyRoles.NotifyRoles();
                    befoneFloorTimer[playerId] = Mathf.FloorToInt(timer[playerId]);
                }
                if (timer[playerId] < limit) return;
                // タイムアップ
                Logger.Info("時間切れ", "Spark");
                player.Suicide();
            }
            else
            {
                timer[playerId] = float.MinValue;
            }
        }

        public static void OnMurderPlayerOthers(MurderInfo info)
        {
            var (killer, target) = info.AttemptTuple;
            if (!Instance.PlayerIdList.Contains(killer.PlayerId)) return;
            if (!killer.IsAlive()) return;
            if (CheckCanKill(killer))
            {
                timer[killer.PlayerId] = 0f;
                Logger.Info("タイマーリセット", "Spark");
            }
            else
            {
                timer[killer.PlayerId] = float.MinValue;
                Logger.Info("キルできない状態でした", "Spark");
            }
        }

        public static string GetMarkOthers(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
        {
            seen ??= seer;
            if (!seer.Is(seen) || Instance?.PlayerIdList == null || !Instance.PlayerIdList.Contains(seer.PlayerId) || timer?.ContainsKey(seer.PlayerId) != true) return "";
            return $"<color={StringHelper.ColorCode(Instance.RoleColor)}>{{{(timer[seer.PlayerId] != float.MinValue ? Mathf.FloorToInt(timer[seer.PlayerId]) : "-")}}}</color>";
        }

        public static bool CheckCanKill(PlayerControl pc)
            => !((pc.GetRoleClass() as IKiller)?.CanUseKillButton() == false || // キルボタンが使えないか、
            (pc.Is(CustomRoles.SlowStarter) && !SlowStarter.cankill) || // スロースターターでキル不可状態か、
            (pc.Is(CustomRoles.Yandere) && !Yandere.CanKill[pc.PlayerId])// ヤンデレでキルできない
            );
    }
}