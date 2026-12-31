using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using AmongUs.GameOptions;
using AsmResolver.Shims;
using Hazel;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using InnerNet;
using TownOfHost.Attributes;
using TownOfHost.Modules;
using TownOfHost.Roles;
using TownOfHost.Roles.Core;
using UnityEngine;
using static NetworkedPlayerInfo;
using static UnityEngine.Object;

namespace TownOfHost
{
    public static class UtilsF
    {
        [PluginModuleInitializer]
        // Modロード時の処理
        public static void Load()
        {
            Notes = new();
        }
        [GameModuleInitializer]
        // ゲーム開始時の処理
        public static void Start()
        {
            PlayerAddTasks = new();
            PlayerAddTasksNotation = new();
            _ = new LateTask(() =>
            {
                foreach (var pc in PlayerCatch.AllAlivePlayerControls)
                {
                    pc.CheckAndSetPet();
                    if (!Notes.ContainsKey(pc.PlayerId))
                    {
                        var dict = new Dictionary<int, string>();
                        Notes.Add(pc.PlayerId, dict);
                    }
                }
            }, 3f + Main.LagTime, "CheckAndSetPet");
        }
        // スポーン時の処理
        public static void OnSpawn(PC pc)
        {
            if (!GameStates.IsEnded)
                _ = new LateTask(() => pc.CheckAndSetPet(), 0.8f, "CheckAndSetPet Spawn");
        }

        #region 投票関連

        /// <summary>
        /// 指定されたプレイヤーが投票済みかを返します。
        /// </summary>
        public static bool IsPlayerVoted(this byte playerId) =>
            MeetingVoteManager.Instance.AllVotes.TryGetValue(playerId, out var voteData) && voteData.HasVoted;

        /// <summary>
        /// 指定されたプレイヤーの投票先を強制的に変更します。
        /// </summary>
        public static void ChangePlayerVote(PC target, byte votedForId)
        {
            if (!GameStates.CalledMeeting)
            {
                Logger.Warn("会議中ではないため、投票変更を中止します。", "ChangePlayerVote");
                return;
            }

            if (target.GetCustomSubRoles().Contains(CustomRoles.Notvoter))
            {
                Logger.Info($"{target.GetRealName()} は Notvoter のため、投票できません。", "ChangePlayerVote");
                return;
            }

            MeetingVoteManager.Instance.SetVote(target.PlayerId, votedForId, 1, false);
        }

        #endregion

        #region ランダム

        private static readonly System.Random _random = new();

        /// <summary> 条件に一致するプレイヤーをランダムで返す </summary>
        private static PC RandomPlayerInternal(Func<PC, bool> predicate, string logContext)
        {
            // 候補を1回だけ列挙して確定させる(乱数の消費は今までと同じ1回)
            var candidates = new List<PC>();
            foreach (var pc in PlayerCatch.AllPlayerControls)
                if (predicate(pc)) candidates.Add(pc);

            if (candidates.Count == 0) return null;

            var picked = candidates[_random.Next(candidates.Count)];
            Logger.Info($"選ばれたプレイヤー: {picked.PlayerId}", $"TohfSystems_{logContext}");
            return picked;
        }
        private static byte RandomVentInternal(Func<Vent, bool> predicate, string logContext)
        {
            var candidates = new List<Vent>();
            foreach (var vent in ShipStatus.Instance.AllVents)
                if (predicate(vent)) candidates.Add(vent);

            if (candidates.Count == 0) return 0;

            var picked = candidates[_random.Next(candidates.Count)];
            Logger.Info($"選ばれたVent: {picked.Id}", $"TohfSystems_{logContext}");
            return (byte)picked.Id;
        }

        /// <summary> ランダムなプレイヤーを取得します。 </summary>
        public static PC RandomPlayer(PC exclusion = null) =>
            RandomPlayerInternal(p => p != exclusion && !p.Data.Disconnected, nameof(RandomPlayer));

        /// <summary> ランダムな生存プレイヤー </summary>
        public static PC RandomAlivePlayer(PC[] exclusion = null) =>
            RandomPlayerInternal(p => !exclusion.Contains(p) && !p.Data.Disconnected && p.IsAlive(), nameof(RandomAlivePlayer));

        public static PC RandomAlivePlayer() =>
            RandomPlayerInternal(p => !p.Data.Disconnected && p.IsAlive(), nameof(RandomAlivePlayer));

        /// <summary> ランダムな生存インポスター </summary>
        public static PC RandomAlivePlayerImpostor(PC exclusion = null) =>
            RandomPlayerInternal(p => p != exclusion && !p.Data.Disconnected && p.IsAlive() && p.GetCustomRole().IsImpostor(), nameof(RandomAlivePlayerImpostor));

        /// <summary> ランダムな生存ニュートラル役職 </summary>
        public static PC RandomAlivePlayerNeutral(PC exclusion = null) =>
            RandomPlayerInternal(p => p != exclusion && !p.Data.Disconnected && p.IsAlive() && p.GetCustomRole().IsNeutral(), nameof(RandomAlivePlayerNeutral));

        /// <summary> ランダムな生存ニュートラルキラー </summary>
        public static PC RandomAlivePlayerNeutralKiller(PC exclusion = null) =>
            RandomPlayerInternal(p => p != exclusion && !p.Data.Disconnected && p.IsAlive() && p.IsNeutralKiller(), nameof(RandomAlivePlayerNeutralKiller));

        /// <summary> ランダムな生存インポスター or ニュートラル </summary>
        public static PC RandomAlivePlayerImpostorAndNeutral(PC exclusion = null) =>
            RandomPlayerInternal(p => p != exclusion && !p.Data.Disconnected && p.IsAlive() && (p.GetCustomRole().IsImpostor() || p.GetCustomRole().IsNeutral()), nameof(RandomAlivePlayerImpostorAndNeutral));

        /// <summary> ランダムな生存インポスター or ニュートラルキラー </summary>
        public static PC RandomAlivePlayerImpostorAndNeutralKiller(PC exclusion = null) =>
            RandomPlayerInternal(p => p != exclusion && !p.Data.Disconnected && p.IsAlive() && (p.GetCustomRole().IsImpostor() || p.IsNeutralKiller()), nameof(RandomAlivePlayerImpostorAndNeutralKiller));

        public static byte RandomVent(byte[] exclusions = null) =>
            exclusions == null ?
            RandomVentInternal(v => v != null, "RandomVent") :
            RandomVentInternal(v => v != null && !exclusions.Contains((byte)v.Id), "RandomVent");

        /// <summary>
        /// 確率による判定（成功/失敗）
        /// </summary>
        public static bool JudgmentOfSuccess(float probabilityOfSuccess, out int result)
        {
            result = _random.Next(1, 101); // 1〜100の範囲
            return result <= probabilityOfSuccess;
        }

        #endregion

        #region プレイヤー
        /// <summary>
        /// プレイヤーをキルできるか確認します
        /// </summary>
        /// <param name="player">確認するプレイヤー</param>
        /// <returns>キルできる場合true、キルできない場合falseを返します</returns>
        public static bool CheckIfCanKill(this PC player)
        {
            return (!player.Is(CustomRoles.King) || !player.IsAlive()) && !player.IsProtected();
        }

        public static void SetDead(this PC player)
        {
            PlayerState.GetByPlayerId(player.PlayerId).IsDead = true;
            Logger.Info($"{player.GetRealName()}の死亡をセットしました", "TohfSystems_SetDead");
        }

        public static void UnSetDead(this PC player)
        {
            PlayerState.GetByPlayerId(player.PlayerId).IsDead = false;
            Logger.Info($"{player.GetRealName()}の死亡を解除しました", "TohfSystems_UnSetDead");
        }

        public static void SwitchToDesyncImpostor(this PC player, RoleTypes type, bool considerLocalPlayer = false, CustomRoles[] friendsRole = null)
        {
            if (!type.IsImpostor()) return;
            friendsRole ??= new[] { CustomRoles.NotAssigned };
            foreach (var pc in PlayerCatch.AllAlivePlayerControls)
            {
                var role = pc.GetCustomRole();
                if (player.Is(pc) || friendsRole.Contains(role))
                    pc.RpcSetRoleDesync(type, player.GetClientId());
                else
                    pc.RpcSetRoleDesync(RoleTypes.Scientist, player.GetClientId());
            }

            if (player.IsLocalPlayer() && considerLocalPlayer)
            {
                PC.LocalPlayer.StartCoroutine(PC.LocalPlayer.CoSetRole(type, Main.SetRoleOverride));
                RoleManager.Instance.SetRole(PC.LocalPlayer, type);
            }
        }
        #endregion

        #region キル
        /// <summary>
        /// 死因を設定します
        /// </summary>
        /// <param name="player">対象のプレイヤー</param>
        /// <param name="reason">死因</param>
        public static void SetDeathReason(this PC player, CustomDeathReason reason)
        {
            PlayerState.GetByPlayerId(player.PlayerId).DeathReason = reason;
            Logger.Info($"{player.GetRealName()}の死因を{("DeathReason." + reason).GetString()}に設定しました", "TohfSystems_SetDeathReason");
        }
        /// <summary>
        /// キラーがターゲットをキルし、死因とRealKillerを設定します。
        /// </summary>
        /// <param name="killer">キラー</param>
        /// <param name="target">ターゲット</param>
        /// <param name="deathReason">死因</param>
        public static void Murder(this PC killer, PC target, CustomDeathReason deathReason = CustomDeathReason.Kill)
        {
            if (CustomRoleManager.OnCheckMurder(killer, target, killer, target))
            {
                target.SetDeathReason(deathReason);
                killer.RpcMurderPlayer(target);
                target.SetRealKiller(killer);
                target.SetDead();
                Logger.Info($"{target.GetRealName()}(役職: {target.GetRoleName()} 死因: {($"DeathReason.{deathReason}").GetString()}) ← {killer.GetRealName()}(役職: {killer.GetRoleName()})", "TohfSystems_Murder");
            }
        }
        /// <summary>
        /// 死因とRealKillerを設定し、自殺させます
        /// </summary>
        /// <param name="killer">RealKiller</param>
        /// <param name="target">ターゲット</param>
        /// <param name="deathReason">死因</param>
        public static void Suicide(this PC killer, PC target = null, CustomDeathReason deathReason = CustomDeathReason.Suicide)
        {
            target ??= killer;
            if (!target.IsAlive()) return;

            target.SetDeathReason(deathReason);
            target.RpcMurderPlayer(target, true);
            target.SetRealKiller(killer);
            target.SetDead();
            Logger.Info($"{target.GetRealName()}(役職: {target.GetRoleName()} 死因: {($"DeathReason.{deathReason}").GetString()}｟自殺｠) ← {killer.GetRealName()}(役職: {killer.GetRoleName()})", "TohfSystems_Suicide");
        }
        #endregion

        #region メモ機能
        public static Dictionary<byte, Dictionary<int, string>> Notes; // メモ
        public static void EnsureNotes(byte playerId)
        {
            Notes ??= new();
            if (!Notes.ContainsKey(playerId)) Notes[playerId] = new();
        }
        /// <summary>
        /// メモに文字列を追加します。<br/>
        /// 既に文字列が入力されている場合、上書きします。
        /// </summary>
        /// <param name="playerId">Id</param>
        /// <param name="text">追加する文字列</param>
        public static void AddNote(byte playerId, int num, string text)
        {
            EnsureNotes(playerId);
            if (Notes[playerId].ContainsKey(num))
                Notes[playerId][num] += text;
            else
                Notes[playerId].Add(num, text);
            ShowNote(playerId, false);
            // TohfSystemsって懐かしい...(?)その前はTofuManagerって名前だったらしい
            Logger.Info($"{playerId.GetPlayerControl().GetRealName()}のノートに文字列を追加しました", "TohfSystems_AddNote");
        }
        /// <summary>
        /// メモを削除します
        /// </summary>
        public static void RemoveNote(byte playerId, int num = int.MaxValue)
        {
            if (num != int.MaxValue && Notes[playerId].ContainsKey(num))
            {
                Notes[playerId][num] = "";
                Utils.SendMessage("RemoveNoteMsg".GetString(), playerId, $"<color={Main.SubModColor}>" + "DefaultSystemMessageTitle".GetString() + "</color>");
            }
            else if (num == int.MaxValue)
            {
                foreach (var note in Notes[playerId].Keys.ToArray())
                    Notes[playerId].Remove(note);
                Utils.SendMessage("RemoveAllNoteMsg".GetString(), playerId, $"<color={Main.SubModColor}>" + "DefaultSystemMessageTitle".GetString() + "</color>");
            }
            else
            {
                Utils.SendMessage(GetString("NoteCmdCorrectUsage"), playerId, "DefaultSystemMessageTitle".GetString());
            }
        }
        /// <summary>
        /// プレイヤーにメモの内容を表示します。
        /// </summary>
        public static void ShowNote(byte playerId, bool showToEveryone, int num = int.MaxValue)
        {
            if (num != int.MaxValue && Notes[playerId].TryGetValue(num, out string value))
            {
                Utils.SendMessage(value, showToEveryone ? default : playerId, !showToEveryone ? $"<color={Main.ModColor}>" + "ShowNoteTitle".GetString() + "</color>" : string.Format($"<color={Main.ModColor}>" + "ShowNoteToEveryoneTitle".GetString() + "</color>", playerId.GetPlayerControl().GetRealName()));
            }
            else if (num == int.MaxValue)
            {
                foreach (var note in Notes[playerId].Values)
                {
                    Utils.SendMessage(note, showToEveryone ? default : playerId, !showToEveryone ? $"<color={Main.ModColor}>" + "ShowNoteTitle".GetString() + "</color>" : string.Format($"<color={Main.ModColor}>" + "ShowNoteToEveryoneTitle".GetString() + "</color>", playerId.GetPlayerControl().GetRealName()));
                }
            }
            else
            {
                Utils.SendMessage(GetString("NoteCmdCorrectUsage"), playerId, "DefaultSystemMessageTitle".GetString());
            }
        }
        #endregion

        #region アスキーアート的な奴
        /// <summary>
        /// 波動砲の砲台のアスキーアート的な奴を返します
        /// </summary>
        #region キャノン
        public static string Cannon(byte direction)
        {
            return direction is 1 ? CannonRight() : CannonLeft();
        }

        public static string CannonRight()
        {
            return "<line-height=100%><size=100%><color=#252122>\n \n \n \n \n 　　　　　　　　　　　　　　　　　　　　　　　　    ____" +
                "\n　　　　　　　　　　　　　　　　　　　　　　　　　|_  _ |" +
                "\n　　　　　　　　　　　　　　　　　　　　　　　　　　||\n" +
                "　　　　　　　　　　　　　　　　　　　　　　／──── ─────────────＼\n" +
                "　　　　　　　　　　　　　　　　　　　　　　|　　　　　　　  　　　　　　　　　　　　＼\n" +
                "　　　　　　　　　　　　　　　　　　　　　　|　　　　　　　　　　　　　　　　　　　　|  \n" +
                "　　　　　　　　　　　　　　　　　　　　　　|　　　　　　　　　　　　　　　　　　　　|  \n" +
                "　　　　　　　　　　　　　　　　　　　　　　|　　　　　　　　　　　　　　　　　　　　|  \n" +
                "　　　　　　　　　　　　　　　　　　　　　　|　　　　　　　  　　　　　　　　　　　　/\n" +
                "　　　　　　　　　　　　　　　　　　　　　　＼─────────────────／\n" +
                "　　　　　　　　　　　　　　　　　　　　　　　　　　||\n" +
                "　　　　　　　　　　　　　　　　　　　　　　　　　─  ─\n" +
                "　　　　　　　　　　　　　　　　　　　　　　　　　|___|\n" +
                "</line-height></size></color>";
        }

        public static string CannonLeft()
        {
            return "<line-height=100%><size=100%><color=#252122>\n \n \n \n \n" +
                "　　　　　　　　　　　　　    ____ 　　　　　　　　　　　　　　　　　　　　　　　　    .\n" +
                "　　　　　　　　　　　　　| _ _|　　　　　　　　　　　　　　　　　　　　　　　　　.\n" +
                "　　　　　　　　　　　　　　　||　　　　　　　　　　　　　　　　　　　　　　　　　　.\n" +
                "　　　／─────────────＋───＼　　　　　　　　　　　　　　　　　　　　　　.\n" +
                "　／　　　　　　　　　　　　  　　　　　　　|　　　　　　　　　　　　　　　　　　　　　　.\n" +
                "　|　　　　　　　　　　　　　　　　　　　　|　　　　　　　　　　　　　　　　　　　　　　.\n" +
                "　|　　　　　　　　　　　　　　　　　　　　|　　　　　　　　　　　　　　　　　　　　　　.\n" +
                "　|　　　　　　　　　　　　　　　　　　　　|　　　　　　　　　　　　　　　　　　　　　　.\n" +
                "　　　＼　　　　　　　　　　　　  　　　　　　　　|　　　　　　　　　　　　　　　　　　　　　　.\n" +
                "　　　＼──────────────＋───／　　　　　　　　　　　　　　　　　　　　　　.\n" +
                "　　　　　　　　　　　　　　　||　　　　　　　　　　　　　　　　　　　　　　　　　　.\n" +
                "　　　　　　　　　　　　　─  ─　　　　　　　　　　　　　　　　　　　　　　　　　.\n" +
                "　　　　　　　　　　　　　|___|　　　　　　　　　　　　　　　　　　　　　　　　　.\n" +
                "</line-height></size></color>";
        }

        /// <summary>
        /// 波動砲のビームのアスキーアート的な奴を返します
        /// </summary>
        public static string CannonBeam(byte direction)
        {
            return direction is 1 ? CannonBeamRight() : CannonBeamLeft();
        }

        public static string CannonBeamRight()
        {
            return "<line-height=100%><size=100%><color=#252122>\n \n \n \n \n" +
                " 　　　　　　　　　　　　　　　　　　　　　　　　    ____\n" +
                "　　　　　　　　　　　　　　　　　　　　　　　　　|_  _ |\n" +
                "　　　　　　　　　　　　　　　　　　　　　　　　　　||\n" +
                "　　　　　　　　　　　　　　　　　　　　　　／───＋ ─────────────＼\n" +
                "　　　　　　　　　　　　　　　　　　　　　　|　　　　　　　  　　　　　　　　　　　　＼\n" +
                "　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　    　　　　                    　　　　　　　　    　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　    　　　　                    　　　　　　　　    　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　    　　　　                    　　　　　　　　    　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　    　　　　                    　　　　　　　　    　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　                                                                                                                                                                                                                                                                     |　　　　　　　　　　　　　　　　　　　　|　████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████ \n" +
                "　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　    　　　　                    　　　　　　　　    　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　    　　　　                    　　　　　　　　    　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　    　　　　                    　　　　　　　　    　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　    　　　　                    　　　　　　　　    　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　                                                                                                                                                                                                                                                                     |　　　　　　　　　　　　　　　　　　　　|　▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒ \n" +
                "　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　    　　　　                    　　　　　　　　    　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　    　　　　                    　　　　　　　　    　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　    　　　　                    　　　　　　　　    　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　    　　　　                    　　　　　　　　    　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　                                                                                                                                                                                                                                                                     |　　　　　　　　　　　　　　　　　　　　|　████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████ \n" +
                "　　　　　　　　　　　　　　　　　　　　　　|　　　　　　　  　　　　　　　　　　　　/\n" +
                "　　　　　　　　　　　　　　　　　　　　　　＼───＋─────────────／\n" +
                "　　　　　　　　　　　　　　　　　　　　　　　　　　||\n" +
                "　　　　　　　　　　　　　　　　　　　　　　　　　─  ─\n" +
                "　　　　　　　　　　　　　　　　　　　　　　　　　|___|\n" +
                "</line-height></size></color>";
        }

        public static string CannonBeamLeft()
        {
            return "<line-height=100%><size=100%><color=#252122>\n \n \n \n \n" +
                "　　　　　　　　　　　　　　　　　　　　　　　　    　　　　　　　　　　　　　　　　　　　　　　　　    ____ 　　　　　　　　　　　　　　　　　　　　　　　　    .\n" +
                "　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　| _ _|　　　　　　　　　　　　　　　　　　　　　　　　　.\n" +
                "　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　||　　　　　　　　　　　　　　　　　　　　　　　　　　.\n" +
                "　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　／─────────────＋───＼　　　　　　　　　　　　　　　　　　　　　　.\n" +
                "　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　／　　　　　　　　　　　　  　　　　　　　　|　　　　　　　　　　　　　　　　　　　　　　.\n" +
                "██████████████████████████████████████████████████████████████████████████　|　　　　　　　　　　　　　　　　　　　　|　　　　　　　　　　　　　　　　　　　　　　.\n" +
                "▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒▒　|　　　　　　　　　　　　　　　　　　　　|　　　　　　　　　　　　　　　　　　　　　　.\n" +
                "██████████████████████████████████████████████████████████████████████████　|　　　　　　　　　　　　　　　　　　　　|　　　　　　　　　　　　　　　　　　　　　　.\n" +
                "　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　＼　　　　　　　　　　　　  　　　　　　　　|\n" +
                "　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　＼──────────────＋───／　　　　　　　　　　　　　　　　　　　　　　.\n" +
                "　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　||　　　　　　　　　　　　　　　　　　　　　　　　　　.\n" +
                "　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　─  ─　　　　　　　　　　　　　　　　　　　　　　　　　.\n" +
                "　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　|___|　　　　　　　　　　　　　　　　　　　　　　　　　.\n" +
                "</line-height></size></color>";
        }
        #endregion
        #region アロー
        public static string ArrowLeft()
        {
            return "<line-height=100%><size=100%><color=#252122>\n \n \n \n \n" +
                "　　　　／　　　　　　　　　　　　　　　　　　　　　  　　　　　　　　　 \t\n" +
                "　　　／　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　\t\n" +
                "　　／　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　 　\t\n" +
                "　／　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　\t\n" +
                "<　─────────────────────　　　　　　　　　　　　　　　\t\n" +
                "　＼　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　\t\n" +
                "　　＼　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　\t\n" +
                "　　　＼　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　 \t\n" +
                "　　　　＼　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　\t\n";
        }
        public static string ArrowRight()
        {
            return "<line-height=100%><size=100%><color=#252122>\n \n \n \n \n" +
                "　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　 ＼　　　　\n" +
                "　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　＼　　　\n" +
                "　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　 　＼　　\n" +
                "　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　＼　\n" +
                "　　　　　　　　　　　　　　　─────────────────────　>　\n" +
                "　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　／\n" +
                "　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　／\n" +
                "　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　 ／\n" +
                "　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　／\n";
        }

        #endregion
        #region ビーム
        public static string BeamRight()
        {
            return "<line-height=100%><size=100%><color=#252122>\n \n \n \n \n \n" +
                "　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　　██████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████\n"
                ;
        }
        #endregion
        #endregion

        #region 文字列
        /// <summary>
        /// ちょっと使いやすくするための奴
        /// </summary>
        public static void SendMessage(this string str, byte sendTo)
        {
            Utils.SendMessage(str, sendTo);
        }

        /// <summary>
        /// <paramref name="splitLength"/>の単位で、<paramref name="str"/>を区切ります。<br/>
        /// また、文字の途中で区切られることはありません。
        /// </summary>
        /// <param name="splitLength">何文字単位で区切るか</param>
        public static List<string> SplitByLength(this string str, int splitLength = 4000)
        {
            var result = new List<string>();
            var cc = new StringBuilder();
            foreach (var l in str.Split(new[] { "\n" }, StringSplitOptions.None))
            {
                if (cc.Length + l.Length + 1 > splitLength)
                {
                    result.Add(cc.ToString().TrimEnd());
                    cc.Clear();
                }

                cc.AppendLine(l);
            }

            if (cc.Length > 0)
            {
                result.Add(cc.ToString().TrimEnd());
            }

            return result;
        }
        #endregion

        #region Get○○/Is○○
        public static bool Is(this PC player, PC player2)
        {
            var id = player?.PlayerId ?? 254;
            var di = player2?.PlayerId ?? 255;
            if (id == 254)
                Logger.Warn($"playerがnull!!", "UtilsF_Is");
            if (di == 255)
                Logger.Warn($"player2がnull!!", "UtilsF_Is");
            return id == di;
        }
        public static bool Is(this NetInfo player, NetInfo info)
        {
            var id = player?.PlayerId ?? 254;
            var di = info?.PlayerId ?? 255;
            if (id == 254)
                Logger.Warn($"playerがnull!!", "UtilsF_Is");
            if (di == 255)
                Logger.Warn($"infoがnull!!", "UtilsF_Is");
            return id == di;
        }
        public static bool Is(this PC player, NetInfo info)
        {
            var id = player?.PlayerId ?? 254;
            var di = info?.PlayerId ?? 255;
            if (id == 254)
                Logger.Warn($"playerがnull!!", "UtilsF_Is");
            if (di == 255)
                Logger.Warn($"infoがnull!!", "UtilsF_Is");
            return id == di;
        }
        public static bool Is(this NetInfo player, PC info)
        {
            var id = player?.PlayerId ?? 254;
            var di = info?.PlayerId ?? 255;
            if (id == 254)
                Logger.Warn($"playerがnull!!", "UtilsF_Is");
            if (di == 255)
                Logger.Warn($"infoがnull!!", "UtilsF_Is");
            return id == di;
        }

        public static bool IsHiraganaOrKanjiNameRole(this CustomRoles role)
            => role is CustomRoles.Snowman or
            CustomRoles.King or
            CustomRoles.Bakery or
            CustomRoles.Balancer or
            CustomRoles.Inspector or
            CustomRoles.ShrineMaiden or
            CustomRoles.FortuneTeller or
            CustomRoles.PonkotuTeller or
            CustomRoles.AmateurTeller or
            CustomRoles.WolfBoy;

        public static bool Is(this Vector2 pos, Vector2 pos2, float tolerance = 0.5f) => pos.GetDis(pos2) <= tolerance;
        public static bool Is(this Vector3 pos, Vector3 pos2, float tolerance = 0.5f) => pos.GetDis(pos2) <= tolerance;
        public static Vector2 GetPos(this PC player) => player.transform.position;
        public static Vector2 GetPos(this NetInfo player) => player.transform.position;
        public static Vector2 GetPos(this PlainShipRoom room) => room.transform.position;
        public static Vector2 GetPos(this Vent vent) => vent.transform.position;
        public static float GetX(this PC player) => player.transform.position.x;
        public static float GetX(this NetInfo player) => player.transform.position.x;
        public static float GetY(this PC player) => player.transform.position.y;
        public static float GetY(this NetInfo player) => player.transform.position.y;
        public static Vector2 GetLocalPos(this PC player) => new(player.transform.localPosition.x, player.transform.localPosition.y);
        public static Vector2 GetLocalPos(this NetInfo player) => new(player.transform.localPosition.x, player.transform.localPosition.y);
        public static float GetLocalX(this PC player) => player.transform.localPosition.x;
        public static float GetLocalX(this NetInfo player) => player.transform.localPosition.x;
        public static float GetLocalY(this PC player) => player.transform.localPosition.y;
        public static float GetLocalY(this NetInfo player) => player.transform.localPosition.y;
        public static string GetString(this string str) => Translator.GetString(str);
        public static string GetStringV2<T>(this T t) => Translator.GetString(t.ToString());
        public static string TryGetString(this string str) => Translator.TryGetString(str);
        public static string TryGetStringV2<T>(this T t) => Translator.TryGetString(t.ToString());
        public static PC GetPlayerControl(this NetInfo target) => target?.PlayerId.GetPlayerControl();
        public static PC GetPlayerControl(this ClientData client) => client?.Character;
        public static PC GetPlayerControl(this int playerId) => ((byte)playerId).GetPlayerControl();
        public static uint GetLevel(this PC player) => player.Data.PlayerLevel;
        public static PlayerOutfit GetDefaultOutfit(this PC player) => player.Data.Outfits[PlayerOutfitType.Default] ?? player.CachedPlayerData.Outfits[PlayerOutfitType.Default];
        public static PlayerOutfit GetNowOutfit(this PC player) => player.Data.Outfits[PlayerOutfitType.Shapeshifted];
        public static NetInfo GetNetworkedPlayerInfo(this PC target) => target?.Data ?? target?.CachedPlayerData;
        public static string GetMapName(this byte mapId) => mapId <= 5 ? ((CustomMapNames)mapId).ToString() : (SubmergedPatch.IsPluginLoaded ? "Submerged" : "Unknown");

        public static bool IsCanKillPlayer(this PC pc) => pc.IsNeutralKiller() || pc.GetCustomRole().IsImpostor();

        /// <summary>
        /// <paramref name="player"/>から一番 '近い' プレイヤーのIdを返します。
        /// </summary>
        public static byte GetNearestPlayer(this PC player)
        {
            var pos = player.GetPos();

            byte id = 254;
            float minDis = float.MaxValue;
            foreach (var pc in PlayerCatch.AllAlivePlayerControls)
            {
                if (pc.PlayerId == player.PlayerId) continue;
                float dis = pos.GetDis(pc);
                if (dis < minDis)
                {
                    minDis = dis;
                    id = pc.PlayerId;
                }
            }
            return id;
        }
        /// <summary>
        /// <paramref name="player"/>から一番 '近い' キルできるプレイヤーのIdを返します。
        /// </summary>
        public static byte GetNearestCanKillPlayer(this PC player)
        {
            var pos = player.GetPos();

            byte id = 254;
            float minDis = float.MaxValue;
            foreach (var pc in PlayerCatch.AllAlivePlayerControls)
            {
                if (pc.PlayerId == player.PlayerId) continue;

                if (!(pc.IsCanKillPlayer()))
                    continue;

                float dis = pos.GetDis(pc);
                if (dis < minDis)
                {
                    minDis = dis;
                    id = pc.PlayerId;
                }
            }
            return id;
        }
        /// <summary>
        /// <paramref name="player"/>から一番 '近い' インポスタープレイヤーのIdを返します。
        /// </summary>
        public static byte GetNearestImpPlayer(this PC player)
        {
            var pos = player.GetPos();

            byte id = 254;
            float minDis = float.MaxValue;
            foreach (var pc in PlayerCatch.AllAlivePlayerControls)
            {
                if (pc.PlayerId == player.PlayerId) continue;

                if (!(pc.GetCustomRole().IsImpostor()))
                    continue;

                float dis = pos.GetDis(pc);
                if (dis < minDis)
                {
                    minDis = dis;
                    id = pc.PlayerId;
                }
            }
            return id;
        }

        public static bool IsHost(this PC player) => player?.PlayerId == 0;
        /// <summary>プレイヤーが右向きかどうか判定</summary>
        /// <returns>右向きならtrue</returns>
        public static bool IsRightFacing(this PC player) => player.MyPhysics.FlipX;
        /// <summary>プレイヤーが左向きかどうか判定</summary>
        /// <returns>左向きならtrue</returns>
        public static bool IsLeftFacing(this PC player) => !player.MyPhysics.FlipX;
        /// <summary>
        /// <paramref name="p1"/>と<paramref name="p2"/>のxとyを比較して、同じかどうか確認します。
        /// </summary>
        public static bool IsSamePos(this PC p1, PC p2) => p1.GetX() == p2.GetX() && p1.GetY() == p2.GetY();
        /// <summary>
        /// 指定されたターゲットプレイヤーが、基準プレイヤーから見て正面（向いている方向）にいるかを判定します。<br/>
        /// 向き（右向きか左向き）を手動で指定することもできます。
        /// </summary>
        /// <param name="source">基準となるプレイヤー（向きの起点）</param>
        /// <param name="target">前方にいるかを判定するプレイヤー</param>
        /// <param name="isFacingRight">基準プレイヤーが右を向いているかどうかを指定します。<br/> null の場合は <paramref name="source"/> の現在の向きから自動判定されます。</param>
        /// <returns>
        /// <paramref name="target"/> が <paramref name="source"/> の前方（指定した向きの方向）にいれば true、それ以外は false。
        /// </returns>
        public static bool IsPlayerInDirection(this PC source, PC target, bool? isFacingRight = null)
        {
            if (source == null || source is null || target == null || target is null) return false;
            if (isFacingRight is null)
                isFacingRight = source.IsRightFacing();
            return (isFacingRight is true) ? target.GetX() < source.GetX() : target.GetX() > source.GetX();
        }
        /// <summary>
        /// </summary>
        /// <param name="centerY">基準となるプレイヤーのY座標</param>
        public static bool IsWithinVerticalRange(this PC target, float centerY, float radius)
        {
            float playerY = target.GetY();
            return Mathf.Abs(playerY - centerY) <= radius;
        }

        /// <summary>
        /// <paramref name="pc"/>の使用環境の推定フレーム数を返します。<br/>
        /// <paramref name="pc"/>の使用環境が不明だった場合、-1fを返します。
        /// </summary>
        /// <param name="pc">対象プレイヤー</param>
        /// <returns><paramref name="pc"/>の使用環境の推定フレーム数</returns>
        public static float GetFrameCount(this PC pc)
        {
            switch (pc.GetClient()?.PlatformData?.Platform)
            {
                case Platforms.StandaloneEpicPC:
                case Platforms.StandaloneSteamPC:
                case Platforms.StandaloneMac:
                case Platforms.StandaloneWin10:
                case Platforms.StandaloneItch:

                case Platforms.Switch:
                case Platforms.Xbox:
                case Platforms.Playstation:
                    return 60f;

                case Platforms.IPhone:
                case Platforms.Android:
                    return 30f;

                default: // Unknown
                    return -1f;
            }
        }

        public static CustomDeathReason GetCustomDeathReason(this PC player) => PlayerState.GetByPlayerId(player.PlayerId)?.DeathReason ?? CustomDeathReason.etc;

        /// <summary>
        /// 全ての死体を取得する。<br/>
        /// あんま頻繁に使いすぎないでね。
        /// </summary>
        public static List<DeadBody> GetAllDeadBodys() => FindObjectsOfType<DeadBody>().ToList();

        public static string GetRoleName(this PC player) => player?.GetCustomRole().GetStringV2();

        // Endless Host Roles様より
        public static bool IsLocalPlayer(this PC pc) => pc.PlayerId == PC.LocalPlayer.PlayerId;

        public static PC GetHost() => PlayerCatch.AllPlayerControls.FirstOrDefault(pc => pc.IsHost());
        /// <summary>
        /// プレイヤーの死因が<paramref name="reason"/>の死因かを確認します。
        /// </summary>
        public static bool CheckDeathReason(this PC player, CustomDeathReason reason) => player.GetCustomDeathReason() == reason;
        public static bool IsInWall(this PC player) => Physics2D.OverlapCircle(player.GetPos(), 0.2f) != null;
        /// <summary>
        /// 今の部屋のコードを返します。
        /// </summary>
        public static string GetRoomCode() => GameStates.IsLocalGame || GameStates.IsFreePlay || AmongUsClient.Instance == null ? "" : GameCode.IntToGameName(AmongUsClient.Instance.GameId).ToString();
        /// <summary>
        /// </summary>
        public static string GetServerName() => ServerManager.Instance.CurrentRegion.Name;
        /// 今の部屋のあるサーバー名を返します。
        public static float GetSpeed(this PC player) => Main.AllPlayerSpeed[player.PlayerId];
        public static float GetDis(this PC p1, PC p2) => Vector2.Distance(p1.GetPos(), p2.GetPos());
        public static float GetDis(this PC p, Vector2 pos) => Vector2.Distance(p.GetPos(), pos);
        public static float GetDis(this Vector2 pos, PC p) => Vector2.Distance(pos, p.GetPos());
        public static float GetDis(this Vector2 pos, Vector2 pos2) => Vector2.Distance(pos, pos2);
        public static float GetDis(this Vector3 pos, Vector3 pos2) => Vector3.Distance(pos, pos2);

        public static bool IsCloseToInteger(this float value, int target, float tolerance = 0.5f)
        {
            return MathF.Abs(value - target) <= tolerance;
        }

        public static PlayerState GetState(this PC player)
            => PlayerState.GetByPlayerId(player.PlayerId);

        public static (int imp, int mad, int crew, int neu, int addon) GetRoleCounts()
        {
            (int imp, int mad, int crew, int neu, int addon) roleCount = (0, 0, 0, 0, 0);
            if (!Options.IsLoaded || Options.CustomRoleSpawnChances == null || Options.CustomRoleCounts == null)
                return roleCount;

            // 集計なので順番は不要。Guidでのシャッフルはしない
            foreach (var role in RoleAssignManager.GetCandidateRoleList(10, true))
            {
                if (role.IsImpostor()) roleCount.imp++;
                if (role.IsMadmate()) roleCount.mad++;
                if (role.IsCrewmate()) roleCount.crew++;
                if (role.IsNeutral()) roleCount.neu++;
            }
            foreach (var subRole in CustomRolesHelper.AllAddOns)
            {
                var chance = subRole.GetChance();
                var count = subRole.GetCount();
                if (chance == 0) continue;
                roleCount.addon += count;
            }
            return roleCount;
        }
        #endregion

        #region Set○○
        public static void SetX(this Transform t, float x) => t.position = new(x, t.position.y, t.position.z);
        public static void SetY(this Transform t, float y) => t.position = new(t.position.x, y, t.position.z);
        public static void SetZ(this Transform t, float z) => t.position = new(t.position.x, t.position.y, z);
        #endregion

        #region Create○○
        public static PlayerOutfit CreateEmptyPlayerOutfit() =>
            new()
            {
                PlayerName = "",
                ColorId = 255,
                HatId = "",
                SkinId = "",
                PetId = "",
                VisorId = ""
            };

        /// <summary>
        /// <paramref name="player"/>の視界を返します。<br/>
        /// 不明な場合、-1fが返されます。
        /// </summary>
        public static float GetVision(this PC player)
        {
            var sender = GameOptionsSender.AllSenders.OfType<PlayerGameOptionsSender>().FirstOrDefault(sender => sender.player.PlayerId == player.PlayerId);
            if (sender == null) return -1f;
            return sender.BasedGameOptions.GetFloat(player.Data?.Role.Role.IsCrewmate() ?? false ? FloatOptionNames.CrewLightMod : FloatOptionNames.ImpostorLightMod);
        }
        #endregion

        #region RPC
        /// <summary>
        /// <paramref name="target"/>の外観を<paramref name="newOutfit"/>に変更します。
        /// </summary>
        /// <param name="target">外観を変更されるプレイヤー</param>
        /// <param name="newOutfit">変更後の外観</param>
        /// <param name="camoflageKyousei">カモフラージュ中でも強制的に外観を変えるか</param>
        /// <param name="inVentKyousei">ベントの中にいても強制的に外観を変えるか</param>
        public static void RpcSetSkin(this PC target, PlayerOutfit newOutfit, bool inVentKyousei = false, bool camoflageKyousei = false)
        {
            if ((!AmongUsClient.Instance.AmHost && !(Options.CommsCamouflage.GetBool() || inVentKyousei || camoflageKyousei))
            || GameStates.IsLobby
            || (target == null)
            || Camouflage.IsCamouflage && !camoflageKyousei
            || target.inVent && !inVentKyousei) return;

            if (Options.CurrentGameMode != CustomGameMode.Standard) return;

            var id = target.PlayerId;

            if (newOutfit.Compare(target.Data.DefaultOutfit) && (!camoflageKyousei || !inVentKyousei)) return;

            Logger.Info($"newOutfit={newOutfit.GetString()}", "RpcSetSkin");

            var sender = CustomRpcSender.Create(name: $"TohfSystems.RpcSetSkin({target.Data.GetLogPlayerName()})");

            target.SetColor(newOutfit.ColorId);
            sender.AutoStartRpc(target.NetId, (byte)RpcCalls.SetColor)
                .Write(target.Data.NetId)
                .Write(newOutfit.ColorId)
                .EndRpc();

            target.SetHat(newOutfit.HatId, newOutfit.ColorId);
            sender.AutoStartRpc(target.NetId, (byte)RpcCalls.SetHatStr)
                .Write(newOutfit.HatId)
                .Write(target.GetNextRpcSequenceId(RpcCalls.SetHatStr))
                .EndRpc();

            target.SetSkin(newOutfit.SkinId, newOutfit.ColorId);
            sender.AutoStartRpc(target.NetId, (byte)RpcCalls.SetSkinStr)
                .Write(newOutfit.SkinId)
                .Write(target.GetNextRpcSequenceId(RpcCalls.SetSkinStr))
                .EndRpc();

            target.SetVisor(newOutfit.VisorId, newOutfit.ColorId);
            sender.AutoStartRpc(target.NetId, (byte)RpcCalls.SetVisorStr)
                .Write(newOutfit.VisorId)
                .Write(target.GetNextRpcSequenceId(RpcCalls.SetVisorStr))
                .EndRpc();

            if (target.IsAlive() && !GameStates.CalledMeeting)
            {
                target.SetPet(newOutfit.PetId);
                sender.AutoStartRpc(target.NetId, (byte)RpcCalls.SetPetStr)
                    .Write("")
                    .Write(target.GetNextRpcSequenceId(RpcCalls.SetPetStr))
                    .EndRpc();
            }
            sender.SendMessage();
        }
        /// <summary>
        /// <paramref name="pc"/>のスピードを変更します。
        /// </summary>
        /// <param name="pc">対象プレイヤー</param>
        /// <param name="speed">変更後のスピード</param>
        /// <param name="insurance">保険を付けておくか<br/>trueの場合、追加で<see cref="ExtendedPC.SyncSettings(PC)"/>と<see cref="RPC.RpcSyncAllNetworkedPlayer(int)"/>を呼び出す。</param>
        public static void RpcChangeSpeed(this PC pc, float speed, bool insurance = false)
        {
            Main.AllPlayerSpeed[pc.PlayerId] = speed;
            pc.MarkDirtySettings();
            if (insurance)
            {
                pc.SyncSettings();
                RPC.RpcSyncAllNetworkedPlayer();
            }
        }
        /// <summary>
        /// <seealso cref="RpcChangeSpeed(PC, float, bool)"/>の 減算代入演算子(-=) 版
        /// </summary>
        public static void RpcEventDetachSpeed(this PC pc, float detachspeed, bool insurance = false)
        {
            Main.AllPlayerSpeed[pc.PlayerId] -= detachspeed;
            pc.MarkDirtySettings();
            if (insurance)
            {
                pc.SyncSettings();
                RPC.RpcSyncAllNetworkedPlayer();
            }
        }
        /// <summary>
        /// <seealso cref="RpcChangeSpeed(PC, float, bool)"/>の 加算代入演算子(+=) 版
        /// </summary>
        public static void RpcEventAttachSpeed(this PC pc, float attachspeed, bool insurance = false)
        {
            Main.AllPlayerSpeed[pc.PlayerId] += attachspeed;
            pc.MarkDirtySettings();
            if (insurance)
            {
                pc.SyncSettings();
                RPC.RpcSyncAllNetworkedPlayer();
            }
        }
        public static bool transplent;
        /// <summary>
        /// プレイヤーを透明にします。<br/>
        /// 透明化解除には<seealso cref="RpcAppear(PC)"/>を使います。
        /// </summary>
        // 参考: TownOfHost-Enhanced様
        public static void RpcTransparency(this PC target, byte ventId = 0)
        {
            if (target == null || target.Data == null) return;
            // プレイヤーがファントムか
            bool isPhantom = target.Data.RoleType is RoleTypes.Phantom;

            _ = new LateTask(() =>
            {
                if (!GameStates.IsInGame || target == null || ShipStatus.Instance == null) return;
                var vent = ShipStatus.Instance.AllVents.FirstOrDefault(v => v != null && v.Id == ventId);
                if (vent == null) return;
                var pos = target.GetPos();
                // ベントの位置へテレポート
                target.RpcSnapToForced(vent.transform.position);
                //target.MyPhysics.RpcExitVent(ventId);
                _ = new LateTask(() =>
                {
                    if (!GameStates.IsInGame || target == null || target.MyPhysics == null) return;
                    target.MyPhysics.RpcEnterVent(ventId);
                    _ = new LateTask(() =>
                    {
                        if (!GameStates.IsInGame || target == null || target.MyPhysics == null) return;
                        target.MyPhysics.RpcBootFromVentDesync(ventId);
                        _ = new LateTask(() =>
                        {
                            if (!GameStates.IsInGame || target == null) return;
                            target.RpcSnapToForced(pos, SendOption.Reliable);

                        }, 0.2f + 0.5f, "TohfSystems_RpcTransplensy TP");

                        if (isPhantom && target.IsModClient())
                            target.RpcVisualVanishDesync();

                    }, 0.8f, "TohfSystems_RpcTransplensy BootFromVentDesync");
                }, 0.1f, "TohfSystems_RpcTransplensy ExitVent wait");
            }, 0.4f);
        }
        /// <summary>
        /// 透明化を解除します。<br/>
        /// 透明化には<seealso cref="RpcTransparency(PC)"/>を使います。
        /// </summary>
        public static void RpcAppear(this PC target, byte ventId = 0)
        {
            bool isPhantom = target.Data.RoleType is RoleTypes.Phantom;
            var pos = target.GetPos();
            // ベントの位置へテレポート
            target.RpcSnapToForced(ShipStatus.Instance.AllVents.FirstOrDefault(v => v.Id == ventId).transform.position);
            //target.MyPhysics.RpcExitVent(ventId);
            _ = new LateTask(() =>
            {
                target.MyPhysics.RpcBootFromVent(ventId);
                _ = new LateTask(() =>
                {
                    target.RpcSnapToForced(pos); // もう見えてるからこれでいいよね！

                }, 0.05f + 0.5f, "TohfSystems_RpcAppear TP");
            }, 0.5f, "TohfSystems_RpcAppear BootFromVent");
            if (isPhantom && target.IsModClient())
                target.RpcVisualAppearDesync();
        }

        public static Dictionary<byte, float> Speeds;

        /// <summary>
        /// 全生存プレイヤーを動けなくします
        /// </summary>
        public static void RpcImmobilizeAllAlivePlayer()
        {
            if (Speeds == null)
                Speeds = new();

            foreach (var pc in PlayerCatch.AllAlivePlayerControls)
            {
                Speeds[pc.PlayerId] = pc.GetSpeed();
                pc.RpcChangeSpeed(Main.MinSpeed);
            }
        }
        /// <summary>
        /// 全生存プレイヤーを動けるようにします<br/>
        /// <b>使用する前に、必ず<seealso cref="RpcImmobilizeAllAlivePlayer"/>を使用すること。</b>
        /// </summary>
        public static void RpcMobilizeAllAlivePlayer(byte[] exclusions = null)
        {
            foreach (var pc in PC.AllPlayerControls.ToArray().Where(p => p != null && p.IsAlive() && p.PlayerId <= 15 && exclusions?.Contains(p.PlayerId) == false))
            {
                pc.RpcChangeSpeed(Speeds[pc.PlayerId]);
            }
            if (exclusions == null)
                Speeds.Clear();
        }

        // 参考: https://github.com/Yumenopai/TownOfHost_Y/blob/main/Roles/Neutral/Y/DarkHide.cs#L79-L86
        public static void CauseSabotage(SystemTypes type)
        {
            foreach (var pc in PlayerCatch.AllPlayerControls)
            {
                if (pc.Data.Disconnected) continue;
                MessageWriter messageWriter = AmongUsClient.Instance.StartRpcImmediately(ShipStatus.Instance.NetId, (byte)RpcCalls.UpdateSystem, SendOption.Reliable, pc.GetClientId());
                messageWriter.Write((byte)type);
                messageWriter.WriteNetObject(pc);
                AmongUsClient.Instance.FinishRpcImmediately(messageWriter);
            }
        }
        #endregion

        #region DesyncRPC
        private static void SendDesyncRpc(uint netId, RpcCalls calls, SendOption opt, int clientId, Action<MessageWriter> actn)
        {
            MessageWriter writer = AmongUsClient.Instance.StartRpcImmediately(netId, (byte)calls, opt, clientId);
            actn?.Invoke(writer);
            AmongUsClient.Instance.FinishRpcImmediately(writer);
        }
        /// <summary>
        /// 非同期でCheckMurderを送ります。
        /// </summary>
        public static void RpcCheckMurderDesync(this PC killer, PC target, SendOption opt = SendOption.None)
        {
            SendDesyncRpc(killer.NetId, RpcCalls.CheckMurder, opt, killer.GetClientId(), w =>
            {
                w.WritePacked(target.NetId);
            }
            );
        }
        /// <summary>
        /// 非同期でキルします。<br/>
        /// 死体はkiller視点でのみ残ります。<br/>
        /// キルモーションも出ません。
        /// </summary>
        public static void RpcMurderPlayerDesyncAsKiller(this PC killer, PC target, SendOption opt = SendOption.None)
        {
            SendDesyncRpc(killer.NetId, RpcCalls.MurderPlayer, opt, killer.GetClientId(), w =>
            {
                w.WritePacked(target.NetId);
                w.Write(true);
            }
            );
        }
        /// <summary>
        /// 非同期でキルします。<br/>
        /// 死体はtarget視点でのみ残ります。<br/>
        /// キルモーションは出てしまいます。
        /// </summary>
        public static void RpcMurderPlayerDesyncAsTarget(this PC target, SendOption opt = SendOption.None)
        {
            SendDesyncRpc(target.NetId, RpcCalls.MurderPlayer, opt, target.GetClientId(), w =>
            {
                w.WritePacked(target.NetId);
                w.Write(true);
            }
            );
        }
        /// <summary>
        /// 非同期でキルします。<br/>
        /// 死体はkiller視点でのみ残ります。<br/>
        /// キルモーションは出ません。
        /// </summary>
        public static void RpcMurderPlayerDesyncAsNetTarget_ClientKiller(this PC killer, PC target, SendOption opt = SendOption.None)
        {
            SendDesyncRpc(target.NetId, RpcCalls.MurderPlayer, opt, killer.GetClientId(), w =>
            {
                w.WritePacked(target.NetId);
                w.Write(true);
            }
            );
        }

        /// <summary>
        /// プレイヤーを半透明(バニッシュの奴)にします。<br/>
        /// 他プレイヤー視点からは煙が見えません。<br/>
        /// また、ターゲットがキラーだった場合キルパーティクルも普通に出ます。<br/><br/>
        /// 半透明解除には<seealso cref="RpcVisualAppearDesync(PC)"/>を使います
        /// </summary>
        public static void RpcVisualVanishDesync(this PC target)
        {
            SendDesyncRpc(target.NetId, RpcCalls.StartVanish, SendOption.None, target.GetClientId(), w => { });
        }
        /// <summary>
        /// <paramref name="target"/>に、ファントムの煙を見せます。<br/>
        /// 全員から見えます。
        /// </summary>
        public static void RpcShowVanishSmoke(this PC target)
        {
            target.ContinueVanish();
        }
        /// <summary>
        /// プレイヤーを半透明な状態から普通の状態にします。<br/>
        /// 他プレイヤー視点からは煙が見えません。<br/><br/>
        /// 半透明化には<seealso cref="RpcVisualVanishDesync(PC)"/>を使います
        /// </summary>
        public static void RpcVisualAppearDesync(this PC target)
        {
            SendDesyncRpc(target.NetId, RpcCalls.StartAppear, SendOption.None, target.GetClientId(), w => { });
        }

        /// <summary>
        /// 非同期でプレイヤーをベントから追い出します。<br/>
        /// 他プレイヤーからはプレイヤーはベントに入っている判定です。
        /// </summary>
        public static void RpcBootFromVentDesync(this PlayerPhysics physics, byte ventId)
        {
            SendDesyncRpc(physics.NetId, RpcCalls.BootFromVent, SendOption.None, physics.myPlayer.GetClientId(), w =>
            {
                w.Write(ventId);
            }
            );
        }

        /// <summary>
        /// 非同期でベントから出ます。
        /// </summary>
        public static void RpcExitVentDesync(this PC player, PC seer, byte ventId)
        {
            SendDesyncRpc(player.MyPhysics.NetId, RpcCalls.ExitVent, SendOption.None, seer.GetClientId(), w =>
            {
                w.Write(ventId);
            }
            );
        }

        public static void RpcEnterVentDesync(this PC player, PC seer, byte ventId)
        {
            SendDesyncRpc(player.MyPhysics.NetId, RpcCalls.EnterVent, SendOption.None, seer.GetClientId(), w =>
            {
                w.Write(ventId);
            });
        }

        public static void RpcSetSkinDeync(this PC target, PC seer, NetInfo.PlayerOutfit outfit, bool Nomal = false)
        {
            if (Options.firstturnmeeting && MeetingStates.FirstMeeting) return;
            if (GameStates.IsLobby) return;

            byte Color = (byte)outfit.ColorId;

            if (seer.PlayerId == PC.LocalPlayer.PlayerId)
            {
                target.SetColor(Color);
                if (Nomal)
                {
                    target.SetSkin(outfit.SkinId, Color);
                    target.SetHat(outfit.HatId, Color);
                    target.SetVisor(outfit.VisorId, Color);
                    target.SetPet(outfit.PetId, Color);
                    return;
                }
            }
            var sender = CustomRpcSender.Create("TohfSystems_DChengeColor", SendOption.Reliable);
            sender.StartMessage(seer.GetClientId());

            sender.StartRpc(target.NetId, RpcCalls.SetColor)
            .Write(target.Data.NetId)
            .Write(Color)
            .EndRpc();

            if (Nomal)
            {
                sender.StartRpc(target.NetId, RpcCalls.SetHatStr)
                .Write(outfit.HatId)
                .Write(target.GetNextRpcSequenceId(RpcCalls.SetHatStr))
                .EndRpc();
                sender.StartRpc(target.NetId, RpcCalls.SetSkinStr)
                .Write(outfit.SkinId)
                .Write(target.GetNextRpcSequenceId(RpcCalls.SetSkinStr))
                .EndRpc();
                sender.StartRpc(target.NetId, RpcCalls.SetVisorStr)
                .Write(outfit.VisorId)
                .Write(target.GetNextRpcSequenceId(RpcCalls.SetVisorStr))
                .EndRpc();
                sender.StartRpc(target.NetId, RpcCalls.SetPetStr)
                .Write(outfit.PetId)
                .Write(target.GetNextRpcSequenceId(RpcCalls.SetPetStr))
                .EndRpc();
            }
            sender.EndMessage();
            sender.SendMessage();
        }

        public static void ShapeShiftDesync(this PC player, PC target, bool animate)
        {
            SendDesyncRpc(player.MyPhysics.NetId, RpcCalls.Shapeshift, SendOption.None, player.GetClientId(), w =>
            {
                w.WritePacked(target.NetId);
                w.Write(animate);
            }
            );
        }
        /// <summary>
        /// <paramref name="player"/>視点にのみ通信サボを起こします。
        /// </summary>
        public static void CauseCommsDesync(this PC player)
        {
            player.RpcDesyncUpdateSystem(SystemTypes.Comms, 128);
        }
        /// <summary>
        /// <paramref name="player"/>視点でのみ通信サボを直します
        /// </summary>
        public static void FixingCommsDesync(this PC player)
        {
            var sender = CustomRpcSender.Create("FixingCommsDesync", SendOption.None);
            sender.AutoStartRpc(ShipStatus.Instance.NetId, RpcCalls.UpdateSystem, player.GetClientId())
                    .Write((byte)SystemTypes.Comms)
                    .WriteNetObject(player)
                    .Write((byte)16)
                    .EndRpc();

            if (Main.NormalOptions.MapId is 1 or 5)
            {
                sender.AutoStartRpc(ShipStatus.Instance.NetId, RpcCalls.UpdateSystem, player.GetClientId())
                        .Write((byte)SystemTypes.Comms)
                        .WriteNetObject(player)
                        .Write((byte)17)
                        .EndRpc();
            }

            sender.EndMessage();
            sender.SendMessage();
        }
        public static void CauseElectricalDesync(this PC player)
        {
            player.RpcDesyncUpdateSystem(SystemTypes.Electrical, 128);
        }
        public static void FixingElectricalDesync(this PC player)
        {
            var sender = CustomRpcSender.Create("Reset", Hazel.SendOption.None);
            sender.AutoStartRpc(ShipStatus.Instance.NetId, RpcCalls.UpdateSystem, player.GetClientId())
                    .Write((byte)SystemTypes.Electrical)
                    .WriteNetObject(player)
                    .Write((byte)16)
                    .EndRpc();

            if (Main.NormalOptions.MapId is 1 or 5)
            {
                sender.AutoStartRpc(ShipStatus.Instance.NetId, RpcCalls.UpdateSystem, player.GetClientId())
                        .Write((byte)SystemTypes.Electrical)
                        .WriteNetObject(player)
                        .Write((byte)17)
                        .EndRpc();
            }

            sender.EndMessage();
            sender.SendMessage();
        }

        public static void StartMeetingDesync(this PC pc)
        {
            SendDesyncRpc(pc.NetId, RpcCalls.ReportDeadBody, SendOption.None, pc.GetClientId(), w =>
            {
                w.WriteNetObject(pc.Data ?? pc.CachedPlayerData);
            });
        }

        public static void CloseMeetingDesync(this PC pc)
        {
            SendDesyncRpc(pc.NetId, RpcCalls.CloseMeeting, SendOption.None, pc.GetClientId(), w =>
            {

            });
        }

        #endregion

        #region 設定
        public enum OptsF
        {
            OneGameMaximumSkillUsages,
            OneMeetingMaximumSkillUsages,
            OneRoundMaximumSkillUsages,
            KillCooldown,
            AdvancedSettings,
            UsingPetPhantom,
            UsingPetShape,
            UsingPetVent,
            ShowNoRandomKillNotice
        }

        static FloatValueRule killcd = new(0f, 180f, 0.5f);
        static IntegerValueRule skillMax = new(1, 99, 1);
        static FloatValueRule skillcd = new(0f, 180f, 0.5f);
        static IntegerValueRule count = new(0, 8, 1);
        static FloatValueRule duration = new(0f, 30f, 0.1f);
        static FloatValueRule limit = new(20f, 300f, 5f);
        /// <summary>0f, 180f, 0.5f</summary>
        public static OptionItem KillCdOpt(SimpleRoleInfo RoleInfo, byte IdOffSet, float defoValue = 30f, OptionItem parent = null)
            => FloatOptionItem.Create(RoleInfo, IdOffSet, OptsF.KillCooldown, killcd, defoValue, false, parent).SetValueFormat(OptionFormat.Seconds);

        /// <summary>1, 20, 1</summary>
        public static OptionItem SkillMaximumCountsOpt_Game(SimpleRoleInfo RoleInfo, byte IdOffSet, byte defoValue = 3, Enum name = null, OptionItem parent = null, bool infinity = true)
            => IntegerOptionItem.Create(RoleInfo, IdOffSet, name ?? OptsF.OneGameMaximumSkillUsages, skillMax, defoValue, false, parent).SetValueFormat(OptionFormat.Times).SetZeroNotation(infinity ? OptionZeroNotation.Infinity : OptionZeroNotation.None);

        /// <summary>1, 20, 1</summary>
        public static OptionItem SkillMaximumCountsOpt_Meeting(SimpleRoleInfo RoleInfo, byte IdOffSet, byte defoValue = 1, Enum name = null, OptionItem parent = null, bool infinity = true)
            => IntegerOptionItem.Create(RoleInfo, IdOffSet, name ?? OptsF.OneMeetingMaximumSkillUsages, skillMax, defoValue, false, parent).SetValueFormat(OptionFormat.Times).SetZeroNotation(infinity ? OptionZeroNotation.Infinity : OptionZeroNotation.None);

        /// <summary>1, 20, 1</summary>
        public static OptionItem SkillMaximumCountsOpt_Round(SimpleRoleInfo RoleInfo, byte IdOffSet, byte defoValue = 1, Enum name = null, OptionItem parent = null, bool infinity = true)
            => IntegerOptionItem.Create(RoleInfo, IdOffSet, name ?? OptsF.OneRoundMaximumSkillUsages, skillMax, defoValue, false, parent).SetValueFormat(OptionFormat.Times).SetZeroNotation(infinity ? OptionZeroNotation.Infinity : OptionZeroNotation.None);

        /// <summary>0f, 180f, 1f</summary>
        public static OptionItem SkillCdOpt(SimpleRoleInfo RoleInfo, byte IdOffSet, Enum name, float defoValue = 30f, OptionItem parent = null)
            => FloatOptionItem.Create(RoleInfo, IdOffSet, name, skillcd, defoValue, false, parent).SetValueFormat(OptionFormat.Seconds);

        /// <summary>0, 8, 1</summary>
        public static OptionItem CountOpt(SimpleRoleInfo info, byte offset, Enum name, byte defo, OptionFormat format = OptionFormat.Times, OptionItem parent = null)
            => IntegerOptionItem.Create(info, offset, name, count, defo, false, parent).SetValueFormat(format);

        public static OptionItem BoolOpt(SimpleRoleInfo info, byte offset, Enum name, bool defo, OptionItem parent = null)
            => BooleanOptionItem.Create(info, offset, name, defo, false, parent);
        /// <summary>0f, 30f, 0.1f</summary>
        public static OptionItem DurationOpt(SimpleRoleInfo info, byte offset, Enum name, float defo = 30f, OptionItem parent = null)
            => FloatOptionItem.Create(info, offset, name, duration, defo, false, parent).SetValueFormat(OptionFormat.Seconds);
        /// <summary>20f, 300f, 5f</summary>
        public static OptionItem LimitOpt(SimpleRoleInfo info, byte offset, Enum name, float defo, OptionFormat? valFormat = null, OptionItem parent = null)
            => FloatOptionItem.Create(info, offset, name, limit, defo, false, parent).SetValueFormat(valFormat ?? OptionFormat.Seconds);

        public static OptionItem SetupShowNoRandomKillNoticeOption(SimpleRoleInfo info, byte offset, OptionItem parent = null)
            => BoolOpt(info, offset, OptsF.ShowNoRandomKillNotice, false, parent);

        #endregion

        #region 配列/リスト/Dictionary
        /// <summary>
        /// 配列から<paramref name="item"/>を削除した新しい配列を作成し、それを返します。
        /// </summary>
        public static T[] RemoveItem<T>(this T[] array, T item) => array.Where(x => !EqualityComparer<T>.Default.Equals(x, item)).ToArray();
        public static T[] RemoveItems<T>(this T[] array, T[] items) => array.Where(x => !items.Contains(x)).ToArray();
        public static void Shuffle<T>(ref List<T> list)
        {
            int count = list.Count;
            while (count > 1)
            {
                count--;
                int k = IRandom.Instance.Next(count + 1);
                (list[k], list[count]) = (list[count], list[k]);
            }
        }
        #endregion

        #region その他

        public static string GetAutoPromo()
        {
            return "";
            /*
            StringBuilder sb = new();
            sb.Append(GetRoomCode()); // ルームコード
            sb.AppendLine("^");
            _ = (Options.Ap_IncludesVersion.GetBool())
                ? sb.Append($"v.{Main.PluginVersion}")
                : sb.Append($"");

            var id = Main.NormalOptions.MapId;
            string nowMapName = id is (byte)CustomMapNames.Skeld ? "Skeld" : id is (byte)CustomMapNames.MiraHQ ? "MiraHQ" : id is (byte)CustomMapNames.Polus ? "Polus" : id is (byte)CustomMapNames.Airship ? "Airship" : id is (byte)CustomMapNames.Fungle ? "Fungle" : id is (byte)CustomMapNames.Dleks ? "Dleks" : "";
            _ = (Options.Ap_IncludesMapName.GetBool())
                ? sb.Append($"\n{nowMapName}")
                : sb.Append($"");

            _ = (Options.Ap_IncludesHostName.GetBool())
                ? sb.Append($"\n{GetHost().GetRealName().RemoveHtmlTags()}の部屋")
                : sb.Append("");

            _ = (PresetOptionItem.Preset.Name.Contains("闇鍋") || Options.Ap_IncludesYaminabe.GetBool()) // プリセット名に闇鍋が含まれるか設定がオンなら闇鍋と追加
                ? sb.Append("\n闇鍋")
                : sb.Append("");

            _ = (Options.Ap_IncludesServer.GetBool())
                ? sb.Append('\n' + GetServerName())
                : sb.Append("");

            _ = (Main.IsPrivateFork)
                ? sb.Append("\n**TOH-Fのプライベートフォーク**")
                : sb.Append("");

#if DEBUG
            sb.Append("\nデバッグビルド");
#endif

            return sb.ToString();
            */
        }

        private static string[] levelBugCodes = [
                "ASPG",
                "AUTG",
                "BIRG",
                "BEPG",
                "BXEG",
                "CNRG",
                "DCPG",
                "DTEG",
                "DNPG",
                "DYPG",
                "ECPG",
                "EDLG",
                "EJTG",
                "EPPG",
                "ETPG",
                "EWTG",
                "EXEG",
                "FBYG",
                "FJTG",
                "FLTG",
                "GEPG",
                "GMTG",
                "GUTG",
                "GYTG",
                "GWLG",
                "HBYG",
                "HLEG",
                "HMLG",
                "HVTG",
                "IAPG",
                "IBLG",
                "IEYG",
                "IGPG",
                "IIPG",
                "IUTG",
                "JDPG",
                "JDTG",
                "JJLG",
                "JNLG",
                "JWEG",
                "JZYG",
                "KCPG",
                "KGYG",
                "KHPG",
                "KVYG",
                "LKLG",
                "LFTG",
                "LMYG",
                "LXPG",
                "MKPG",
                "MPYG",
                "NBPG",
                "NITG",
                "NTTG",
                "OOYG",
                "PFLG",
                "PFYG",
                "PNTG",
                "POYG",
                "PREG",
                "PYTG",
                "QCYG",
                "QILG",
                "QPLG",
                "QPPG",
                "QSPG",
                "QVYG",
                "RAPG",
                "RFTG",
                "RMPG",
                "RTYG",
                "RXTG",
                "SBTG",
                "SOTG",
                "TFYG",
                "TMLG",
                "TMRG",
                "TOLG",
                "VCPG",
                "VKTG",
                "VGYG",
                "WCLG",
                "WULG",
                "WVPG",
                "XXPG",
                "XJPG",
                "XUTG",
                "XWTG",
                "XZLG",
                "YBTG",
                "YELG",
                "YGLG",
                "YNYG",
                "YRPG",
                "ZATG"
];
        public static string checkLevelBugResult = "";

        public static bool CheckLevelBugRoom()
        {
            string c = GetRoomCode();

            var result = levelBugCodes.FirstOrDefault(code => c.Contains(code));

            checkLevelBugResult = result ?? "";

            return result != null;
        }

        public static readonly string TOHK = "TO" + "H-K";
        public static readonly string TOH_K = "TO" + "H_K";
        public static readonly string TownOfHostK = 'T' + "ownOfHost-K";
        public static readonly string TownOfHost_K = 'T' + "ownOfHost_K";
        public static readonly string TOHK_Color = '#' + "00c1ff";

        /// <summary>
        /// <seealso cref="MessageWriter"/>をSendOrDisconnectしてRecycleします
        /// </summary>
        public static void SendMessage(this MessageWriter writer)
        {
            AmongUsClient.Instance.SendOrDisconnect(writer);
            writer.Recycle();
        }
        /// <summary>
        /// <seealso cref="MessageWriter"/>をSendOrDisconnectしてRecycleします。
        /// Recycleは必ず行われます。
        /// </summary>
        public static void TrySendMessage(this MessageWriter writer)
        {
            try
            {
                AmongUsClient.Instance.SendOrDisconnect(writer);
            }
            finally
            {
                writer.Recycle();
            }
        }

        public static void ColorFlash(this PC player, Color color, bool force = false)
        {
            if (!player.IsLocalPlayer())
            {
                player.KillFlash();
                return;
            }
            //キルフラッシュ(ブラックアウト+リアクターフラッシュ)の処理
            bool ReactorCheck = Utils.IsActive(Utils.GetCriticalSabotageSystemType());

            var Duration = Options.KillFlashDuration.GetFloat();
            if (ReactorCheck) Duration += 0.2f; //リアクター中はブラックアウトを長くする

            //実行
            var state = PlayerState.GetByPlayerId(player.PlayerId);
            if (!force) state.IsBlackOut = true; //ブラックアウト
            if (player.PlayerId == 0 && !force)
            {
                Utils.FlashColor(color);
            }
            else if (!ReactorCheck) player.ReactorFlash(0f); //リアクターフラッシュ
            player.MarkDirtySettings();
            _ = new LateTask(() =>
            {
                state.IsBlackOut = false; //ブラックアウト解除
                player.MarkDirtySettings();
            }, Options.KillFlashDuration.GetFloat(), "RemoveKillFlash");
        }

        /// <summary>
        /// リア充(ラバーズ組)を爆破(削除)します。<br/>
        /// </summary>
        public static void ExplosionLovers(this PC player)
        {
            var loverRole = player.GetLoverRole();
            player.GetState()?.RemoveSubRole(loverRole);
            PlayerCatch.AllAlivePlayerControls.FirstOrDefault(p => p.Is(loverRole))?.GetState().RemoveSubRole(loverRole); // 同じラバーズ役が2組いた場合なんて知らない
        }

        // これは一体?
        static List<string> Pun_Jp = new()
        {
            "布団が吹っ飛んだ",
            "猫が寝ころんだ",
            "チーターが落っこちーたー",
            "アルミ缶の上にあるミカン",
            "トイレにいっといれ",
            "電話に出んわ",
            "皿がサラサラ",
            "上にうぇーい",
            "お金はおっかねー",
            "カエルが帰る",
            "カレーは辛ぇ",
            "希ガスな気がする",
            "<#ff1919>ピーラー</color>のピラフ(?)",
            "クルーが狂う",
            "喋るシャベル",
            "校長は今日も絶好調",
            "ライオンの暗い音楽"
        };

        public static string GetPun()
        {
            if (TranslationController.InstanceExists && TranslationController.Instance.currentLanguage.languageID == SupportedLangs.Japanese)
                return Pun_Jp[IRandom.Instance.Next(0, Pun_Jp.Count)];

            return "you are using an unsupported language.";
        }

        public static void RandomChangeMenuText()
        {
            int rect = IRandom.Instance.Next(1, 101);

            if (rect < 35)
                GameSettingMenuChangeTabPatch.meg = GetString("ModSettingInfo0");
            else if (rect < 40)
                GameSettingMenuChangeTabPatch.meg = GetString("ModSettingInfo11");
            else if (rect < 50)
                GameSettingMenuChangeTabPatch.meg = GetString("ModSettingInfo10");
            else if (rect < 60)
                GameSettingMenuChangeTabPatch.meg = GetString("ModSettingInfo1");
            else if (rect < 70)
                GameSettingMenuChangeTabPatch.meg = GetString("ModSettingInfo2");
            else if (rect < 80)
                GameSettingMenuChangeTabPatch.meg = GetString("ModSettingInfo3");
            else if (rect < 90)
                GameSettingMenuChangeTabPatch.meg = GetString("ModSettingInfo4");
            else if (rect < 94)
                GameSettingMenuChangeTabPatch.meg = GetString("ModSettingInfo5");
            else if (rect < 97)
                GameSettingMenuChangeTabPatch.meg = GetString("ModSettingInfo6");
            else if (rect < 99)
                GameSettingMenuChangeTabPatch.meg = GetString("ModSettingInfo7");
            else if (rect < 100)
                GameSettingMenuChangeTabPatch.meg = GetString("ModSettingInfo8");
            else
                GameSettingMenuChangeTabPatch.meg = GetString("ModSettingInfo9");
        }

        public static void ShowSlotRoles(byte target = 255)
        {
            // 説明
            StringBuilder sb = new($"<size=105%>{"SlotRoleDesc".GetString()}</size>\n");
            byte loop = 0;
            foreach (var slot in SlotRoleAssign.SlotRoles)
            {
                loop++;
                if ((slot.AssignOption?.Selections?.Count ?? 0) <= 0) continue;
                if (slot.AssignOption.Selections.Keys == null) continue;
                if ((slot.AssignOption.Selections.Keys.Count) <= 0) continue;
                // グループ番号
                sb.AppendLine("<size=60%>———————————————————————————————————</size>");
                sb.AppendLine($"<size=80%>{$"SlotRole{loop}".GetString()}</size>");
                sb.Append("<size=60%><color=#888888>");
                // 役職
                foreach (var role in
                    slot.AssignOption.Selections.Keys // スロット設定の設定された役職一覧
                    )
                {
                    sb.AppendLine($"・{UtilsRoleText.GetRoleColorAndtext(role)}</color>");
                }
            }
            sb.AppendLine("———————————————————————————————————");
            Utils.SendMessage(sb.ToString(), target, $"<color=#efd87f>{"SlotRoleTitle".GetString()}</color>", checkl: true);
        }

        public static List<Component> GetAllComponents(this GameObject obj) => obj.GetComponents<Component>().ToList();
        public static void LogAllComponents(this GameObject obj)
        {
            foreach (var cmp in obj.GetComponents<Component>())
            {
                Logger.Info($"{obj.name}: {cmp.GetIl2CppType().Name}", "UtilsF");
            }
        }
        #endregion

        #region 試験的
        private static Dictionary<byte, byte> PlayerAddTasks;
        private static Dictionary<byte, byte> PlayerAddTasksNotation; // 表示用
        // 参考: https://github.com/Gurge44/EndlessHostRoles/blob/main/Roles/Impostor/Capitalism.cs
        // 参考: Workhorse.cs
        /// <summary>
        /// プレイヤーにタスクを追加します。<br/>
        /// 実際に追加されるタイミングは、次のタスクを完了した時です。
        /// </summary>
        /// <param name="pc">ターゲット</param>
        /// <param name="count">増やす個数</param>
        /// <param name="updateImmediately">即座に表示を更新するかどうか</param>
        public static void AddTask(this PC pc, byte count, bool updateImmediately = true)
        {
            if (!GameStates.IsInTask || !UtilsTask.HasTasks(pc.GetNetworkedPlayerInfo()) || pc == null) return;

            Logger.Info($"{pc.GetRealName()}にタスクを{count}個増やします", "UtilsF");

            if (PlayerAddTasks.ContainsKey(pc.PlayerId))
                PlayerAddTasks[pc.PlayerId] += count;
            else
                PlayerAddTasks.Add(pc.PlayerId, count);

            if (updateImmediately)
            {
                Logger.Info($"表示を更新します", "UtilsF");

                if (PlayerAddTasksNotation.ContainsKey(pc.PlayerId))
                    PlayerAddTasksNotation[pc.PlayerId] += count;
                else
                    PlayerAddTasksNotation.Add(pc.PlayerId, count);
            }
        }

        /// <summary>
        /// 追加タスクを適用します。<br/>
        /// </summary>
        public static bool AddTaskSystem(PC pc)
        {
            if (PlayerAddTasks.TryGetValue(pc.PlayerId, out byte count))
            {
                var state = pc.GetPlayerTaskState();
                var pState = pc.GetState();

                state.AllTasksCount += count;
                pc.Data.RpcSetTasks(new Il2CppStructArray<byte>(0)); // 再配布
                pc.SyncSettings();
                UtilsNotifyRoles.NotifyRoles();
                PlayerAddTasks.Remove(pc.PlayerId);
                PlayerAddTasksNotation.Remove(pc.PlayerId);
                Logger.Info($"{pc.Data.GetLogPlayerName()}の追加タスク適用完了", "UtilsF");
                return false;
            }
            return true;
        }
        public static byte GetUnappliedAddTaskCount(this PC pc) => PlayerAddTasks.ContainsKey(pc.PlayerId) ? PlayerAddTasks[pc.PlayerId] : (byte)0;
        public static byte GetPlayerAddTasksNotationCount(this PC pc) => PlayerAddTasksNotation.ContainsKey(pc.PlayerId) ? PlayerAddTasksNotation[pc.PlayerId] : (byte)0;

        /*
        public static void FinTask(this PC pc, uint taskId)
        {
            _ = new LateTask(() =>
            {
                Logger.Info($"{pc.PlayerId}の{taskId}タスクを終わらせます", "UtilsF");

                if (pc.IsLocalPlayer())
                    pc.RpcCompleteTask(taskId);

                foreach (var sendto in PlayerCatch.AllAlivePlayerControls)
                {
                    if (sendto.IsHost()) continue;
                    var writer = AmongUsClient.Instance.StartRpcImmediately(pc.NetId, (byte)RpcCalls.CompleteTask, SendOption.Reliable, sendto.GetClientId());
                    writer.Write(taskId);
                    writer.SendMessage();
                }

            }, 0.5f + Main.LagTime, $"FinTask_{pc.GetRealName()}_{taskId}");
        }
        */
        #endregion
    }
}