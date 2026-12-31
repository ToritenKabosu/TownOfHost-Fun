using System;
using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using HarmonyLib;
using Hazel;
using Il2CppSystem.Text;
using TownOfHost.Modules;
using TownOfHost.Roles.AddOns.Common;
using TownOfHost.Roles.AddOns.Impostor;
using TownOfHost.Roles.AddOns.Neutral;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using TownOfHost.Roles.Crewmate;
using TownOfHost.Roles.Ghost;
using TownOfHost.Roles.Impostor;
using TownOfHost.Roles.Madmate;
using TownOfHost.Roles.Neutral;
using TownOfHost.Roles.Vanilla;
using UnityEngine;

namespace TownOfHost.Roles.Core;

public static class CustomRoleManager
{
    public static Type[] AllRolesClassType;
    public static Dictionary<CustomRoles, SimpleRoleInfo> AllRolesInfo = new(CustomRolesHelper.AllRoles.Length);
    public static Dictionary<byte, RoleBase> AllActiveRoles = new(15);

    public static SimpleRoleInfo GetRoleInfo(this CustomRoles role) => AllRolesInfo.ContainsKey(role) ? AllRolesInfo[role] : null;
    public static RoleBase GetRoleClass(this PlayerControl player) => player is null ? null : GetByPlayerId(player.PlayerId);
    public static RoleBase GetByPlayerId(byte playerId) => AllActiveRoles.TryGetValue(playerId, out var roleBase) ? roleBase : null;
    public static void Do<T>(this List<T> list, Action<T> action) => list.ToArray().Do(action);
    public static Dictionary<int, CustomRoles> CustomRoleIds = new();
    public static List<CustomRoles> SortCustomRoles = new();
    // == CheckMurder関連処理 ==
    public static Dictionary<byte, MurderInfo> CheckMurderInfos = new();

    /// <summary>
    /// </summary>
    /// <param name="attemptKiller">実際にキルを行ったプレイヤー 不変</param>
    /// <param name="attemptTarget">>Killerが実際にキルを行おうとしたプレイヤー 不変</param>
    public static bool OnCheckMurder(PlayerControl attemptKiller, PlayerControl attemptTarget)
    {
        if (attemptKiller.Is(CustomRoles.Powerful)
        || (attemptKiller.Is(CustomRoles.LastImpostor) && LastImpostor.GivePowerful.GetBool())
        || (attemptKiller.Is(CustomRoles.LastNeutral) && LastNeutral.GivePowerful.GetBool()))
        {
            return OnCheckMurder(attemptKiller, attemptTarget, attemptKiller, attemptTarget, Killpower: 2);
        }
        return OnCheckMurder(attemptKiller, attemptTarget, attemptKiller, attemptTarget);
    }
    /// <param name="attemptKiller">実際にキルを行ったプレイヤー 不変</param>
    /// <param name="attemptTarget">Killerが実際にキルを行おうとしたプレイヤー 不変</param>
    /// <param name="appearanceKiller">見た目上でキルを行うプレイヤー 可変</param>
    /// <param name="appearanceTarget">見た目上でキルされるプレイヤー 可変</param>
    /// <param name="force">RoleClassのCheckMurder/Guardのチェックをスルーしてキルを行うか</param>
    /// <param name="RoleAbility">キル後のMurderPlayerの処理を行うか</param>
    /// <param name="Killpower">キルの強さ</param>
    /// <param name="deathReason">死因</param>
    public static bool OnCheckMurder(PlayerControl attemptKiller, PlayerControl attemptTarget, PlayerControl appearanceKiller, PlayerControl appearanceTarget, bool? force = false, bool? DontRoleAbility = false, int Killpower = 1,
    CustomDeathReason deathReason = CustomDeathReason.Kill)
    {
        Logger.Info($"Attempt  :{attemptKiller.GetNameWithRole().RemoveHtmlTags()} => {attemptTarget.GetNameWithRole().RemoveHtmlTags()}", "CheckMurder");
        if (appearanceKiller != attemptKiller || appearanceTarget != attemptTarget)
            Logger.Info($"Apperance:{appearanceKiller.GetNameWithRole().RemoveHtmlTags()} => {appearanceTarget.GetNameWithRole().RemoveHtmlTags()}", "CheckMurder");

        var info = new MurderInfo(attemptKiller, attemptTarget, appearanceKiller, appearanceTarget, DontRoleAbility, Killpower, 0, deathReason);

        appearanceKiller.ResetKillCooldown();

        if (UtilsF.transplent) return false;

        // 無効なキルをブロックする処理 必ず最初に実行する
        if (!CheckMurderPatch.CheckForInvalidMurdering(info, force == true))
        {
            return false;
        }

        var killerRole = attemptKiller.GetRoleClass();
        var targetRole = attemptTarget.GetRoleClass();
        int GuardreasonNumber = -1;

        // キラーがキル能力持ちなら
        if (killerRole is IKiller killer)
        {
            if (killer.IsKiller)
            {
                if (killerRole is EarnestWolf earnestWolf)//最優先
                {
                    if (Amnesia.CheckAbility(attemptKiller))
                        if (earnestWolf.OnCheckMurderAsEarnestWolf(info))
                            return true;
                }

                PC madspacegoater;
                if (attemptTarget.GetCustomRole().IsImpostor() &&
                    (madspacegoater = PlayerCatch.AllAlivePlayerControls.FirstOrDefault(p => p.Is(CustomRoles.MadScapegoater))) != null)
                {
                    if (madspacegoater.GetRoleClass() is MadScapegoater scape)
                    {
                        scape.OnCheckMurder(info);
                        return false;
                    }
                }

                if (attemptKiller.Is(CustomRoles.Failure) && // フェイラー用
                        attemptKiller.PlayerId != attemptTarget.PlayerId && // 自殺ではない
                        UtilsF.JudgmentOfSuccess(Failure.ProbabilityOfFailure.GetFloat(), out int r) // キルチェックで成功
                        )
                {
                    Logger.Info($"{attemptKiller.GetRealName()}がフェイラーでキルに失敗(確率チェックに成功)しました。キルを失敗で終了します。(成功確率:{Failure.ProbabilityOfFailure.GetInt()}% 結果:{r})", "CustomRoleManager_OnCheckMurder");
                    attemptKiller.RpcProtectedMurderPlayer(); // キルクをリセット
                    return false;
                }

                if (attemptKiller.Is(CustomRoles.Delay)) // ディレイ用
                {
                    if (!Delay.KillWaitPlayersData.ContainsKey(attemptKiller.PlayerId)) // 「既にキル待ちプレイヤーに登録」されていない
                    {
                        if (!attemptTarget.Is(CustomRoles.Bait)) // ベイトではない
                        {
                            var delay = Delay.delayTime;

                            if (attemptKiller.Is(CustomRoles.Vampire))
                            {
                                delay += Vampire.OptionKillDelay.GetFloat();
                            }

                            Delay.KillWaitPlayersData[attemptKiller.PlayerId] = (attemptTarget.PlayerId, delay);
                            Delay.KillCDs[attemptKiller.PlayerId] = Main.AllPlayerKillCooldown[attemptKiller.PlayerId];
                            attemptKiller.SetKillCooldown(Delay.delayTime + 1f);
                            attemptKiller.RpcProtectedMurderPlayer();
                            Logger.Info($"{attemptKiller.GetRealName()}がDelayだったのでDictに追加したよ!", "CustomRoleManager_OnCheckMurder");
                            return false;
                        }
                        else attemptTarget.SetDeathReason(CustomDeathReason.DelayKill);

                    }
                    else
                    {
                        info.isDelayKill = true;
                    }
                }

                if (targetRole != null && info.DontRoleAbility is not true)
                {
                    if (Amnesia.CheckAbility(attemptTarget))
                    {
                        if (!targetRole.OnCheckMurderAsTarget(info))
                        {
                            killer.OnCheckMurderDontKill(info);
                            CheckMurderPatch.TimeSinceLastKill[attemptKiller.PlayerId] = 0f;//タゲ側でガードされるときってキルガードだけのはずだから。
                            return false;
                        }
                    }
                }

                if (AsistingAngel.Guard)
                {
                    if (attemptTarget == AsistingAngel.Asist)
                    {
                        GuardreasonNumber = 2;
                        info.GuardPower = 1;
                        Achievements.RpcCompleteAchievement(AsistingAngel.AsistingAngelId, 0, AsistingAngel.achievements[0]);
                    }
                }
                //守護天使ちゃんの天使チェック
                if (GuardianAngel.GuardianAngelGuarding.ContainsKey(attemptTarget.PlayerId))
                {
                    GuardreasonNumber = 1;
                    info.GuardPower = 1;
                }
                //アブソーブチェック
                if (info.KillPower > info.GuardPower && Absorb.IsActive())
                {
                    if (Absorb.AbsorbGuard.TryGetValue(attemptTarget.PlayerId, out var count))
                    {
                        if (count > 0)
                        {
                            GuardreasonNumber = 4;
                            info.GuardPower = 1;
                        }
                    }
                }
                //属性ガードのチェック
                if (info.KillPower > info.GuardPower)//消費する必要がある
                {
                    var state = attemptTarget.GetPlayerState();
                    var CanuseGuards = state.HaveGuard.Where(data => data.Value > 0).Where(data => info.KillPower <= data.Key);

                    if (CanuseGuards.Count() > 0)//今ここで使えるガードがある場合
                    {
                        info.GuardPower = CanuseGuards.First().Key;
                        GuardreasonNumber = 0;
                    }
                }
                if (info.AttemptKiller.Is(CustomRoles.Faction) && info.AttemptTarget.Is(CustomRoles.Faction) && deathReason is CustomDeathReason.Kill && Faction.CantKillFaction.GetBool())
                {
                    info.CanKill = false;
                }
                OneWolf.OnCheckMurder(info);
            }

            // キラーのキルチェック処理実行
            //ダブルトリガー無効なら通常処理
            if (!DoubleTrigger.OnCheckMurderAsKiller(info) && force is false)//特殊強制キルの場合は処理しない
            {
                killer.OnCheckMurderAsKiller(info);
            }

            /* キル可能かのチェック */
            if (info.KillPower <= info.GuardPower && killer.IsKiller)
            {
                info.IsGuard = true;
                info.CanKill = false;
                if (GuardreasonNumber is -1) GuardreasonNumber = 3;
            }

            if (info.IsGuard && killer.IsKiller)
            {
                switch (GuardreasonNumber)
                {
                    case 0: //AddonGuard
                        var state = attemptTarget.GetPlayerState();
                        var CanuseGuards = state.HaveGuard.Where(data => data.Value > 0).Where(data => info.KillPower <= data.Key);

                        if (CanuseGuards.Count() > 0)//今ここで使えるガードがある場合
                        {
                            state.HaveGuard[CanuseGuards.First().Key] += -1;
                        }
                        var HaveGuardCount = 0;
                        state.HaveGuard.Do(data =>
                        {
                            HaveGuardCount += data.Value;
                        });

                        UtilsGameLog.AddGameLog($"Guard", UtilsName.GetPlayerColor(attemptTarget) + ":  " + string.Format(Translator.GetString("GuardMaster.Guard"), UtilsName.GetPlayerColor(attemptKiller, true)));
                        Logger.Info($"{attemptTarget.GetNameWithRole().RemoveHtmlTags()} ガード残り : {HaveGuardCount}", "Guarding");
                        break;
                    case 1: //Guardianangel
                            //死んでる人にはパリーン見せる
                        var owner = GuardianAngel.GuardianAngelGuarding[attemptTarget.PlayerId].owner;
                        PlayerCatch.AllPlayerControls.Where(pc => pc is not null && !pc.IsAlive())
                            .Do(pc =>
                            {
                                attemptKiller.RpcProtectedMurderPlayer(pc, attemptTarget);
                                if (pc.PlayerId == owner) pc.RpcProtectedMurderPlayer();
                            });
                        GuardianAngel.MeetingNotify |= true;
                        UtilsGameLog.AddGameLog($"GuardianAngel", UtilsName.GetPlayerColor(attemptTarget) + ":  " + string.Format(Translator.GetString("GuardMaster.Guard"), UtilsName.GetPlayerColor(attemptKiller, true)
                            + $"({UtilsName.GetPlayerColor(owner)}"));
                        Logger.Info($"{attemptKiller.GetNameWithRole().RemoveHtmlTags()} => {attemptTarget.GetNameWithRole().RemoveHtmlTags()}守護天使ちゃんのガード!", "GuardianAngel");
                        if (GuardianAngel.GuardianAngelGuarding.ContainsKey(attemptTarget.PlayerId))
                            GuardianAngel.GuardianAngelGuarding[attemptTarget.PlayerId] = (999f, owner);
                        break;
                    case 2://AsistingAngel
                        UtilsGameLog.AddGameLog($"AsistingAngel", UtilsName.GetPlayerColor(PlayerCatch.AllPlayerControls.FirstOrDefault(x => x.Is(CustomRoles.AsistingAngel)))
                        + ":  " + string.Format(Translator.GetString("GuardMaster.Guard"), UtilsName.GetPlayerColor(attemptKiller, true)));
                        break;
                    case 3://Role
                        break;
                    case 4:
                        Logger.Info($"AbsorbGuard : {--Absorb.AbsorbGuard[attemptTarget.PlayerId]}", "Absorb");
                        UtilsGameLog.AddGameLog($"Guard", UtilsName.GetPlayerColor(attemptTarget) + ":  " + string.Format(Translator.GetString("GuardMaster.Guard"), UtilsName.GetPlayerColor(attemptKiller, true)));
                        break;
                    default:
                        break;
                }
                attemptKiller.RpcProtectedMurderPlayer(attemptTarget);
                CheckMurderPatch.TimeSinceLastKill[attemptKiller.PlayerId] = 0f;
                UtilsNotifyRoles.NotifyRoles();
                killer.OnCheckMurderDontKill(info);
                return false;
            }
        }

        //キル可能だった場合のみMurderPlayerに進む
        if (info.CanKill && info.DoKill)//ノイメ対応
        {
            if ((appearanceKiller.GetCustomRole() is CustomRoles.Viper || (appearanceKiller.GetRoleClass()?.HaveAddRole() is CustomRoles.Viper)) && !info.IsFakeSuicide && !info.IsSuicide)//DesyncImp役職だと死体が溶けないので一瞬だけViperにする。
            {
                if (AmongUsClient.Instance.AmHost)
                    foreach (var pc in PlayerCatch.AllPlayerControls)
                    {
                        appearanceKiller.RpcSetRoleDesync(RoleTypes.Viper, pc.GetClientId());
                    }
                Achievements.RpcCompleteAchievement(appearanceKiller.PlayerId, 1, Viper.achievements[0]);
            }
            if (info.DontRoleAbility is false)
            {
                if (appearanceTarget.GetCustomRole().GetRoleInfo()?.BaseRoleType.Invoke() == RoleTypes.Noisemaker)
                {
                    Achievements.RpcCompleteAchievement(appearanceTarget.PlayerId, 0, Noisemaker.achievements[0]);
                    if (AmongUsClient.Instance.AmHost)
                        foreach (var pc in PlayerCatch.AllPlayerControls)
                        {
                            if (pc == PlayerControl.LocalPlayer)
                                appearanceTarget.StartCoroutine(appearanceTarget.CoSetRole(RoleTypes.Noisemaker, true));
                            else
                                appearanceTarget.RpcSetRoleDesync(RoleTypes.Noisemaker, pc.GetClientId());
                        }
                }
            }
            if (GhostNoiseSender.Nois.ContainsValue(appearanceTarget.PlayerId))
            {
                if (AmongUsClient.Instance.AmHost)
                {
                    foreach (var gn in GhostNoiseSender.Nois.Where(n => n.Value == appearanceTarget.PlayerId))
                    {
                        Achievements.RpcCompleteAchievement(gn.Key, 0, GhostNoiseSender.achievements[0]);
                    }
                    foreach (var pc in PlayerCatch.AllPlayerControls)
                    {
                        if (pc == PlayerControl.LocalPlayer)
                            appearanceTarget.StartCoroutine(appearanceTarget.CoSetRole(RoleTypes.Noisemaker, true));
                        else
                            appearanceTarget.RpcSetRoleDesync(RoleTypes.Noisemaker, pc.GetClientId());
                        appearanceTarget.SyncSettings();
                    }
                }
            }

            if (info.DontRoleAbility is false)
            {
                Psychic.CanAbility(appearanceTarget);
                Signal.UseAbility(info);
                if (!Baku.OnCheckMurderAsOthers(info)) return false;
            }

            //MurderPlayer用にinfoを保存
            CheckMurderInfos[appearanceKiller.PlayerId] = info;
            (appearanceKiller.Is(CustomRoles.Delay) ? appearanceTarget : appearanceKiller)
                .RpcMurderPlayer(appearanceTarget);

            if (info.AppearanceKiller.GetCustomRole() is CustomRoles.Viper)
            {
                foreach (var pc in PlayerCatch.AllPlayerControls)
                {
                    if (pc.IsModClient()) continue;
                    if (pc.PlayerId == info.AppearanceKiller.PlayerId || (pc.GetCustomRole().IsImpostor() && !pc.Is(CustomRoles.OneWolf) && !pc.Is(CustomRoles.BetrayalAddon)) || pc.GetCustomRole() is CustomRoles.Egoist) continue;
                    _ = new LateTask(() => info.AppearanceKiller.RpcSetRoleDesync(RoleTypes.Crewmate, pc.GetClientId()), 0.5f, "SetCrew", true); ;
                }
            }
            return true;
        }
        else
        {
            if (!info.CanKill) Logger.Info($"{appearanceTarget.GetNameWithRole().RemoveHtmlTags()}をキル出来ない。", "CheckMurder");
            if (!info.DoKill) Logger.Info($"{appearanceKiller.GetNameWithRole().RemoveHtmlTags()}はキルしない。", "CheckMurder");
            return false;
        }
    }
    /// <summary>
    /// MurderPlayer実行後の各役職処理
    /// </summary>
    /// <param name="appearanceKiller">見た目上でキルを行うプレイヤー 可変</param>
    /// <param name="appearanceTarget">見た目上でキルされるプレイヤー 可変</param>
    public static void OnMurderPlayer(PlayerControl appearanceKiller, PlayerControl appearanceTarget)
    {
        if (!AmongUsClient.Instance.AmHost) return;

        //MurderInfoの取得
        if (CheckMurderInfos.TryGetValue(appearanceKiller.PlayerId, out var info))
        {
            //参照出来たら削除
            CheckMurderInfos.Remove(appearanceKiller.PlayerId);
        }
        else
        {
            //CheckMurderを経由していない場合はappearanceで処理
            info = new MurderInfo(appearanceKiller, appearanceTarget, appearanceKiller, appearanceTarget);
        }
        var killerstate = appearanceKiller.GetPlayerState();
        killerstate.LastKillPosition = info.killerpos;
        killerstate.Killcount++;

        (var attemptKiller, var attemptTarget) = info.AttemptTuple;

        var roleability = info.DontRoleAbility;

        Logger.Info($"Real Killer={attemptKiller.GetNameWithRole().RemoveHtmlTags()}", "MurderPlayer");

        //キラーの処理
        var killerrole = attemptKiller.GetRoleClass();
        if (roleability is false or null)
        {
            if (Amnesia.CheckAbility(attemptKiller))
                (killerrole as IKiller)?.OnMurderPlayerAsKiller(info);
        }

        //ターゲットの処理
        var targetRole = attemptTarget.GetRoleClass();

        if (roleability is false)
        {
            if (Amnesia.CheckAbility(attemptKiller))
                if (targetRole != null)
                    targetRole.OnMurderPlayerAsTarget(info);
        }

        //その他視点の処理があれば実行
        foreach (var onMurderPlayer in OnMurderPlayerOthers.ToArray())
        {
            try
            {
                onMurderPlayer(info);
            }
            catch (Exception ex)
            {
                Logger.Exception(ex, "CustomRoleManager.OnMurderPlayerOthers");
            }
        }

        DesPair.CheckAndRealized();
        Spark.OnMurderPlayerOthers(info);

        //サブロール処理ができるまではラバーズをここで処理
        foreach (var data in ColorLovers.Alldatas.Values)
        {
            data.LoversSuicide(attemptTarget.PlayerId);
        }
        Lovers.MadonnLoversSuicide(attemptTarget.PlayerId);
        Lovers.OneLoveSuicide(attemptTarget.PlayerId);
        AkujoHonmei.AkujoLoversSuicide(attemptTarget.PlayerId);
        OneWolf.OnMurderPlayer(info);

        //以降共通処理
        var targetState = PlayerState.GetByPlayerId(attemptTarget.PlayerId);
        if (targetState.DeathReason == CustomDeathReason.etc)
        {
            //死因が設定されていない場合は死亡判定
            targetState.DeathReason = info?.DeathReason ?? CustomDeathReason.Kill;
        }
        //あっ!死ぬ前にどこにいたかだけ教えてね!

        var roomName = attemptTarget.GetShipRoomName();
        targetState.KillRoom = roomName;

        targetState.SetDead();
        attemptTarget.SetRealKiller(attemptKiller, true);
        killerstate.Is10secKillButton = false;

        GhostRoleAssingData.AssignAddOnsFromList(true);

        PlayerCatch.CountAlivePlayers(true);

        Utils.TargetDies(info);
        MurderMystery.CheckDeath(attemptTarget);
        foreach (var activeRole in AllActiveRoles.Values.ToArray())
        {
            try
            {
                activeRole.OnDead(attemptTarget);
            }
            catch (Exception ex)
            {
                Logger.Exception(ex, "CustomRoleManager.OnDead");
            }
        }

        //サドンデスの初手キル処理なので、バウハン等の影響受けないように限定にしておく
        if (SuddenDeathMode.NowSuddenDeathMode && appearanceKiller.GetPlayerState().Is10secKillButton)
            appearanceKiller.ResetKillCooldown();
        UtilsOption.SyncAllSettings();
        UtilsNotifyRoles.NotifyRoles();
        CheckGetNomalAchievement.OnMurderPlayer(info);
        //サブロールは表示めんどいしながいから省略★
        if (PlayerState.GetByPlayerId(appearanceTarget.PlayerId).DeathReason != CustomDeathReason.Guess && !GameStates.CalledMeeting)
        {
            UtilsGameLog.AddGameLog($"Kill", $"{UtilsName.GetPlayerColor(appearanceTarget, true)}({UtilsRoleText.GetTrueRoleName(appearanceTarget.PlayerId, false).RemoveSizeTags()}) [{Utils.GetVitalText(appearanceTarget.PlayerId, true)}]〔{roomName}〕");
            if (appearanceKiller != appearanceTarget) UtilsGameLog.AddGameLogsub($"\n\t⇐ {UtilsName.GetPlayerColor(appearanceKiller, true)}({UtilsRoleText.GetTrueRoleName(appearanceKiller.PlayerId, false)})");
        }

        if (Options.CurrentGameMode is CustomGameMode.HideAndSeek && targetState.MainRole is CustomRoles.HASTroll)
        {
            CustomWinnerHolder.ResetAndSetWinner(CustomWinner.HASTroll);
            CustomWinnerHolder.WinnerIds.Add(appearanceTarget.PlayerId);
        }

        if (info.IsFakeSuicide || info.IsSuicide) return;

        //if (info.AppearanceKiller.PlayerId == info.AttemptKiller.PlayerId)
        if (killerrole is IUsePhantomButton usePhantomButton)
        {
            usePhantomButton.Init(appearanceKiller);
            if (usePhantomButton.IsresetAfterKill) appearanceKiller.RpcResetAbilityCooldown();
        }
        var roleinfo = appearanceKiller.GetCustomRole().GetRoleInfo();

        if (appearanceKiller.Is(CustomRoles.Amnesia) && Amnesia.OptionCanRealizeKill.GetBool())
        {
            if (Amnesia.OptionRealizeKillcount.GetInt() <= killerstate.Killcount)
            {
                if (!Utils.RoleSendList.Contains(appearanceKiller.PlayerId)) Utils.RoleSendList.Add(appearanceKiller.PlayerId);
                Amnesia.RemoveAmnesia(appearanceKiller.PlayerId, true);

                if (AmongUsClient.Instance.AmHost)
                {
                    if (appearanceKiller.PlayerId != PlayerControl.LocalPlayer.PlayerId)
                        appearanceKiller.RpcSetRoleDesync(roleinfo.BaseRoleType.Invoke(), appearanceKiller.GetClientId());
                    else if (appearanceKiller.PlayerId == PlayerControl.LocalPlayer.PlayerId)
                    {
                        if (roleinfo?.IsDesyncImpostor == true && roleinfo?.BaseRoleType?.Invoke() != RoleTypes.Impostor)
                            RoleManager.Instance.SetRole(PlayerControl.LocalPlayer, roleinfo.BaseRoleType.Invoke());
                        else if (roleinfo?.BaseRoleType.Invoke() == RoleTypes.Shapeshifter)
                        {
                            RoleManager.Instance.SetRole(PlayerControl.LocalPlayer, RoleTypes.Shapeshifter);
                        }
                    }
                    appearanceKiller.ResetKillCooldown();
                    _ = new LateTask(() =>
                    {
                        appearanceKiller.RpcResetAbilityCooldown(Sync: true);
                        appearanceKiller.SetKillCooldown(delay: true);
                        UtilsNotifyRoles.NotifyRoles();
                    }, 0.2f, "SetKillCOolDown");
                }
            }
        }

        // 最後にする処理 テイキングの道連れ
        if ((attemptTarget.Is(CustomRoles.Taking) || RoleAddAddons.GetRoleAddon(attemptTarget.GetCustomRole(), out var Addondata, attemptTarget, subrole: CustomRoles.Taking) && Addondata.GiveTaking.GetBool())/* && !attemptTarget.CheckDeathReason(CustomDeathReason.KillHost)*/)
            attemptTarget.Suicide(attemptKiller, CustomDeathReason.Taking);
    }
    /// <summary>
    /// その他視点からのMurderPlayer処理
    /// 初期化時にOnMurderPlayerOthers+=で登録
    /// </summary>
    public static HashSet<Action<MurderInfo>> OnMurderPlayerOthers = new();
    private static Action<PlayerControl>[] onFixedUpdateOthersSnapshot = Array.Empty<Action<PlayerControl>>();
    private static float onFixedUpdateOthersSnapshotTime = -1f;
    public static void OnFixedUpdate(PlayerControl player)
    {
        if (GameStates.IsInTask && !GameStates.CalledMeeting && (!Options.firstturnmeeting || !MeetingStates.FirstMeeting))
        {
            if (Amnesia.CheckAbility(player)) player.GetRoleClass()?.OnFixedUpdate(player);
            //その他視点処理があれば実行
            if (onFixedUpdateOthersSnapshotTime != Time.fixedTime)
            {
                onFixedUpdateOthersSnapshot = OnFixedUpdateOthers.ToArray();
                onFixedUpdateOthersSnapshotTime = Time.fixedTime;
            }
            foreach (var onFixedUpdate in onFixedUpdateOthersSnapshot)
            {
                try
                {
                    onFixedUpdate(player);
                }
                catch (Exception ex)
                {
                    Logger.Exception(ex, "CustomRoleManager.OnFixedUpdateOthers");
                }
            }

            // Weakling
            if (RoleAddAddons.GetRoleAddon(player.GetCustomRole(), out var data, player, subrole: CustomRoles.Weakling) && data.GiveWeakling.GetBool())
            {
                var pos = player.GetPos();

                // ----------------------------------------------------- キル判定 -----------------------------------------------------
                if (data.PlayerPosition == pos) { } // 同じ位置にいる(つまり動いていない)
                else // 違う位置にいる(つまり動いている)
                {
                    if (AmongUsClient.Instance.AmHost && UtilsF.JudgmentOfSuccess(data.ProbabilityOfDeath.GetFloat(), out int result)) // 成功(死亡)
                    {
                        Logger.Info($"1d100<={data.ProbabilityOfDeath.GetInt()}(1D100<={data.ProbabilityOfDeath.GetInt()}) ＞ {result} ＞ 成功 ＞ 死亡(^-^)", "CustomRoleManager_OnFixedUpdate");
                        player.Suicide(player, CustomDeathReason.DeathDueToFractures);
                    }
                }
                data.PlayerPosition = pos;
            }
            if (player.IsHost())
            {
                TimeKeeping.time += Time.fixedDeltaTime;
            }
            if (AmongUsClient.Instance.AmHost)
            {
                Spark.OnFixedUpdateOthers(player);
            }
        }
    }
    /// <summary>
    /// タスクターンに常時呼ばれる関数
    /// 他役職への干渉用
    /// Host以外も呼ばれるので注意
    /// 初期化時にOnFixedUpdateOthers+=で登録
    /// </summary>
    public static HashSet<Action<PlayerControl>> OnFixedUpdateOthers = new();

    public static bool OnSabotage(PlayerControl player, SystemTypes systemType)
    {
        bool cancel = false;
        foreach (var roleClass in AllActiveRoles.Values)
        {
            if (!roleClass.OnSabotage(player, systemType))
            {
                cancel = true;
            }
        }
        return !cancel;
    }
    // ==初期化関連処理 ==
    public static void Initialize()
    {
        //InitでMarkが呼ばれたりするので直接配置
        AllRolesInfo.Do(kvp => kvp.Value.IsEnable = kvp.Key.IsEnable());
        AllActiveRoles.Clear();
        MarkOthers.Clear();
        LowerOthers.Clear();
        SuffixOthers.Clear();
        markOthersSnapshot = Array.Empty<Func<PlayerControl, PlayerControl, bool, string>>();
        lowerOthersSnapshot = Array.Empty<Func<PlayerControl, PlayerControl, bool, bool, string>>();
        suffixOthersSnapshot = Array.Empty<Func<PlayerControl, PlayerControl, bool, string>>();
        markOthersSnapshotTime = -1f;
        lowerOthersSnapshotTime = -1f;
        suffixOthersSnapshotTime = -1f;
        OnEnterVentOthers.Clear();
        CheckMurderInfos.Clear();
        OnMurderPlayerOthers.Clear();
        OnFixedUpdateOthers.Clear();
        OnCompleteTaskOthers.Clear();
        SubRoleRPCSender.RoleHandlers.Clear();
    }
    public static void CreateInstance()
    {
        foreach (var pc in PlayerCatch.AllPlayerControls)
        {
            CreateInstance(pc.GetCustomRole(), pc);
        }
    }
    public static void CreateInstance(CustomRoles role, PlayerControl player, bool IsGame = false)
    {
        if (player == null)
        {
            //SetCustomRoleのRPC受信時に対象が切断済み等でnullになるケースがあるためスキップする
            Logger.Warn($"CreateInstance: playerがnullのため役職{role}のインスタンス生成をスキップしました", nameof(CustomRoleManager));
            return;
        }
        if (AllRolesInfo.TryGetValue(role, out var roleInfo))
        {
            var roleClass = roleInfo.CreateInstance(player);
            roleClass.Add();
            if (IsGame) roleClass.ChengeRoleAdd();
            if (roleClass is ISelfVoter selfVoter) selfVoter.AddSelfVoter(player);
            if (roleClass is IRoomTasker roomTasker) roomTasker.AddRoomTaker(player.PlayerId);
        }
        else
        {
            OtherRolesAdd(player);
        }
        var roleclass = player.GetRoleClass();
        if (player.Data.Role.Role == RoleTypes.Shapeshifter || role.GetRoleInfo()?.BaseRoleType?.Invoke() == RoleTypes.Shapeshifter)
        {
            Main.CheckShapeshift.TryAdd(player.PlayerId, false);
        }
        if (player.Data.Role.Role == RoleTypes.Phantom || role.GetRoleTypes() == RoleTypes.Phantom)
        {
            (roleclass as IUsePhantomButton)?.Init(player);
        }
    }

    public static void OtherRolesAdd(PlayerControl pc, CustomRoles role = CustomRoles.NotAssigned)
    {
        var roles = role is CustomRoles.NotAssigned ? pc.GetCustomSubRoles() : [role];
        var removeRoles = new List<CustomRoles>();

        var addons = IAddon.GetAllAddons();
        foreach (var addon in addons)
        {
            if (roles.Contains(addon.Role))
            {
                addon.SystemAdd(pc.PlayerId);
                addon.Add(pc.PlayerId);
                removeRoles.Add(addon.Role);
            }
        }

        foreach (var subRole in roles.Where(addon => !removeRoles.Contains(addon)))
        {
            switch (subRole)
            {
                //case CustomRoles.AntiTeleporter: AntiTeleporter.Add(pc.PlayerId); break;
                case CustomRoles.Amnesia: Amnesia.Add(pc.PlayerId); break;

                case CustomRoles.Amanojaku: Amanojaku.Add(pc.PlayerId); break;
                case CustomRoles.OneWolf: OneWolf.Add(pc.PlayerId); break;
                case CustomRoles.Stack: Stack.Add(pc.PlayerId); break;

                case CustomRoles.Ghostbuttoner: Ghostbuttoner.Add(pc.PlayerId); break;
                case CustomRoles.GhostNoiseSender: GhostNoiseSender.Add(pc.PlayerId); break;
                case CustomRoles.GhostReseter: GhostReseter.Add(pc.PlayerId); break;
                case CustomRoles.GhostRumour: GhostRumour.Add(pc.PlayerId); break;
                case CustomRoles.GuardianAngel: GuardianAngel.Add(pc.PlayerId); break;
                case CustomRoles.DemonicTracker: DemonicTracker.Add(pc.PlayerId); break;
                case CustomRoles.DemonicVenter: DemonicVenter.Add(pc.PlayerId); break;
                case CustomRoles.DemonicCrusher: DemonicCrusher.Add(pc.PlayerId); break;
                case CustomRoles.DemonicSupporter: DemonicSupporter.Add(pc.PlayerId); break;
                case CustomRoles.AsistingAngel: AsistingAngel.Add(pc.PlayerId); break;
                case CustomRoles.SpiritGuide: SpiritGuide.Add(pc.PlayerId); break;

                // tohf Addons
                //case CustomRoles.Reverse: Reverse.Add(pc.PlayerId); break;
                // tohf Ghosts
                //case CustomRoles.GhostDragger: GhostDragger.Add(pc.PlayerId); break;
                case CustomRoles.BlindGhost: BlindGhost.Add(pc.PlayerId); break;
            }
        }
    }
    /// <summary>
    /// 受信したRPCから送信先を読み取ってRoleClassに配信する
    /// </summary>
    public static void DispatchRpc(MessageReader reader)
    {
        var playerId = reader.ReadByte();
        GetByPlayerId(playerId)?.ReceiveRPC(reader);
    }
    //NameSystem
    /// <summary>
    /// Add/Remove/Clear が呼ばれるたびに Version が増える HashSet。
    /// MarkOthers等のスナップショットが古くなっていないかの判定に使う。
    /// 登録・解除は必ずこのインスタンスに対して直接[Add/Remove/Clear]で行うこと。
    /// </summary>
    public class VersionedHashSet<T> : HashSet<T>
    {
        public int Version { get; private set; }
        public new bool Add(T item)
        {
            Version++;
            return base.Add(item);
        }
        public new bool Remove(T item)
        {
            Version++;
            return base.Remove(item);
        }
        public new void Clear()
        {
            Version++;
            base.Clear();
        }
    }
    public static VersionedHashSet<Func<PlayerControl, PlayerControl, bool, string>> MarkOthers = new();
    public static VersionedHashSet<Func<PlayerControl, PlayerControl, bool, bool, string>> LowerOthers = new();
    public static VersionedHashSet<Func<PlayerControl, PlayerControl, bool, string>> SuffixOthers = new();
    private static Func<PlayerControl, PlayerControl, bool, string>[] markOthersSnapshot = Array.Empty<Func<PlayerControl, PlayerControl, bool, string>>();
    private static Func<PlayerControl, PlayerControl, bool, bool, string>[] lowerOthersSnapshot = Array.Empty<Func<PlayerControl, PlayerControl, bool, bool, string>>();
    private static Func<PlayerControl, PlayerControl, bool, string>[] suffixOthersSnapshot = Array.Empty<Func<PlayerControl, PlayerControl, bool, string>>();
    private static float markOthersSnapshotTime = -1f;
    private static float lowerOthersSnapshotTime = -1f;
    private static float suffixOthersSnapshotTime = -1f;
    private static int markOthersSnapshotVersion = -1;
    private static int lowerOthersSnapshotVersion = -1;
    private static int suffixOthersSnapshotVersion = -1;
    //Vent
    public static HashSet<Func<PlayerPhysics, int, bool>> OnEnterVentOthers = new();
    public static HashSet<Action<PlayerControl, bool>> OnCompleteTaskOthers = new();
    /// <summary>
    /// seer,seenが役職であるかに関わらず発動するMark
    /// 登録されたすべてを結合する。
    /// </summary>
    /// <param name="seer">見る側</param>
    /// <param name="seen">見られる側</param>
    /// <param name="isForMeeting">会議中フラグ</param>
    /// <returns>結合したMark</returns>
    public static string GetMarkOthers(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        var sb = new StringBuilder(100);
        // 同じ物理ステップ内でも登録が変わってたら作り直す
        if (markOthersSnapshotTime != Time.fixedTime || markOthersSnapshotVersion != MarkOthers.Version)
        {
            markOthersSnapshot = MarkOthers.ToArray();
            markOthersSnapshotTime = Time.fixedTime;
            markOthersSnapshotVersion = MarkOthers.Version;
        }
        foreach (var marker in markOthersSnapshot)
        {
            try
            {
                sb.Append(marker(seer, seen, isForMeeting));
            }
            catch (Exception ex)
            {
                Logger.Exception(ex, "CustomRoleManager.MarkOthers");
            }
        }
        return sb.ToString();
    }
    /// <summary>
    /// seer,seenが役職であるかに関わらず発動するLowerText
    /// 登録されたすべてを結合する。
    /// </summary>
    /// <param name="seer">見る側</param>
    /// <param name="seen">見られる側</param>
    /// <param name="isForMeeting">会議中フラグ</param>
    /// <param name="isForHud">ModでHudとして表示する場合</param>
    /// <returns>結合したLowerText</returns>
    public static string GetLowerTextOthers(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
    {
        var sb = new StringBuilder(100);
        // 同じ物理ステップ内でも登録が変わってたら作り直す
        if (lowerOthersSnapshotTime != Time.fixedTime || lowerOthersSnapshotVersion != LowerOthers.Version)
        {
            lowerOthersSnapshot = LowerOthers.ToArray();
            lowerOthersSnapshotTime = Time.fixedTime;
            lowerOthersSnapshotVersion = LowerOthers.Version;
        }
        foreach (var lower in lowerOthersSnapshot)
        {
            try
            {
                sb.Append(lower(seer, seen, isForMeeting, isForHud));
            }
            catch (Exception ex)
            {
                Logger.Exception(ex, "CustomRoleManager.LowerOthers");
            }
        }

        return sb.ToString();
    }
    /// <summary>
    /// seer,seenが役職であるかに関わらず発動するSuffix
    /// 登録されたすべてを結合する。
    /// </summary>
    /// <param name="seer">見る側</param>
    /// <param name="seen">見られる側</param>
    /// <param name="isForMeeting">会議中フラグ</param>
    /// <returns>結合したSuffix</returns>
    public static string GetSuffixOthers(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        var sb = new StringBuilder(100);
        // 同じ物理ステップ内でも登録が変わってたら作り直す
        if (suffixOthersSnapshotTime != Time.fixedTime || suffixOthersSnapshotVersion != SuffixOthers.Version)
        {
            suffixOthersSnapshot = SuffixOthers.ToArray();
            suffixOthersSnapshotTime = Time.fixedTime;
            suffixOthersSnapshotVersion = SuffixOthers.Version;
        }
        foreach (var suffix in suffixOthersSnapshot)
        {
            try
            {
                sb.Append(suffix(seer, seen, isForMeeting));
            }
            catch (Exception ex)
            {
                Logger.Exception(ex, "CustomRoleManager.SuffixOthers");
            }
        }
        return sb.ToString();
    }
    /// <summary>
    /// ベントに入ることが確定した後に呼ばれる
    /// </summary>
    public static void OnEnterVent(PlayerPhysics physics, int ventId)
    {
        foreach (var vent in OnEnterVentOthers.ToArray())
        {
            try
            {
                vent(physics, ventId);
            }
            catch (Exception ex)
            {
                Logger.Exception(ex, "CustomRoleManager.OnEnterVentOthers");
            }
        }
    }
    /// <summary>
    /// OnCompleateTask時に呼ばれる
    /// </summary>
    public static void OnTaskCompleteOthers(PlayerControl player, bool ret)
    {
        foreach (var cmptsk in OnCompleteTaskOthers.ToArray())
        {
            try
            {
                cmptsk(player, ret);
            }
            catch (Exception ex)
            {
                Logger.Exception(ex, "CustomRoleManager.OnCompleteTaskOthers");
            }
        }
    }
    /// <summary>
    /// オブジェクトの破棄
    /// </summary>
    public static void Dispose()
    {
        Logger.Info($"Dispose ActiveRoles", "CustomRoleManager");
        MarkOthers.Clear();
        LowerOthers.Clear();
        SuffixOthers.Clear();
        markOthersSnapshot = Array.Empty<Func<PlayerControl, PlayerControl, bool, string>>();
        lowerOthersSnapshot = Array.Empty<Func<PlayerControl, PlayerControl, bool, bool, string>>();
        suffixOthersSnapshot = Array.Empty<Func<PlayerControl, PlayerControl, bool, string>>();
        markOthersSnapshotTime = -1f;
        lowerOthersSnapshotTime = -1f;
        suffixOthersSnapshotTime = -1f;
        OnEnterVentOthers.Clear();
        CheckMurderInfos.Clear();
        OnMurderPlayerOthers.Clear();
        OnFixedUpdateOthers.Clear();
        OnCompleteTaskOthers.Clear();
        SubRoleRPCSender.RoleHandlers.Clear();

        AllActiveRoles.Values.ToArray().Do(roleClass => roleClass.Dispose());
    }
}
public class MurderInfo
{
    /// <summary>実際にキルを行ったプレイヤー 不変</summary>
    public PlayerControl AttemptKiller { get; }
    /// <summary>Killerが実際にキルを行おうとしたプレイヤー 不変</summary>
    public PlayerControl AttemptTarget { get; }
    /// <summary>見た目上でキルを行うプレイヤー 可変</summary>
    public PlayerControl AppearanceKiller { get; set; }
    /// <summary>見た目上でキルされるプレイヤー 可変</summary>
    public PlayerControl AppearanceTarget { get; set; }

    /// <summary>
    /// targetをキル出来るか
    /// </summary>
    public bool CanKill = true;
    /// <summary>
    /// Killerが実際にキルするか
    /// </summary>
    public bool DoKill = true;
    /// <summary>
    /// ガーディングが発生しているか
    /// </summary>
    public bool IsGuard = false;

    public int KillPower = 1;
    public int GuardPower = 0;
    /// <summary>
    /// キル後、役職処理を行うか
    /// falseで通常処理
    /// trueでキラー,ターゲット共に行わない
    /// nullでターゲットのみ行わない
    /// </summary>
    public bool? DontRoleAbility = false;
    /// <summary>
    ///転落死など事故の場合(キラー不在)
    /// </summary>
    public bool IsAccident = false;
    public Vector2 killerpos;

    /// <summary>
    /// ディレイのキル(時間経過後)かどうか
    /// </summary>
    public bool isDelayKill = false;

    // 分解用 (killer, target) = info.AttemptTuple; のような記述でkillerとtargetをまとめて取り出せる
    public (PlayerControl killer, PlayerControl target) AttemptTuple => (AttemptKiller, AttemptTarget);
    public (PlayerControl killer, PlayerControl target) AppearanceTuple => (AppearanceKiller, AppearanceTarget);
    /// <summary>
    /// 本来の自殺
    /// </summary>
    public bool IsSuicide => AttemptKiller.PlayerId == AttemptTarget.PlayerId;
    /// <summary>
    /// 遠距離キル代わりの疑似自殺
    /// </summary>
    public bool IsFakeSuicide => AppearanceKiller.PlayerId == AppearanceTarget.PlayerId;
    /// <summary>
    /// キルができる状態か
    /// </summary>
    public bool IsCanKilling => !CheckHasGuard() && !IsSuicide && !IsFakeSuicide && DoKill && CanKill && !IsAccident;
    public CustomDeathReason DeathReason;
    public MurderInfo(PlayerControl attemptKiller, PlayerControl attemptTarget, PlayerControl appearanceKiller, PlayerControl appearancetarget, bool? DontRoleAbility = false, int Killpower = 1, int guardpower = 0, CustomDeathReason deathReason = CustomDeathReason.Kill)
    {
        AttemptKiller = attemptKiller;
        AttemptTarget = attemptTarget;
        AppearanceKiller = appearanceKiller;
        AppearanceTarget = appearancetarget;
        this.DontRoleAbility = DontRoleAbility;
        killerpos = appearanceKiller.transform.position;
        KillPower = Killpower;
        GuardPower = guardpower;
        DeathReason = deathReason;
    }
    public bool CheckHasGuard() => KillPower <= GuardPower;
}

/// <summary>
/// RoleBaseがない役職専用のRPC送信クラス
/// </summary>
public class SubRoleRPCSender : IDisposable
{
    public MessageWriter Writer;
    public SubRoleRPCSender(CustomRoles role, byte playerId)
    {
        Writer = AmongUsClient.Instance.StartRpcImmediately(PlayerControl.LocalPlayer.NetId, (byte)CustomRPC.CustomSubRoleSync, SendOption.None, -1);
        Writer.Write(playerId);
        Writer.Write((int)role);
    }
    public void Dispose()
    {
        if (!PlayerCatch.AnyModClient())
        {
            Writer.Recycle();
            return;
        }
        AmongUsClient.Instance.FinishRpcImmediately(Writer);
    }

    public static void DispatchRpc(MessageReader reader)
    {
        var playerId = reader.ReadByte();
        var roleId = (CustomRoles)reader.ReadInt32();
        if (!RoleHandlers.TryGetValue(roleId, out var actions)) return;
        foreach (var action in actions) action.Invoke(reader, playerId);
    }

    public static void AddHandler(CustomRoles role, Action<MessageReader, byte> action)
    {
        if (!RoleHandlers.TryGetValue(role, out var set))
            RoleHandlers[role] = set = new();
        set.Add(action);
    }
    public static Dictionary<CustomRoles, HashSet<Action<MessageReader, byte>>> RoleHandlers = new();
}
public enum CustomRoleTypes
{
    Crewmate,
    Impostor,
    Neutral,
    Madmate
}
public enum HasTask
{
    True,
    False,
    ForRecompute
}
