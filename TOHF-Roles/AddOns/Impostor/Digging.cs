using System.Collections.Generic;
using TownOfHost.Roles.Core;
using UnityEngine;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public class Digging : IAddon
    {
        public int Id { get => 10001900; }

        public CustomRoles Role { get => CustomRoles.Digging; }
        public AddonType Type { get => AddonType.Buff; }
        public string RoleMark { get => "ð"; }
        public string Command { get => "Dig"; }
        public List<byte> PlayerIdList { get; set; }
        private static IAddon Instance;

        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.Digging, new(1, 3, 1));
            AddOnsAssignData.Create(Id + 10, CustomRoles.Digging, false, false, true, false);
        }

        public void Init()
        {
            Instance = this;
        }

        public static bool OnEnterVent(PlayerPhysics physics, int ventId)
        {
            PlayerControl Player = physics.myPlayer;
            if (!Instance.PlayerIdList.Contains(Player.PlayerId)) return true;
            _ = new LateTask(() =>
            {
                // モグラから
                int chance = IRandom.Instance.Next(0, ShipStatus.Instance.AllVents.Count);
                Player.RpcSnapToForced((Vector2)ShipStatus.Instance.AllVents[chance].transform.position + SharedVector.ventExitOffset);
                if (Patches.ISystemType.VentilationSystemUpdateSystemPatch.NowVentId.ContainsKey(Player.PlayerId))
                {
                    Patches.ISystemType.VentilationSystemUpdateSystemPatch.NowVentId[Player.PlayerId] = (byte)ShipStatus.Instance.AllVents[chance].Id;
                }
            }, 0.7f, "Digging TP");
            return true;
        }
    }
}
