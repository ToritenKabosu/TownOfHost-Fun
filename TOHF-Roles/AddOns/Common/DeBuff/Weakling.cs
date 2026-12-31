using System.Collections.Generic;
using TownOfHost.Roles.Core;
using UnityEngine;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public class Weakling : IAddon
    {
        public int Id { get => 10001800; }
        public CustomRoles Role { get => CustomRoles.Weakling; }
        public AddonType Type { get => AddonType.Debuff; }
        public string RoleMark { get => "W"; }
        public string Command { get => "Weak"; }
        public List<byte> PlayerIdList { get; set; }
        private static IAddon Instance;

        public static Dictionary<byte, Vector2> PlayerPositions = new();
        public static Dictionary<byte, Vector2> PlayerNewPositions = new();

        public static OptionItem ProbabilityOfDeath;
        public static OptionItem ProcessingFrequency;
        static int frame; // longにするかも
        static int processing;

        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.Weakling);
            AddOnsAssignData.Create(Id + 10, CustomRoles.Weakling, true, true, true, true);
            ProbabilityOfDeath = IntegerOptionItem.Create(Id + 50, "ProbabilityOfDeath", new(0, 100, 1), 5, TabGroup.Addons, false).SetParent(CustomRoleSpawnChances[CustomRoles.Weakling]).SetParentRole(CustomRoles.Weakling).SetValueFormat(OptionFormat.Percent);
            ProcessingFrequency = IntegerOptionItem.Create(Id + 60, "ProcessingFrequency", new(0, 100, 5), 20, TabGroup.Addons, false).SetParent(CustomRoleSpawnChances[CustomRoles.Weakling]).SetParentRole(CustomRoles.Weakling).SetValueFormat(OptionFormat.Frame);
        }
        public void Init()
        {
            PlayerPositions = new();
            PlayerNewPositions = new();
            frame = 0;
            processing = ProcessingFrequency.GetInt();
            CustomRoleManager.OnFixedUpdateOthers.Add(OnFixedUpdate);
            Instance = this;
        }
        public void Add(byte playerId)
        {
            PlayerPositions[playerId] = playerId.GetPlayerControl().GetPos();
        }
        public static void OnFixedUpdate(PlayerControl player)
        {
            if (Instance?.PlayerIdList?.Contains(player.PlayerId) == false || !player.IsAlive() || !GameStates.IsInGame || GameStates.IsMeeting) return;
            if (!AmongUsClient.Instance.AmHost) return;
            frame++;
            if (frame % processing != 0) return; // 設定フレーム数ごとに行う
            if (frame == (int.MaxValue - 2)) frame = 0; // フレーム数が増えすぎたら0に
            PlayerNewPositions[player.PlayerId] = player.GetPos();
            if (GameStates.Intro) return; // イントロ中に死ぬなんて...()
            // ----------------------------------------------------- キル判定 -----------------------------------------------------
            if (PlayerPositions[player.PlayerId] == PlayerNewPositions[player.PlayerId]) { } // 同じ位置にいる(つまり動いていない)
            else // 違う位置にいる(つまり動いている)
            {
                if (UtilsF.JudgmentOfSuccess(ProbabilityOfDeath.GetFloat(), out int result)) // 成功(死亡)
                {
                    Logger.Info($"1d100<={ProbabilityOfDeath.GetInt()}(1D100<={ProbabilityOfDeath.GetInt()}) ＞ {result} ＞ 成功 ＞ 死亡(^-^)", "Weakling_OnFixedUpdate");
                    player.Suicide(player, CustomDeathReason.DeathDueToFractures);
                }
            }
            PlayerPositions[player.PlayerId] = player.GetPos();
        }
    }
}