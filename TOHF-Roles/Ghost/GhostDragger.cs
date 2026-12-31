/*using System.Collections.Generic;
using TownOfHost.Roles.Core;
using UnityEngine;
using static TownOfHost.Options;

namespace TownOfHost.Roles.Ghost
{
    public class GhostDragger
    {
        static GhostRoleAssingData Data;
        private static readonly int Id = 10002300;
        public static List<byte> playerIdList = new();
        public static OptionItem CoolDown;
        public static OptionItem Duration;
        public static OptionItem Count;
        static OptionItem AssingMadmate;
        public static Dictionary<byte, int> count;

        public static Dictionary<byte, float> TargetSpeeds;
        public static Dictionary<byte, bool> DragMode;


        public static void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.GhostRoles, CustomRoles.GhostDragger, new(1, 1, 1));
            Data = GhostRoleAssingData.Create(Id + 1, CustomRoles.GhostDragger, CustomRoleTypes.Crewmate);
            CoolDown = FloatOptionItem.Create(Id + 2, "Cooldown", new(0f, 180f, 0.5f), 25f, TabGroup.GhostRoles, false)
                .SetValueFormat(OptionFormat.Seconds).SetParent(CustomRoleSpawnChances[CustomRoles.GhostDragger]).SetParentRole(CustomRoles.GhostDragger);
            Duration = FloatOptionItem.Create(Id + 3, "GhostDraggerDuration", new(0f, 180f, 0.5f), 25f, TabGroup.GhostRoles, false)
                .SetValueFormat(OptionFormat.Seconds).SetParent(CustomRoleSpawnChances[CustomRoles.GhostDragger]).SetParentRole(CustomRoles.GhostDragger);
            Count = IntegerOptionItem.Create(Id + 4, "GhostDraggerCount", new(1, 50, 1), 1, TabGroup.GhostRoles, false)
                .SetValueFormat(OptionFormat.Times).SetParent(CustomRoleSpawnChances[CustomRoles.GhostDragger]).SetParentRole(CustomRoles.GhostDragger);
            AssingMadmate = BooleanOptionItem.Create(Id + 5, "AssgingMadmate", false, TabGroup.GhostRoles, false)
                .SetParent(CustomRoleSpawnChances[CustomRoles.GhostDragger]).SetParentRole(CustomRoles.GhostDragger);
        }
        public static void Init()
        {
            playerIdList = new();
            TargetSpeeds = new();
            DragMode = new();

            count = new Dictionary<byte, int>();
            CustomRoleManager.OnFixedUpdateOthers.Add(OnFixedUpdate);
        }
        public static void Add(byte playerId)
        {
            playerIdList.Add(playerId);
            count[playerId] = 0;
        }
        // ペンギン参考
        public static Dictionary<byte, PlayerControl> AbductVictim = new();
        public static Dictionary<byte, float> AbductTimer = new();
        public static float AbductTimerLimit => Duration.GetFloat();

        public static void UseAbility(PlayerControl pc, PlayerControl target)
        {
            if (pc.Is(CustomRoles.GhostDragger))
            {
                byte id = pc.PlayerId;

                if (pc == null || target == null) return;
                if (!playerIdList.Contains(pc.PlayerId)) return;

                if (!DragMode.ContainsKey(id)) DragMode.Add(id, false);
                // すでに拘束中なら解除
                if (DragMode[id])
                {
                    ClearDragState(id);
                    return;
                }
                if (!count.ContainsKey(id)) count.Add(id, 0);
                if (count[id] >= Count.GetInt()) return;

                Logger.Info($"ドラッグ開始: {target.name}", "GhostDragger");

                AbductVictim[id] = target;
                AbductTimer[id] = AbductTimerLimit;
                TargetSpeeds[target.PlayerId] = Main.AllPlayerSpeed[target.PlayerId];

                target.RpcChangeSpeed(Main.MinSpeed); // 拘束（動けないように）
                count[id]++;

                DragMode[id] = true;

                pc.Collider.offset = new Vector2(0f, -0.3636f);
                pc.MyPhysics = target.MyPhysics;
                pc.Collider.enabled = true;
                pc.Collider = target.Collider;
                pc.MarkDirtySettings();
                GameData.Instance.DirtyAllData();
            }
        }

        public static void OnFixedUpdate(PlayerControl player)
        {
            byte id = player.PlayerId;
            if ((!AbductVictim.TryGetValue(id, out var target) || target == null || !target.IsAlive()))
            {
                ClearDragState(id);
                return;
            }

            AbductTimer[id] -= Time.fixedDeltaTime;

            // 対象を引きずる
            if (!target.MyPhysics.Animations.IsPlayingAnyLadderAnimation())
            {
                target.RpcSnapToForced(player.GetPos());
            }

            // 時間切れで解放
            if (AbductTimer[id] <= 0f)
            {
                Logger.Info($"ドラッグ終了: {target.name}", "GhostDragger");
                ClearDragState(id);
            }
        }

        private static void ClearDragState(byte id)
        {
            if (!AbductVictim.TryGetValue(id, out var target)) return;

            if (target != null && TargetSpeeds.TryGetValue(target.PlayerId, out var speed))
            {
                target.RpcChangeSpeed(speed); // 元の速度に戻す
            }

            AbductVictim.Remove(id);
            AbductTimer.Remove(id);
            TargetSpeeds.Remove(target?.PlayerId ?? 255);

            DragMode[id] = false;

            var collider = id.GetPlayerControl().Collider;

            collider.offset = new Vector2(0f, 127f);
            id.GetPlayerControl().MarkDirtySettings();
            collider.enabled = true;
        }
    }
}*/