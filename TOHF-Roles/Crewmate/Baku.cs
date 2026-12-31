// 考案: たかめさん
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using AmongUs.GameOptions;
using HarmonyLib;
using TownOfHost.Patches;
using TownOfHost.Roles.Core;
using UnityEngine;
using static TownOfHost.UtilsF;

namespace TownOfHost.Roles.Crewmate
{
    public sealed class Baku : RoleBase, IPet
    {
        public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Baku),
            player => new Baku(player),
            CustomRoles.Baku,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            10006100,
            SetupOptionItem,
            "bk",
            "#aea8ff",
            (10, 202),
            true,
            isTohfRole: true,
            Desc: GetDesc
        );

        private static string GetDesc()
        {
            var sb = new StringBuilder("BakuDesc".GetString());
            if (KillerKnowTargetPos.GetBool())
            {
                if (RevealKillBlockToKillerTeamPlayers.GetBool())
                    sb.AppendFormat("BakuRoot1", "BakuKiller".GetString());
                else
                    sb.AppendFormat("BakuRoot1", "BakuKillerTeamPlayer".GetString());
            }
            sb.Append("BakuPostfix".GetString());
            return sb.ToString();
        }

        public Baku(PlayerControl player)
        : base(
            RoleInfo,
            player
        )
        {
            cd = 255f;
            duration = 0f;
            count = (byte)Max.GetInt();
            countR = (byte)MaxR.GetInt();
            spawnedPos = Vector2.zero;
            waitingSpawnPos = false;
            lastCheckPos = Vector2.zero;
            if (ShowMarkKillers == null) ShowMarkKillers = new();
            ShowMarkKillers.Clear();
            CustomRoleManager.MarkOthers.Add(GetMarkOthers);

            Instances.Add(this);
        }

        public override void ChengeRoleAdd()
        {
            spawnedPos = Player.GetPos();
        }

        enum Op
        {
            BakuDuration,
            BakuRequiredTask,
            BakuRequiredTasksCount,
            BakuCanUseAbilityOnNonDefaultKills,
            BakuKillerKnowTargetPos,
            RevealKillBlockToKillerTeamPlayers,
            BakuKillerResetKillCD,
            BakuKillerCanKillOnlyTarget,
            BakuKillerSettingKillCD,
            BakuKillerKillCD,
            BakuTargetCantCallingMeeting
        }

        static OptionItem
            Cd,
            Duration,
            Max,
            MaxR,
            RequiredTask,
            RequiredTasksCount,
            CanUseAbilityOnNonDefaultKills,
            KillerKnowTargetPos,
            RevealKillBlockToKillerTeamPlayers,
            KillerResetKillCD,
            KillerCanKillOnlyTarget,
            KillerSettingKillCD,
            KillerKillCD,
            TargetCantCallingMeeting
            ;

        float cd;
        float duration;
        byte count;
        byte countR;
        Vector2 spawnedPos;
        // スポーン位置を実際に歩いた位置で記録するためのフラグと前回の位置
        bool waitingSpawnPos;
        Vector2 lastCheckPos;

        // キラー、ターゲット
        static Dictionary<byte, byte> ShowMarkKillers;
        static HashSet<Baku> Instances = new();

        private static void SetupOptionItem()
        {
            Cd = SkillCdOpt(RoleInfo, 10, GeneralOption.Cooldown, 20);
            Duration = DurationOpt(RoleInfo, 11, Op.BakuDuration, 10);
            Max = SkillMaximumCountsOpt_Game(RoleInfo, 12, 3);
            MaxR = SkillMaximumCountsOpt_Round(RoleInfo, 13, 1);
            RequiredTask = BoolOpt(RoleInfo, 14, Op.BakuRequiredTask, true);
            RequiredTasksCount = IntegerOptionItem.Create(RoleInfo, 15, Op.BakuRequiredTasksCount, new(1, 99, 1), 5, false, parent: RequiredTask);
            CanUseAbilityOnNonDefaultKills = BoolOpt(RoleInfo, 16, Op.BakuCanUseAbilityOnNonDefaultKills, false);
            KillerKnowTargetPos = BoolOpt(RoleInfo, 17, Op.BakuKillerKnowTargetPos, false);
            RevealKillBlockToKillerTeamPlayers = BoolOpt(RoleInfo, 18, Op.RevealKillBlockToKillerTeamPlayers, false, KillerKnowTargetPos);
            KillerResetKillCD = BoolOpt(RoleInfo, 19, Op.BakuKillerResetKillCD, true);
            KillerCanKillOnlyTarget = BoolOpt(RoleInfo, 20, Op.BakuKillerCanKillOnlyTarget, false, KillerResetKillCD);
            KillerSettingKillCD = BoolOpt(RoleInfo, 21, Op.BakuKillerSettingKillCD, false, KillerResetKillCD);
            KillerKillCD = SkillCdOpt(RoleInfo, 22, Op.BakuKillerKillCD, 30, KillerSettingKillCD);
            TargetCantCallingMeeting = BoolOpt(RoleInfo, 23, Op.BakuTargetCantCallingMeeting, true);
        }

        public override void OnDestroy()
        {
            CustomRoleManager.MarkOthers.Remove(GetMarkOthers);
            Instances.Remove(this);
        }
        public override void AfterMeetingTasks()
        {
            countR = (byte)MaxR.GetInt();
        }

        // クールダウン管理
        public override void StartGameTasks()
        {
            cd = Cd.GetFloat();
            duration = 0f;
        }
        public override void OnSpawn(bool initialState)
        {
            cd = Cd.GetFloat();
            duration = 0f;
            // OnSpawnはSnapToが反映される前に呼ばれるので、ここでは位置を取らない。
            // 実際に歩いて移動した位置をOnFixedUpdateで記録する。
            waitingSpawnPos = true;
            lastCheckPos = Player.GetPos();
        }
        public override void OnFixedUpdate(PlayerControl player)
        {
            // スポーン後の最初の歩行位置を記録
            if (waitingSpawnPos)
            {
                var nowPos = player.GetPos();
                var distance = Vector2.Distance(lastCheckPos, nowPos);
                lastCheckPos = nowPos;
                // 歩行以外(テレポート・ベント・梯子・昇降機など)は除外
                bool isWalking = distance > 0f && distance <= 5f
                    && player.IsAlive() && player.CanMove
                    && !player.inVent && !player.MyPhysics.Animations.IsPlayingEnterVentAnimation()
                    && !player.MyPhysics.Animations.IsPlayingAnyLadderAnimation()
                    && !player.inMovingPlat && !player.UseMovingPlatform()
                    && !PlayerControlRpcUseZiplinePatch.IsUsingZipline(player);
                if (isWalking && Physics2D.OverlapCircle(nowPos, 0.18f, Constants.ShipAndAllObjectsMask) == null)
                {
                    spawnedPos = nowPos;
                    waitingSpawnPos = false;
                    LogInfo($"スポーン位置を記録: ({nowPos.x}, {nowPos.y})");
                }
            }

            if (cd != 0f)
                cd -= Time.fixedDeltaTime;
            if (cd < 0f)
                cd = 0f;

            if (duration != 0f)
                duration -= Time.fixedDeltaTime;
            if (duration < 0f)
                duration = 0f;

            foreach (var pc in PlayerCatch.AllDeadPlayerControls)
            {
                if (ShowMarkKillers.ContainsValue(pc.PlayerId))
                {
                    ShowMarkKillers.Remove(ShowMarkKillers.First(sm => sm.Value == pc.PlayerId).Key);
                }
            }
        }

        // アビリティ使用
        public void OnPetButton(PlayerControl pc)
        {
            if (cd > 0f) return;
            if (count == 0 || countR == 0) return;
            if (RequiredTask.GetBool() && !MyTaskState.HasCompletedEnoughCountOfTasks(RequiredTasksCount.GetInt())) return;
            count--;
            countR--;
            cd = Cd.GetFloat();
            duration = Duration.GetFloat();
            LogInfo("アビリティ使用開始");
        }

        // falseでキャンセル
        public static bool OnCheckMurderAsOthers(MurderInfo info)
        {
            int num = 0;
            try
            {
                num = 1;
                var (killer, target) = info.AttemptTuple;
                // CanKillOnlyTargetが有効の時
                if (KillerCanKillOnlyTarget.GetBool() && ShowMarkKillers?.ContainsKey(killer.PlayerId) == true && ShowMarkKillers?.ContainsValue(target.PlayerId) == false) return false;
                num = 2;
                if (!target.CheckDeathReason(CustomDeathReason.Kill) && !CanUseAbilityOnNonDefaultKills.GetBool()) return true;
                // 排他死因に該当するかどうか
                if (target.GetCustomDeathReason() is
                    CustomDeathReason.Suicide or
                    CustomDeathReason.Baku or
                    CustomDeathReason.Scapegoat or
                    CustomDeathReason.Finale or
                    CustomDeathReason.DeathDueToFractures or
                    CustomDeathReason.FollowingSuicide
                    ) return true;
                num = 3;
                // アビリティ使用中のバク一覧を取得して、
                // 居なければreturn、
                // 2人以上いればRandom
                // ただしRandom時にもアビリティ使用解除は行われる
                var bakus = Instances?.Where(instance => instance.duration > 0f && instance.Player.PlayerId != target.PlayerId);
                if (bakus == null) return true;
                if (bakus.Count() <= 0) return true;
                num = 4;
                Baku baku = null;
                if (bakus.Count() >= 2)
                    baku = bakus.ToArray()[IRandom.Instance.Next(bakus.Count())];
                else
                    baku = bakus.First();
                num = 5;
                // アビリティ使用状況リセット
                bakus.Do(bk => bk.duration = 0f);
                num = 6;
                // キル
                var pc = baku.Player;
                pc.SetRealKiller(killer);
                pc.RpcExileV2();
                pc.SetDeathReason(CustomDeathReason.Baku);
                num = 7;
                // 位置をまだ記録できていない場合はバクの現在位置を使う
                var tpPos = baku.waitingSpawnPos ? baku.Player.GetPos() : baku.spawnedPos;
                target.RpcSnapToForced(tpPos, Hazel.SendOption.Reliable); // スポーン位置にテレポ
                if (KillerKnowTargetPos.GetBool())
                {
                    num = 8;
                    // マーク処理もOthers使ってこっちで実装する
                    TargetArrow.Add(killer.PlayerId, target.PlayerId);
                    ShowMarkKillers[killer.PlayerId] = target.PlayerId;
                    if (RevealKillBlockToKillerTeamPlayers.GetBool()) // 同チームにキルの身代わりが分かるか
                    {
                        num = 9;
                        foreach (var killerTeamPlayer in PlayerCatch.AllAlivePlayerControls
                            .Where(pc => pc.PlayerId != killer.PlayerId && (int)pc.GetCustomRole().GetCustomRoleTypes() == (int)killer.GetCustomRole().GetCustomRoleTypes())) // 同チームプレイヤー
                        {
                            TargetArrow.Add(killerTeamPlayer.PlayerId, target.PlayerId);
                        }
                    }
                    num = 10;
                    UtilsNotifyRoles.NotifyRoles(); // 表示更新
                }
                num = 11;
                // キルクリセット
                if (KillerResetKillCD.GetBool())
                    killer.SetKillCooldown(KillerSettingKillCD.GetBool() ? KillerKillCD.GetFloat() : Main.AllPlayerKillCooldown[killer.PlayerId], force: true);
                num = 12;
                UtilsGameLog.AddGameLog("Baku", string.Format("GameLog.BakuScapegoat".GetString(), Utils.GetPlayerColor(pc), Utils.GetPlayerColor(info.AttemptTarget)));
                num = 13;
                Achievements.RpcCompleteAchievement(baku.Player.PlayerId, 1, achievements[0]);
                if (target.GetCustomRole().IsImpostorTeam())
                    Achievements.RpcCompleteAchievement(baku.Player.PlayerId, 1, achievements[1]);
                return false;
            }
            catch (NullReferenceException)
            {
                Logger.Info($"OnCheckMurderOthers処理中にNULL例外発生 num: {num}", "Baku");
                return true;
            }
            catch (Exception ex)
            {
                Logger.Info($"OnCheckMurderOthers処理中に{ex.GetType().Name}発生 num: {num}", "Baku");
                return true;
            }
        }

        // マーク管理
        public string GetMarkOthers(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
        {
            seen ??= seer;
            if (ShowMarkKillers.ContainsKey(seer.PlayerId) && ShowMarkKillers.ContainsValue(seen.PlayerId))
                return $"<color={RoleInfo.RoleColorCode}>" + GetArrow.GetArrows(seer, seen.GetPos()) + "</color>";

            return "";
        }
        public override string GetProgressText(bool comms = false, bool GameLog = false)
            => $"<color={StringHelper.ColorCode(count != 0 && countR != 0 ? Color.cyan : Color.grey)}>({count})</color><color=#ffffff>{(count != 0 && countR != 0 && duration == 0f ? $"<color=#ffffff>{{{Mathf.Floor(cd)}}}</color>" : (duration != 0f ? $"{{{Mathf.Floor(duration)}}}" : ""))}</color>";

        // TargetCantCallingMeeting
        public override bool CancelReportDeadBody(PlayerControl reporter, NetworkedPlayerInfo target, ref DontReportreson reason)
            => TargetCantCallingMeeting.GetBool() && ShowMarkKillers.ContainsValue(reporter.PlayerId);

        public override void OnExileWrapUp(NetInfo exiled, ref bool DecidedWinner)
        {
            if (exiled == null) return;
            if (ShowMarkKillers.ContainsKey(exiled.PlayerId))
                Achievements.RpcCompleteAchievement(exiled.PlayerId, 1, achievements[2]);
        }

        public static Dictionary<int, Achievement> achievements = new();
        [Attributes.DelayPluginModuleInitializer]
        public static void Load()
        {
            var a1 = new Achievement(RoleInfo, 0, 0, 0, Difficulty.Bronze);
            var a2 = new Achievement(RoleInfo, 1, 0, 0, Difficulty.Bronze);
            var a3 = new Achievement(RoleInfo, 2, 0, 0, Difficulty.Silver);
            achievements.Add(0, a1);
            achievements.Add(1, a2);
            achievements.Add(2, a3);
        }
    }
}
