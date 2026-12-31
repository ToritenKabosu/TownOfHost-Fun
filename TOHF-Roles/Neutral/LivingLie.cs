/*
using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Epic.OnlineServices.Presence;
using Hazel;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using TownOfHost.Roles.Neutral;
using UnityEngine;
using static UnityEngine.GraphicsBuffer;

namespace TownOfHost.Roles.Impostor
{
    public sealed class LivingLie : RoleBase, ILNKiller, IUsePhantomButton
    {
        public static readonly SimpleRoleInfo RoleInfo =
            SimpleRoleInfo.Create(
                typeof(LivingLie),
                player => new LivingLie(player),
                CustomRoles.LivingLie,
                () => RoleTypes.Phantom,
                CustomRoleTypes.Neutral,
                10001000,
                SetupOptionItem,
                "ll",
                "#960cf2",
                true,
                introSound: () => GetIntroSound(RoleTypes.Shapeshifter)
            );

        public LivingLie(PlayerControl player)
        : base(
            RoleInfo,
            player
        )
        {
            OneGameSkillCount = 0;
            OneRoundSkillCount = 0;
            TargetsPlayerId.Clear();
        }

        enum Opts
        {
            LivingLieAblityCD
        }

        static OptionItem OneGameMaximumSkillUsages;
        static OptionItem OneRoundMaximumSkillUsages;
        static OptionItem CanSabotage;
        static OptionItem AblityCD;

        static byte OneGameSkillCount; // 1ゲームのスキル使用回数
        static byte OneRoundSkillCount; // 1ラウンドのスキル使用回数
        static List<byte> TargetsPlayerId = []; // 対象のプレイヤーIDリスト

        private static void SetupOptionItem()
        {
            OneGameMaximumSkillUsages = TohfSystems.SkillMaximumCountsOpt_Game(RoleInfo, 10);
                .SetValueFormat(OptionFormat.Times);

            OneRoundMaximumSkillUsages = IntegerOptionItem.Create(RoleInfo, 11, TohfSystems.TohfOpts.OneRoundMaximumSkillUsages, new(1, 20, 1), 1, false)
                .SetValueFormat(OptionFormat.Times);

            CanSabotage = BooleanOptionItem.Create(RoleInfo, 12, GeneralOption.CanUseSabotage, false, false);

            AblityCD = FloatOptionItem.Create(RoleInfo, 13, Opts.LivingLieAblityCD, new(0f, 60f, 5f), 45f, false)
                .SetValueFormat(OptionFormat.Seconds);
        }

        public override void ApplyGameOptions(IGameOptions opt)
        {
            AURoleOptions.PhantomCooldown = AblityCD.GetFloat();
        }

        public bool CanUseSabotageButton() => CanSabotage.GetBool();

        public float CalculateKillCooldown() => AblityCD.GetFloat();

        public void OnClick(ref bool resetkillcooldown, ref bool? fall)
        {
            var KillTarget = Player.GetKillTarget(false);
            if (KillTarget is null || Player.killtarget().PlayerId == Player.PlayerId) return;
            if (OneGameSkillCount == OneGameMaximumSkillUsages.GetInt() || OneRoundSkillCount == OneRoundMaximumSkillUsages.GetInt()) return;

            TargetsPlayerId.Add(KillTarget.PlayerId);
            OneGameSkillCount++;
            OneRoundSkillCount++;
            // キル
            var position = KillTarget.transform.position;
            KillTarget.RpcSnapToForced(SharedVector.offMap_);
            KillTarget.RpcMurderPlayer(KillTarget, true);
            _ = new LateTask(() => KillTarget.RpcSnapToForced(position), 0.5f);
            Player.RpcProtectedMurderPlayer(Player); // クールダウンリセット(ガード表示)
        }

        public override void AfterMeetingTasks()
        {
            OneRoundSkillCount = 0;
        }
    }
}
*/