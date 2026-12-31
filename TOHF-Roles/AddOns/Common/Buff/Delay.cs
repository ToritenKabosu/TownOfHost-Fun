using System.Collections.Generic;
using System.Linq;
using TownOfHost.Roles.Core;
using UnityEngine;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public class Delay : IAddon
    {
        public int Id { get => 10003100; }
        public CustomRoles Role { get => CustomRoles.Delay; }
        public AddonType Type { get => AddonType.Buff; }
        public string RoleMark { get => "~"; } // ~
        public string Command { get => "Dly"; }
        public List<byte> PlayerIdList { get; set; }
        private static IAddon Instance;

        public static OptionItem OptionKillDelay;
        public static OptionItem ChangeDeathReason;

        // キル待ちプレイヤーDict
        // 値は左からキラー、ターゲット、残り時間
        public static Dictionary<byte, (byte target, float waitTime)> KillWaitPlayersData;
        public static Dictionary<byte, float> KillCDs;
        public static float delayTime;

        enum Opt
        {
            VampireKillDelay
        }

        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.Delay, new(1, 3, 1));
            AddOnsAssignDataOnlyKiller.Create(Id + 10, CustomRoles.Delay, true, true, true, true);
            OptionKillDelay = FloatOptionItem.Create(Id + 50, "VampireKillDelay", new(1f, 1000f, 0.1f), 5f, TabGroup.Addons, false).SetParent(CustomRoleSpawnChances[CustomRoles.Delay]).SetParentRole(CustomRoles.Delay).SetValueFormat(OptionFormat.Seconds);
            ChangeDeathReason = BooleanOptionItem.Create(Id + 51, "ChauffeurChangeDeathReason", true, TabGroup.Addons, false).SetParent(CustomRoleSpawnChances[CustomRoles.Delay]).SetParentRole(CustomRoles.Delay).SetValueFormat(OptionFormat.Seconds);
        }

        public void Init()
        {
            delayTime = OptionKillDelay.GetFloat();
            KillWaitPlayersData = new();
            KillWaitPlayersData.Clear();
            KillCDs = new();
            KillCDs.Clear();
            Instance = this;
            CustomRoleManager.OnFixedUpdateOthers.Add(OnFixedUpdate);
        }
        private static void OnFixedUpdate(PlayerControl player)
        {
            if (!GameStates.IsInGame) return;
            if (!AmongUsClient.Instance.AmHost) return;
            if (GameStates.CalledMeeting || KillWaitPlayersData.Keys.Count <= 0) return;
            if (Instance.PlayerIdList == null || Instance.PlayerIdList.Count == 0) return;
            byte firstAlive = byte.MaxValue;
            foreach (var holderId in Instance.PlayerIdList)
            {
                var holder = holderId.GetPlayerControl();
                if (holder != null && holder.IsAlive())
                {
                    firstAlive = holderId;
                    break;
                }
            }
            if (firstAlive == byte.MaxValue || player.PlayerId != firstAlive) return;
            foreach (var data in KillWaitPlayersData.ToArray())
            {
                byte killerKey = data.Key;
                var dict = data.Value;

                var (targetId, waitTime) = data.Value;

                waitTime -= Time.fixedDeltaTime;
                KillWaitPlayersData[killerKey] = (targetId, waitTime);

                if (waitTime <= 0) // 時間切れ!!
                {
                    var killer = killerKey.GetPlayerControl();
                    var target = targetId.GetPlayerControl();
                    if (killer == null || target == null)
                    {
                        KillWaitPlayersData.Remove(killerKey);
                        continue;
                    }
                    CustomRoleManager.OnCheckMurder(killer, target, killer, target, false, false, 1);

                    _ = new LateTask(() =>
                    {
                        KillWaitPlayersData.Remove(killerKey);
                        if (killer == null || target == null) return;
                        killer.SetKillCooldown(KillCDs[killerKey]);
                        killer.RpcProtectedMurderPlayer();
                        if (ChangeDeathReason.GetBool() && target.CheckDeathReason(CustomDeathReason.Kill))
                            target.SetDeathReason(CustomDeathReason.DelayKill);

                    }, 0.05f, "Delay Data Delete");
                }
            }
        }
    }
}
