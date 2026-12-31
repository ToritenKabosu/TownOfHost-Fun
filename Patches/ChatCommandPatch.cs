using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using AmongUs.Data;
using AmongUs.GameOptions;
using Assets.CoreScripts;
using HarmonyLib;
using Hazel;
using InnerNet;
using TownOfHost.Modules;
using TownOfHost.Modules.ChatManager;
using TownOfHost.Patches;
using TownOfHost.Roles.AddOns.Common;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Descriptions;
using TownOfHost.Roles.Impostor;
using TownOfHost.Roles.Neutral;
using UnityEngine;
using static TownOfHost.PlayerCatch;
using static TownOfHost.Translator;
using static TownOfHost.Utils;
using static TownOfHost.UtilsGameLog;
using static TownOfHost.UtilsRoleInfo;
using static TownOfHost.UtilsRoleText;
using static TownOfHost.UtilsShowOption;

namespace TownOfHost
{
    [HarmonyPatch(typeof(ChatController), nameof(ChatController.SendChat))]
    class ChatCommands
    {
        public static List<string> ChatHistory = new();
        public static Dictionary<CustomRoles, string> roleCommands;
        public static bool Prefix(ChatController __instance)
        {
            __instance.timeSinceLastMessage = 3f;
            if (ChatManager.IsForceSend) return false;

            // クイックチャットなら横流し
            if (__instance.quickChatField.Visible) return true;

            // 入力欄に何も書かれてなければブロック
            if (__instance.freeChatField.textArea.text == "")
            {
                return false;
            }
            if (UrlFinder.TryFindUrl(__instance.freeChatField.textArea.text.ToCharArray(), out int _, out int _))
            {
                __instance.AddChatWarning(DestroyableSingleton<TranslationController>.Instance.GetString(StringNames.FreeChatLinkWarning));
                __instance.timeSinceLastMessage = 3f;
                __instance.freeChatField.textArea.Clear();
                return false;
            }
            var player = PlayerControl.LocalPlayer;
            var text = __instance.freeChatField.textArea.text;
            if (ChatHistory.Count == 0 || ChatHistory[^1] != text) ChatHistory.Add(text);
            ChatControllerUpdatePatch.CurrentHistorySelection = ChatHistory.Count;
            string[] args = text/*.ToLower()*/.Split(' ');
            var canceled = false;
            var cancelVal = "";
            Logger.Info(text, "SendChat");

            ChatManager.SendMessage(PlayerControl.LocalPlayer, text);

            if (text.StartsWith("/") && !text.Contains("cmd"))
            {
                SendMessage(GetString("Error.CommandFailed"), PlayerControl.LocalPlayer.PlayerId);
                if (DebugModeManager.AmDebugger && GameStates.IsLocalGame)
                {
                    canceled = true;
                    cancelVal = "/cmd " + text;
                }
            }
            if (text.StartsWith("/cmd")) canceled = true;

            if (args[0] != "/cmd" || args.Length <= 1)
            {
                if (canceled)
                {
                    Logger.Info("Command Canceled", "ChatCommand");
                    __instance.freeChatField.textArea.Clear();
                    __instance.freeChatField.textArea.SetText(cancelVal);
                }
                if (ChatControllerUpdatePatch.IsQuickChatOnly)
                {
                    canceled = true;
                    __instance.freeChatField.textArea.Clear();
                    __instance.freeChatField.textArea.SetText(cancelVal);
                    return false;
                }
                if (AmongUsClient.Instance.AmHost && GameStates.IsLobby && !canceled)
                {
                    SendChat(text);
                    __instance.freeChatField.textArea.Clear();
                    return false;
                }
                return !canceled;//cmdが無い場合は処理をしない
            }
            var cmdArgs = args;
            args = args.Skip(1).ToArray();

            if (player.Is(CustomRoles.Seeker))
            {
                // シーカー
                var cancelAsSeeker = Seeker.CheckGuess(player, text);
                if (cancelAsSeeker == true) canceled = true;
                else if (cancelAsSeeker == null)
                {
                    canceled = true;

                    Seeker.MeetingEnd(player);

                    __instance.freeChatField.textArea.Clear();
                    return false;
                }

            }
            if (Seeker.NowUse(player) && Seeker.DeductionMeetingCantChat.GetBool())
            {
                // シーカー(他視点)
                canceled = true;
                __instance.freeChatField.textArea.Clear();
                SendMessage("DeductionMeetingCantChat".GetString(), player.PlayerId, "DeductionMeetingTitle".GetString());
                return false;
            }

            if (GuessManager.GuesserMsg(player, text)) canceled = true;
            if (AmongUsClient.Instance.AmHost)
            {
                // ホスト自身のメッセージはOnReceiveChatを通らないのでここで処理する
                if (Jackal.OnReceiveChat(player, cmdArgs)) canceled = true;
                if (EvilBroker.OnReceiveChat(player, cmdArgs)) canceled = true;
                if (NiceBroker.OnReceiveChat(player, cmdArgs)) canceled = true;
            }

            var cmdText = string.Join(" ", args);
            bool handled = false;
            if (AmongUsClient.Instance.AmHost)
            {
                handled = CommandManager.ProcessCommand(player, cmdText, __instance);
            }

            if (handled)
            {
                canceled = true;
            }
            else if (AmongUsClient.Instance.AmHost)
            {
                // ホストなのに未知コマンドだった
                canceled = true;
            }
            else
            {
                // 非ホスト: 従来通りホストへ転送
                if (AntiBlackout.IsCached && GameStates.InGame)
                {
                    __instance.freeChatField.textArea.Clear();
                    __instance.freeChatField.textArea.SetText(cancelVal);
                    return false;
                }
                if (text.Length < 50)
                {
                    canceled = true;
                    var sender = CustomRpcSender.Create("CommandSender")
                        .AutoStartRpc(PlayerControl.LocalPlayer.NetId, (byte)CustomRPC.ClientSendHideMessage)
                        .Write(text)
                        .EndRpc();
                    sender.SendMessage();
                }
            }
            // ==== コマンドディスパッチここまで ====

            canceled |= AntiBlackout.IsCached && GameStates.InGame;
            if (canceled)
            {
                Logger.Info("Command Canceled", "ChatCommand");
                __instance.freeChatField.textArea.Clear();
                __instance.freeChatField.textArea.SetText(cancelVal);
            }
            if (ChatControllerUpdatePatch.IsQuickChatOnly)
            {
                canceled = true;
                __instance.freeChatField.textArea.Clear();
                __instance.freeChatField.textArea.SetText(cancelVal);
                return false;
            }
            if (AmongUsClient.Instance.AmHost && GameStates.IsLobby && !canceled)
            {
                SendChat(text);
                __instance.freeChatField.textArea.Clear();
                return false;
            }
            return !canceled;
        }

        #region OnReceiveChat
        public static void OnReceiveChat(PlayerControl player, string text, out bool canceled, bool Isclient = false)
        {
            if (player != null)
            {
                var tag = !player.Data.IsDead ? "SendChatAlive" : "SendChatDead";
            }
            canceled = false;
            if (!AmongUsClient.Instance.AmHost)
            {
                if (text.StartsWith("/cmd"))
                {
                    canceled = true;
                }
                return;
            }
            if ((Isclient && !player.IsModClient()) || (!Isclient && player.IsModClient())) return;

            string[] args = text.Split(' ');
            if (text.IsSystemMessage() || player.Data.PlayerName.IsSystemMessage()) return;//システムメッセージなら処理しない
            if (player.PlayerId != 0)
            {
                ChatManager.SendMessage(player, text);
            }
            if (player.Is(CustomRoles.Seeker))
            {
                // シーカー
                var cancelAsSeeker = Seeker.CheckGuess(player, text);
                if (cancelAsSeeker == true) canceled = true;
                else if (cancelAsSeeker == null)
                {
                    canceled = true;
                    Seeker.MeetingEnd(player);
                    return;
                }
            }
            if (Seeker.NowUse(player) && Seeker.DeductionMeetingCantChat.GetBool())
            {
                canceled = true;
                SendMessage("DeductionMeetingCantChat".GetString(), player.PlayerId, "DeductionMeetingTitle".GetString());
                return;
            }
            if (GuessManager.GuesserMsg(player, text)) { canceled = true; return; }
            if (Jackal.OnReceiveChat(player, args)) { canceled = true; return; }
            if (EvilBroker.OnReceiveChat(player, args)) { canceled = true; return; }
            if (NiceBroker.OnReceiveChat(player, args)) { canceled = true; return; }

            if (text.StartsWith("/") && !text.Contains("cmd"))
            {
                SendMessage(GetString("Error.CommandFailed"), player.PlayerId);
            }
            if (args[0].StartsWith("/cmd") is false) return;//cmdが無い場合は処理をしない

            args = args.Skip(1).ToArray();
            var cmdText = string.Join(" ", args);
            if (!cmdText.StartsWith("/")) cmdText = "/" + cmdText;

            canceled = true;

            // アトリビュートを使用したコマンドディスパッチャへ転送
            if (CommandManager.ProcessCommand(player, cmdText, null))
            {
                // Processed Successfully
            }
            else
            {
                // 未知のコマンドまたはバニラ秘匿チャット処理
                if (IsRestriction() is false)
                {
                    if (!Options.ExHideChatCommand.GetBool()) return;
                    if (player.IsModClient()) return;

                    if (GameStates.CalledMeeting && GameStates.IsMeeting && !AntiBlackout.IsSet && !AntiBlackout.IsCached && !canceled)
                    {
                        if (!player.IsAlive()) return;
                        if (AmongUsClient.Instance.AmHost)
                        {
                            List<PlayerControl> sendplayers = new();
                            foreach (var pc in PlayerCatch.AllAlivePlayerControls)
                            {
                                if (pc.PlayerId == PlayerControl.LocalPlayer.PlayerId || pc.IsModClient() ||
                                player.PlayerId == PlayerControl.LocalPlayer.PlayerId || player.IsModClient() ||
                                pc.PlayerId == player.PlayerId) continue;

                                player.Data.IsDead = false;
                                string playername = player.GetRealName(isMeeting: true);
                                playername = playername.ApplyNameColorData(pc, player, true);

                                var sender = CustomRpcSender.Create("MessagesToSend", SendOption.Reliable);
                                sender.StartMessage(pc.GetClientId());

                                GameDataSerializePatch.SerializeMessageCount++;

                                sender.Write((wit) =>
                                {
                                    wit.StartMessage(1); //0x01 Data
                                    {
                                        wit.WritePacked(player.Data.NetId);
                                        player.Data.Serialize(wit, false);
                                    }
                                    wit.EndMessage();
                                }, true);
                                sender.StartRpc(player.NetId, (byte)RpcCalls.SetName)
                                .Write(player.NetId)
                                .Write(playername)
                                .EndRpc();
                                sender.StartRpc(player.NetId, (byte)RpcCalls.SendChat)
                                        .Write(text)
                                        .EndRpc();
                                player.Data.IsDead = true;

                                sender.Write((wit) =>
                                {
                                    wit.StartMessage(1); //0x01 Data
                                    {
                                        wit.WritePacked(player.Data.NetId);
                                        player.Data.Serialize(wit, false);
                                    }
                                    wit.EndMessage();
                                }, true);
                                sender.EndMessage();
                                sender.SendMessage();
                                GameDataSerializePatch.SerializeMessageCount--;
                            }
                            player.Data.IsDead = false;
                        }
                    }
                }
            }

            if (IsRestriction() is false)
            {
                if (AntiBlackout.IsCached && !player.IsAlive() && GameStates.InGame)
                {
                    ChatManager.SendPreviousMessagesToAll(false);
                }
                canceled &= Options.ExHideChatCommand.GetBool();
            }
        }
        #endregion
    }

    [HarmonyPatch(typeof(ChatController), nameof(ChatController.Update))]
    class ChatUpdatePatch
    {
        public static bool DoBlockChat = false;
        public static bool BlockSendName = false;
        public static void Postfix(ChatController __instance)
        {
            var timer = Main.MessageWait.Value < 0.2f && Utils.IsRestriction() ? 0.2f : Main.MessageWait.Value;
            if (!AmongUsClient.Instance.AmHost || Main.MessagesToSend.Count < 1 || ((Main.MessagesToSend[0].Item2 == byte.MaxValue) && timer > __instance.timeSinceLastMessage)) return;
            if (DoBlockChat) return;
            if (50 <= Main.MegCount) return;

            if (GameStates.IsLobby) ChatManager.SendmessageInLobby(__instance);
            else ChatManager.SendMessageInGame(__instance);
        }
    }
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.RpcSendChat))]
    class RpcSendChatPatch
    {
        public static bool Prefix(PlayerControl __instance, string chatText, ref bool __result)
        {
            if (string.IsNullOrWhiteSpace(chatText))
            {
                __result = false;
                return false;
            }
            int return_count = PlayerControl.LocalPlayer.name.Count(x => x == '\n');
            chatText = new StringBuilder(chatText).Insert(0, "\n", return_count).ToString();
            if (AmongUsClient.Instance.AmClient && DestroyableSingleton<HudManager>.Instance)
                DestroyableSingleton<HudManager>.Instance.Chat.AddChat(__instance, chatText);
            if (chatText.Contains("who", StringComparison.OrdinalIgnoreCase))
                DestroyableSingleton<UnityTelemetry>.Instance.SendWho();
            MessageWriter messageWriter = AmongUsClient.Instance.StartRpcImmediately(__instance.NetId, (byte)RpcCalls.SendChat, SendOption.None);
            messageWriter.Write(chatText);
            AmongUsClient.Instance.FinishRpcImmediately(messageWriter);
            __result = true;
            return false;
        }
    }

    public enum UsageLevel { Everyone, Host }
    public enum UsageTime { Always, InLobby, InGame, InMeeting, AfterDeath }

    #region Attributes
    // メインコマンド名
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public class ChatCommandAttribute : Attribute
    {
        public string[] Keys { get; }
        public ChatCommandAttribute(params string[] keys)
            => Keys = keys.Select(x => x.ToLower()).ToArray();
    }

    // 実行権限
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public class ChatCommandLevelAttribute : Attribute
    {
        public UsageLevel Level { get; }
        public ChatCommandLevelAttribute(UsageLevel level) => Level = level;
    }

    // 実行可能タイミング
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public class ChatCommandTimeAttribute : Attribute
    {
        public UsageTime Time { get; }
        public ChatCommandTimeAttribute(UsageTime time) => Time = time;
    }

    [AttributeUsage(AttributeTargets.Parameter, AllowMultiple = false)]
    public class ChatCommandInstanceAttribute : Attribute { }
    #endregion

    public static class CommandManager
    {
        // コマンドの設定情報を保持するデータ構造
        private record CommandConfig(
            UsageLevel Level,
            UsageTime Time,
            bool Cancel = true
        );

        private record CommandHandler(
            CommandConfig Config,
            MethodInfo Method
        );

        private static readonly Dictionary<string, CommandHandler> Handlers = new();

        public static void Init()
        {
            // 再初期化時に古い登録が残らないようにする(冪等化)
            Handlers.Clear();
            var methods = typeof(Commands).GetMethods(
                BindingFlags.Public | BindingFlags.Static);

            foreach (var method in methods)
            {
                var cmdAttr = method.GetCustomAttribute<ChatCommandAttribute>();
                if (cmdAttr == null) continue;

                var levelAttr = method.GetCustomAttribute<ChatCommandLevelAttribute>();
                var timeAttr = method.GetCustomAttribute<ChatCommandTimeAttribute>();

                var config = new CommandConfig(
                    Level: levelAttr?.Level ?? UsageLevel.Everyone,
                    Time: timeAttr?.Time ?? UsageTime.Always
                );

                var handler = new CommandHandler(config, method);

                foreach (var key in cmdAttr.Keys)
                {
                    Handlers[key] = handler;
                }
            }
        }
        public static bool ProcessCommand(
            PlayerControl pc,
            string text,
            ChatController __instance)
        {
            string[] args = text.TrimStart('/').Split(' ');
            string key = args[0].ToLower();

            if (!Handlers.TryGetValue(key, out var handler))
                return false;

            if (!CanUseCommand(pc, handler.Config))
                return true;

            var parameters = handler.Method.GetParameters();

            var invokeArgs = new object[parameters.Length];

            for (int i = 0; i < parameters.Length; i++)
            {
                var parameter = parameters[i];

                if (parameter.GetCustomAttribute<ChatCommandInstanceAttribute>() != null)
                {
                    invokeArgs[i] = __instance;
                }
                else if (parameter.ParameterType == typeof(PlayerControl))
                {
                    invokeArgs[i] = pc;
                }
                else if (parameter.ParameterType == typeof(string[]))
                {
                    invokeArgs[i] = args;
                }
                else
                {
                    throw new InvalidOperationException(
                        $"Unsupported command parameter: " +
                        $"{handler.Method.DeclaringType?.Name}.{handler.Method.Name} " +
                        $"({parameter.ParameterType.Name} {parameter.Name})");
                }
            }

            try
            {
                handler.Method.Invoke(null, invokeArgs);
            }
            catch (Exception ex)
            {
                var inner = ex is TargetInvocationException tie && tie.InnerException != null
                    ? tie.InnerException
                    : ex;
                Logger.Error($"Command '{key}' threw an exception: {inner}", "CommandManager");
                SendMessage($"コマンド実行中にエラーが発生しました ({key})", pc.PlayerId);
            }

            return true;
        }

        private static bool CanUseCommand(PlayerControl pc, CommandConfig config)
        {
            // 権限チェック
            if (config.Level == UsageLevel.Host && !pc.IsHost()) return false;

            // タイミングチェック
            if (config.Time == UsageTime.InLobby && !GameStates.IsLobby) return false;
            if (config.Time == UsageTime.InGame && !GameStates.InGame) return false;
            if (config.Time == UsageTime.InMeeting && !GameStates.IsMeeting) return false;
            if (config.Time == UsageTime.AfterDeath && (pc == null || pc.IsAlive())) return false;

            return true;
        }
    }

    public static class Commands
    {
        [ChatCommand("destroylobby", "dl")]
        [ChatCommandLevel(UsageLevel.Host)]
        [ChatCommandTime(UsageTime.InLobby)]
        public static void DestroyLobby(PlayerControl pc, string[] args)
        {
            var allNonModClientPlayers = AllPlayerControls.Where(p => !p.IsModClient()).OrderBy(p => p.PlayerId);
            if (AmongUsClient.Instance.AmHost)
            {
                SendMessage("DestoroyLobbyMsg".GetString());
                _ = new LateTask(() =>
                {
                    if (GameStates.IsLobby)
                    {
                        var delay = 0f;
                        foreach (var pc in allNonModClientPlayers)
                        {
                            _ = new LateTask(() =>
                            {
                                if (GameStates.IsLobby && pc != null)
                                    AmongUsClient.Instance.KickPlayer(pc.GetClientId(), false);

                            }, delay, NoLog: true);
                            delay += 0.05f;
                        }
                        _ = new LateTask(() =>
                        {
                            if (GameStates.IsLobby)
                            {
                                new CustomDisconnect(
                                    CustomDisconnect.CustomDisconnectReasons.DestroyLobby
                                    );

                                AmongUsClient.Instance.StartRpcImmediately(PlayerControl.LocalPlayer.NetId, (byte)CustomRPC.DestroyLobby, SendOption.Reliable).SendMessage();
                            }

                        }, delay + 0.05f, NoLog: true);
                    }
                }, 5f);
            }
        }

        [ChatCommand("dump")]
        public static void Dump(PlayerControl player, string[] args)
        {
            UtilsOutputLog.DumpLog();
        }

        [ChatCommand("v", "version")]
        public static void Version(PlayerControl player, string[] args)
        {
            string version_text = "";
            foreach (var kvp in Main.playerVersion.OrderBy(pair => pair.Key))
            {
                version_text += $"{kvp.Key}:{GetPlayerById(kvp.Key)?.Data?.PlayerName}:{kvp.Value.forkId}/{kvp.Value.version}({kvp.Value.tag})\n";
            }
            if (version_text != "") SendMessage(version_text, player.PlayerId);
        }

        [ChatCommand("voice", "vo")]
        public static void Voice(PlayerControl player, string[] args)
        {
            if (!Yomiage.ChatCommand(args, player.PlayerId))
                SendMessage("使用方法:\n/vo 音質 音量 速度 音程\n/vo set プレイヤーid 音質 音量 速度 音程\n\n音質の一覧表示:\n /vo get\n /vo g", player.PlayerId);
        }

#if DEBUG
        [ChatCommand("moderator", "mod")]
        [ChatCommandLevel(UsageLevel.Host)]
        public static void ModeratorAdd(PlayerControl player, string[] args)
        {
            if (args.Length <= 1) return;
            bool Kick = false;
            bool Ban = false;
            bool GameStart = false;
            bool CommandAccess = false;

            if (args.Length > 2)
            {
                Kick = args[2].ToLower() is "1" or "on" or "true";
                if (args.Length > 3)
                {
                    Ban = args[3].ToLower() is "1" or "on" or "true";
                    if (args.Length > 4)
                    {
                        GameStart = args[4].ToLower() is "1" or "on" or "true";
                        if (args.Length > 5)
                        {
                            CommandAccess = args[5].ToLower() is "1" or "on" or "true";
                        }
                    }
                }
            }

            if (byte.TryParse(args[1], out byte mId))
            {
                SendMessage("Moderator.Added".GetString(), player.PlayerId, "Moderator.Title".GetString(), true);
                Moderators.AddModerator(mId, Kick, Ban, GameStart, CommandAccess);
            }
        }

        [ChatCommand("unmoderator", "unmod")]
        [ChatCommandLevel(UsageLevel.Host)]
        public static void ModeratorRemove(PlayerControl player, string[] args)
        {
            if (args.Length <= 1) return;
            if (byte.TryParse(args[1], out byte mId))
            {
                SendMessage("Moderator.Removed".GetString(), player.PlayerId, "Moderator.Title".GetString(), true);
                Moderators.RemoveModerator(mId);
            }
        }

        [ChatCommand("grant")]
        [ChatCommandLevel(UsageLevel.Host)]
        public static void ModeratorGrant(PlayerControl player, string[] args)
        {
            if (args.Length <= 2) return;
            Moderators.ModeratorPermission permission = args[1].ToLower() switch
            {
                "kick" => Moderators.ModeratorPermission.Kick,
                "ban" => Moderators.ModeratorPermission.Ban,
                "gamestart" or "start" => Moderators.ModeratorPermission.GameStart,
                "commandaccess" or "command" or "cmd" => Moderators.ModeratorPermission.CommandAccess,
                _ => Moderators.ModeratorPermission.None
            };
            if (permission == Moderators.ModeratorPermission.None) return;
            if (byte.TryParse(args[2], out byte mId))
            {
                SendMessage("Moderator.PermissionGranted".GetString(), player.PlayerId, "Moderator.Title".GetString(), true);
                Moderators.GrantPermission(mId, permission);
            }
        }

        [ChatCommand("revoke")]
        [ChatCommandLevel(UsageLevel.Host)]
        public static void ModeratorRevoke(PlayerControl player, string[] args)
        {
            if (args.Length <= 2) return;
            Moderators.ModeratorPermission permission = args[1].ToLower() switch
            {
                "kick" => Moderators.ModeratorPermission.Kick,
                "ban" => Moderators.ModeratorPermission.Ban,
                "gamestart" or "start" => Moderators.ModeratorPermission.GameStart,
                "commandaccess" or "command" or "cmd" => Moderators.ModeratorPermission.CommandAccess,
                _ => Moderators.ModeratorPermission.None
            };
            if (permission == Moderators.ModeratorPermission.None) return;
            if (byte.TryParse(args[2], out byte mId))
            {
                SendMessage("Moderator.PermissionRevoked".GetString(), player.PlayerId, "Moderator.Title".GetString(), true);
                Moderators.RevokePermission(mId, permission);
            }
        }
#endif

        [ChatCommand("random", "rand")]
        public static void Random(PlayerControl player, string[] args)
        {
            if (args.Length != 3 || !Options.Rand_EnableCommand.GetBool()) return;
            int min = 0, max = 0;
            try
            {
                min = int.Parse(args[1]);
                max = int.Parse(args[2]);
            }
            catch
            {
                SendMessage(string.Format("InvalidValueMsgValue".GetString(), int.MaxValue), player.PlayerId);
                return;
            }
            if (min > max) (min, max) = (max, min);
            if (min < 0) min = 0;
            int results = new System.Random().Next(min, max);
            SendMessage($"{player.GetRealName()}が乱数を振りました。\n{min}から{max}までの乱数\n結果:{results}");
        }

        [ChatCommand("currentpositionoutput", "cpo")]
        public static void CurrentPositionOutput(PlayerControl player, string[] args)
        {
            SendMessage(string.Format(GetString("CurrentPositionOutput_Postion"), player.transform.position.x, player.transform.position.y), title: $"<color={Main.SubModColor}>{GetString("DefaultSystemMessageTitle")}</color>");
        }

        [ChatCommand("nt", "note", "mm", "memo")]
        public static void Note(PlayerControl player, string[] args)
        {
            if (!Options.Note_EnableCommand.GetBool()) return;
            byte playerId = player.PlayerId;
            UtilsF.EnsureNotes(playerId);

            switch (args)
            {
                case [_,]:
                    UtilsF.ShowNote(playerId, false);
                    break;

                case [_, var arg] when int.TryParse(arg, out int index):
                    UtilsF.ShowNote(playerId, false, index);
                    break;

                case [_, "remove" or "rm" or "r", var arg]
                    when int.TryParse(arg, out int index):
                    UtilsF.RemoveNote(playerId, index);
                    break;

                case [_, _, var arg, ..] when int.TryParse(arg, out int index):
                    UtilsF.AddNote(playerId, index, string.Join(" ", args.Skip(3)));
                    break;

                case [_, ..]:
                    UtilsF.AddNote(playerId, 1, string.Join(" ", args.Skip(1)));
                    break;
            }

        }

        [ChatCommand("getpromotion", "gp")]
        [ChatCommandLevel(UsageLevel.Host)]
        public static void GetPromotion(PlayerControl player, string[] args)
        {
            string result;
            if (args.Length > 1)
            {
                result = GpManager.GetCustomPromation(args[1]);
                ClipboardHelper.PutClipboardString(result);
            }
            else
            {
                result = GpManager.GetRoomPromotion();
                ClipboardHelper.PutClipboardString(result);
            }
            if (DataManager.Settings.Gameplay.StreamerMode) result = Main.HideName.Value != "" ? Main.HideName.Value : "******";
            SendMessage(string.Format("GetRoomPromotionMsg".GetString(), result), player.PlayerId);
        }

        [ChatCommand("copy", "c", "get", "g")]
        [ChatCommandLevel(UsageLevel.Host)]
        public static void Copy(PlayerControl player, string[] args)
        {
            if (args.Length < 2) return;
            switch (args[1])
            {
                case "promotion":
                case "p":
                    string result2;
                    if (args.Length > 2)
                    {
                        result2 = GpManager.GetCustomPromation(args[2]);
                        ClipboardHelper.PutClipboardString(result2);
                    }
                    else
                    {
                        result2 = GpManager.GetRoomPromotion();
                        ClipboardHelper.PutClipboardString(result2);
                    }
                    if (DataManager.Settings.Gameplay.StreamerMode) result2 = Main.HideName.Value != "" ? Main.HideName.Value : "******";
                    SendMessage(string.Format("GetRoomPromotionMsg".GetString(), result2), player.PlayerId);
                    break;
                case "code":
                case "c":
                    ClipboardHelper.PutClipboardString(UtilsF.GetRoomCode());
                    SendMessage("GetRoomCodeMsg".GetString(), player.PlayerId);
                    break;
            }
        }

        [ChatCommand("warp", "wp")]
        public static void Warp(PlayerControl player, string[] args)
        {
            if (!Main.IsCs() || args.Length < 3) return;
            if (!float.TryParse(args[1], out float Warpr) || !float.TryParse(args[2], out float Warpr2))
            {
                SendMessage(GetString("InvalidValueMsg"), player.PlayerId);
                return;
            }
            Warpr = Mathf.Clamp(Warpr, -200, 200);
            Warpr2 = Mathf.Clamp(Warpr2, -200, 200);
            player.RpcSnapToForced(new(Warpr, Warpr2));
        }

        [ChatCommand("checklevelbug", "checklb", "clb")]
        public static void CheckLevelBug(PlayerControl player, string[] args)
        {
            SendMessage(UtilsF.CheckLevelBugRoom() ? string.Format("LevelBugFound".GetString(), UtilsF.checkLevelBugResult) : "NoLevelBugFound".GetString(), player.PlayerId, "CheckLevelBugResultsTitle".GetString());
        }

        [ChatCommand("namecolor", "nc")]
        public static void NameColor(PlayerControl player, string[] args)
        {
            if (args.Length > 1 && args[1].CheckColorTag())
            {
                if (player.IsHost())
                    Main.nickName = $"<color={args[1]}>" + Main.nickName.RemoveColorTags() + "</color>";
                else
                    Main.AllPlayerNames[player.PlayerId] = $"<color={args[1]}>" + Main.AllPlayerNames[player.PlayerId].RemoveColorTags() + "</color>";
            }
        }

        [ChatCommand("spiritualmedium", "sm")]
        public static void SpiritualMedium(PlayerControl player, string[] args)
        {
            if (args.Length <= 1) return;
            if (byte.TryParse(args[1], out byte deadPlayerId))
            {
                if (player.GetRoleClass() is Roles.Crewmate.SpiritualMedium sm)
                    sm.SpritualMedium(deadPlayerId);
            }
            else
                SendMessage("SMInvalidId".GetString(), player.PlayerId);
        }

        [ChatCommand("sp", "setplayers", "setplayerslimit")]
        [ChatCommandLevel(UsageLevel.Host)]
        public static void SetPlayersLimit(PlayerControl player, string[] args)
        {
            if (args.Length > 1 && int.TryParse(args[1], out int value))
            {
                var result3 = UtilsOption.SetLobbyLimit(value);
                SendMessage(result3, player.PlayerId);
            }
            else
            {
                SendMessage("SetPlayersLimit_SpecifyNumberMsg".GetString(), player.PlayerId);
            }
        }

        [ChatCommand("win", "winner")]
        [ChatCommandLevel(UsageLevel.Host)]
        public static void Winner(PlayerControl player, string[] args)
        {
            SendMessage("Winner: " + string.Join(",", Main.winnerList.Select(b => Main.AllPlayerNames.TryGetValue(b, out var wname) ? wname : b.ToString())));
        }

        [ChatCommand("sw")]
        [ChatCommandLevel(UsageLevel.Host)]
        [ChatCommandTime(UsageTime.InGame)]
        public static void SetWinner(PlayerControl player, string[] args, [ChatCommandInstance] ChatController __instance)
        {
            var subArgs = args.Length < 2 ? "" : args[1];
            switch (subArgs)
            {
                case "crewmate":
                case "クルーメイト":
                case "クルー":
                case "crew":
                    GameManager.Instance.enabled = false;
                    CustomWinnerHolder.WinnerTeam = CustomWinner.Crewmate;
                    foreach (var player2 in PlayerCatch.AllPlayerControls.Where(pc => pc.Is(CustomRoleTypes.Crewmate)))
                    {
                        CustomWinnerHolder.WinnerIds.Add(player2.PlayerId);
                    }
                    GameManager.Instance.RpcEndGame(GameOverReason.CrewmatesByTask, false);
                    break;
                case "impostor":
                case "imp":
                case "インポスター":
                case "インポ":
                case "インポス":
                    GameManager.Instance.enabled = false;
                    CustomWinnerHolder.WinnerTeam = CustomWinner.Impostor;
                    foreach (var player3 in PlayerCatch.AllPlayerControls.Where(pc => pc.Is(CustomRoleTypes.Impostor) || pc.Is(CustomRoleTypes.Madmate)))
                    {
                        CustomWinnerHolder.WinnerIds.Add(player3.PlayerId);
                    }
                    GameManager.Instance.RpcEndGame(GameOverReason.ImpostorsByKill, false);
                    break;
                case "none":
                case "全滅":
                    GameManager.Instance.enabled = false;
                    CustomWinnerHolder.WinnerTeam = CustomWinner.None;
                    GameManager.Instance.RpcEndGame(GameOverReason.ImpostorsByKill, false);
                    break;
                case "jackal":
                case "ジャッカル":
                    GameManager.Instance.enabled = false;
                    CustomWinnerHolder.WinnerTeam = CustomWinner.Jackal;
                    CustomWinnerHolder.WinnerRoles.Add(CustomRoles.Jackal);
                    CustomWinnerHolder.WinnerRoles.Add(CustomRoles.JackalMafia);
                    CustomWinnerHolder.WinnerRoles.Add(CustomRoles.JackalAlien);
                    CustomWinnerHolder.WinnerRoles.Add(CustomRoles.JackalWolf);
                    CustomWinnerHolder.WinnerRoles.Add(CustomRoles.Jackaldoll);
                    GameManager.Instance.RpcEndGame(GameOverReason.ImpostorsByKill, false);
                    break;
                case "廃村":
                    GameManager.Instance.enabled = false;
                    CustomWinnerHolder.WinnerTeam = CustomWinner.Draw;
                    GameManager.Instance.RpcEndGame(GameOverReason.ImpostorsByKill, false);
                    break;
                default:
                    if (GetRoleByInputName(subArgs, out var role, true))
                    {
                        CustomWinnerHolder.WinnerTeam = (CustomWinner)role;
                        CustomWinnerHolder.WinnerRoles.Add(role);
                        GameManager.Instance.RpcEndGame(GameOverReason.ImpostorsByKill, false);
                        break;
                    }
                    __instance.AddChat(player, "次の中から勝利させたい陣営を選んでね\ncrewmate\nクルー\nクルーメイト\nimpostor\nインポスター\njackal\nジャッカル\nnone\n全滅\n廃村");
                    return;
            }
            if (ShipStatus.Instance) ShipStatus.Instance.RpcUpdateSystem(SystemTypes.Admin, 0);
        }

        [ChatCommand("l", "lastresult")]
        public static void LastResult(PlayerControl player, string[] args)
        {
            var subArgs = args.Length < 2 ? "" : args[1];
            ShowLastResult(player.PlayerId, IsMonochrome: subArgs is "m" or "mo");
        }

        [ChatCommand("kl", "killlog")]
        public static void KillLog(PlayerControl player, string[] args)
        {
            var subArgs = args.Length < 2 ? "" : args[1];
            ShowKillLog(player.PlayerId, IsMonochrome: subArgs is "m" or "mo");
        }

        [ChatCommand("ach", "achievements")]
        public static void Achievements(PlayerControl player, string[] args)
        {
            ShowAchievement(player.PlayerId);
        }

        [ChatCommand("rn", "rename")]
        public static void Rename(PlayerControl player, string[] args)
        {
            if (!Options.Rn_EnableCommand.GetBool()) return;
            var name = string.Join(" ", args.Skip(1)).Trim();

            if (player.IsHost())
            {
                if (string.IsNullOrEmpty(name))
                {
                    Main.nickName = "";
                    return;
                }
                if (GameStates.IsLobby is false)
                {
                    SendMessage(GetString("RenameError.NotLobby"), player.PlayerId);
                    return;
                }
                if (name.StartsWith(" ")) return;
                Main.nickName = name;
            }
            else
            {
                if (!Options.Rn_NotHostCanUsed.GetBool()) return;
                if (string.IsNullOrEmpty(name)) return;
                if (GameStates.IsLobby is false)
                {
                    SendMessage(GetString("RenameError.NotLobby"), player.PlayerId);
                    return;
                }
                if (name.StartsWith(" ")) return;

                if (name.Contains("右矢印"))
                    name = UtilsF.ArrowRight();
                if (name.Contains("左矢印"))
                    name = UtilsF.ArrowLeft();
                if (name.Contains("右ビーム"))
                    name = UtilsF.BeamRight();

                Main.AllPlayerNames[player.PlayerId] = name;
                player.RpcSetName(name);
            }
        }

        [ChatCommand("hn", "hidename")]
        [ChatCommandLevel(UsageLevel.Host)]
        public static void HideName(PlayerControl player, string[] args)
        {
            Main.HideName.Value = args.Length > 1 ? args.Skip(1).Join(delimiter: " ") : Main.HideName.DefaultValue.ToString();
            GameStartManagerPatch.HideName.text = Main.HideName.Value;
        }

        [ChatCommand("n", "now")]
        public static void Now(PlayerControl player, string[] args)
        {
            var subArgs = args.Length < 2 ? "" : args[1];
            switch (subArgs)
            {
                case "r":
                case "roles":
                    subArgs = args.Length < 3 ? "" : args[2];
                    var PlayerId = GetPlayerId();
                    var Monochrome = CheckMonochrome();
                    switch (subArgs)
                    {
                        case "myplayer":
                        case "mp":
                        case "my":
                            ShowActiveRoles(player.PlayerId);
                            break;
                        case "monochrome":
                        case "mono":
                        case "mo":
                            ShowActiveRoles(player.PlayerId, IsMonochrome: true);
                            break;
                        case "impostor":
                        case "imp":
                        case "i":
                            ShowActiveRoles(PlayerId, Monochrome, only: "imp");
                            break;
                        case "madmate":
                        case "mad":
                        case "m":
                            ShowActiveRoles(PlayerId, Monochrome, only: "mad");
                            break;
                        case "crewmate":
                        case "crew":
                        case "c":
                            ShowActiveRoles(PlayerId, Monochrome, only: "crew");
                            break;
                        case "neutral":
                        case "neu":
                        case "n":
                            ShowActiveRoles(PlayerId, Monochrome, only: "neu");
                            break;
                        case "addon":
                        case "add":
                        case "ad":
                        case "a":
                            ShowActiveRoles(PlayerId, Monochrome, only: "addon");
                            break;
                        case "ghost":
                        case "gho":
                        case "ght":
                        case "g":
                            ShowActiveRoles(PlayerId, Monochrome, only: "ghost");
                            break;
                        case "combinations":
                        case "combination":
                        case "combi":
                        case "co":
                        case "cm":
                        case "unit":
                        case "un":
                        case "u":
                            ShowActiveRoles(PlayerId, Monochrome, only: "combi");
                            break;
                        default:
                            ShowActiveRoles(player.PlayerId);
                            break;
                    }

                    byte GetPlayerId()
                    {
                        var s = args.Length < 4 ? "" : args[3];
                        if (!string.IsNullOrEmpty(s) && s is "myplayer" or "mp" or "my") return player.PlayerId;
                        s = args.Length < 5 ? "" : args[4];
                        if (!string.IsNullOrEmpty(s) && s is "myplayer" or "mp" or "my") return player.PlayerId;
                        return player.PlayerId;
                    }
                    bool CheckMonochrome()
                    {
                        var s = args.Length < 4 ? "" : args[3];
                        if (!string.IsNullOrEmpty(s) && s is "monochrome" or "mono" or "mo") return true;
                        s = args.Length < 5 ? "" : args[4];
                        if (!string.IsNullOrEmpty(s) && s is "monochrome" or "mono" or "mo") return true;
                        return false;
                    }
                    break;
                case "set":
                case "s":
                case "setting":
                    ShowSetting(player.PlayerId);
                    break;
                case "my":
                case "m":
                    ShowActiveSettings(player.PlayerId);
                    break;
                case "w":
                case "win":
                    var thirdargsWin = args.Length < 3 ? "" : args[2];
                    ShowWinSetting(player.PlayerId, IsMonochrome: thirdargsWin is "m" or "mo");
                    break;
                case "e":
                case "exclusivity":
                case "sl":
                case "slot":
                    UtilsF.ShowSlotRoles(player.PlayerId);
                    break;
                case "k":
                case "kill":
                case "g":
                case "guard":
                    SendGuardDate(player.PlayerId);
                    break;
                default:
                    ShowActiveSettings(player.PlayerId);
                    break;
            }
        }

        [ChatCommand("dis")]
        [ChatCommandLevel(UsageLevel.Host)]
        [ChatCommandTime(UsageTime.InGame)]
        public static void Dis(PlayerControl player, string[] args, [ChatCommandInstance] ChatController __instance)
        {
            var subArgs = args.Length < 2 ? "" : args[1];
            switch (subArgs)
            {
                case "crewmate":
                    GameManager.Instance.enabled = false;
                    GameManager.Instance.RpcEndGame(GameOverReason.CrewmateDisconnect, false);
                    break;

                case "impostor":
                    GameManager.Instance.enabled = false;
                    GameManager.Instance.RpcEndGame(GameOverReason.ImpostorDisconnect, false);
                    break;

                default:
                    __instance.AddChat(player, "crewmate | impostor");
                    break;
            }
        }

        [ChatCommand("h", "help")]
        public static void Help(PlayerControl player, string[] args)
        {
            var suba1 = 0;
            byte playerh = player.PlayerId;
            var subArgs = args.Length < 2 + suba1 ? "" : args[1 + suba1];
            if (subArgs is "m" or "my")
            {
                suba1++;
                playerh = player.PlayerId;
                subArgs = args.Length < 2 + suba1 ? "" : args[1 + suba1];
            }
            switch (subArgs)
            {
                case "r":
                case "roles":
                    subArgs = args.Length < 3 + suba1 ? "" : args[2 + suba1];
                    GetRolesInfo(subArgs, playerh);
                    break;

                case "a":
                case "addons":
                    subArgs = args.Length < 3 + suba1 ? "" : args[2 + suba1];
                    switch (subArgs)
                    {
                        case "lastimpostor":
                        case "limp":
                            SendMessage(GetRoleName(CustomRoles.LastImpostor) + GetString("LastImpostorInfoLong"), playerh);
                            break;

                        default:
                            SendMessage($"{GetString("Command.h_args")}:\n lastimpostor(limp)", playerh);
                            break;
                    }
                    break;

                case "m":
                case "modes":
                    subArgs = args.Length < 3 + suba1 ? "" : args[2 + suba1];
                    switch (subArgs)
                    {
                        case "hideandseek":
                        case "has":
                            SendMessage(GetString("HideAndSeekInfo"), playerh);
                            break;

                        case "タスクバトル":
                        case "taskbattle":
                        case "tbm":
                            SendMessage(GetString("TaskBattleInfo"), playerh);
                            break;

                        case "マーダーミステリー":
                        case "murderermystery":
                        case "mm":
                            SendMessage(GetString("MurderMysteryInfo"), playerh);
                            break;

                        case "nogameend":
                        case "nge":
                            SendMessage(GetString("NoGameEndInfo"), playerh);
                            break;

                        case "syncbuttonmode":
                        case "sbm":
                            SendMessage(GetString("SyncButtonModeInfo"), playerh);
                            break;

                        case "インサイダーモード":
                        case "insiderMode":
                        case "im":
                            SendMessage(GetString("InsiderModeInfo"));
                            break;

                        case "ランダムマップモード":
                        case "randommapsmode":
                        case "rmm":
                            SendMessage(GetString("RandomMapsModeInfo"), playerh);
                            break;
                        case "サドンデスモード":
                        case "SuddenDeath":
                        case "Sd":
                            SendMessage(GetString("SuddenDeathInfo"), playerh);
                            break;
                        default:
                            SendMessage($"{GetString("Command.h_args")}:\n hideandseek(has), nogameend(nge), syncbuttonmode(sbm), randommapsmode(rmm), taskbattle(tbm), InsiderMode(im),SuddenDeath(sd)", playerh);
                            break;
                    }
                    break;

                case "n":
                case "now":
                    ShowActiveSettingsHelp(playerh);
                    break;

                default:
                    if (player.IsHost())
                    {
                        foreach (var pc in PlayerCatch.AllPlayerControls)
                        {
                            ShowHelp(pc.PlayerId);
                        }
                    }
                    else
                    {
                        ShowHelp(playerh);
                    }
                    break;
            }
        }

        [ChatCommand("hr")]
        public static void HelpRoles(PlayerControl player, string[] args)
        {
            var subArgs = args.Length < 2 ? "" : args[1];
            GetRolesInfo(subArgs, player.PlayerId);
        }

        [ChatCommand("role", "roles", "r")]
        public static void Role(PlayerControl player, string[] args)
        {
            var subArgs = args.Length < 2 ? "" : args[1];
            GetRolesInfo(subArgs, player.PlayerId);
        }

        [ChatCommand("m", "myrole")]
        [ChatCommandTime(UsageTime.InGame)]
        public static void MyRole(PlayerControl player, string[] args)
        {
            var role = player.GetCustomRole();
            var roleClass = player.GetRoleClass();
            var ismiss = false;
            if (player.Is(CustomRoles.Amnesia))
            {
                role = player.Is(CustomRoleTypes.Crewmate) ? CustomRoles.Crewmate : CustomRoles.Impostor;
                ismiss = true;
            }
            {
                if (player.GetMisidentify(out var missrole))
                {
                    role = missrole;
                    ismiss = true;
                }
            }
            if (role is CustomRoles.Amnesiac)
            {
                if (roleClass is Amnesiac amnesiac && !amnesiac.Realized)
                    role = Amnesiac.IsWolf ? CustomRoles.WolfBoy : CustomRoles.Sheriff;
            }
            var hRoleTextData = GetRoleColorCode(role);
            string hRoleInfoTitleString = $"{GetString("RoleInfoTitle")}";
            string hRoleInfoTitle = $"<{hRoleTextData}>{hRoleInfoTitleString}</color>";

            if (role is CustomRoles.Crewmate or CustomRoles.Impostor)
            {
                SendMessage($"<b><line-height=2.0pic><size=150%>{GetString(role.ToString()).Color(player.GetRoleColor())}</b>\n<size=60%><line-height=1.8pic>{player.GetRoleDesc(true)}", player.PlayerId, hRoleInfoTitle);
            }
            else
            {
                if (role.GetRoleInfo()?.Description is { } description)
                {
                    SendMessage(description.FullFormatHelp, player.PlayerId, hRoleInfoTitle, checkl: true);
                }
                else
                {
                    SendMessage($"<b><line-height=2.0pic><size=150%>{GetString(role.ToString()).Color(player.GetRoleColor())}</b>\n<size=60%><line-height=1.8pic>{player.GetRoleDesc(true)}", player.PlayerId, hRoleInfoTitle);
                }
            }

            ismiss = false;
            if (roleClass?.HaveAddRole() is not CustomRoles.NotAssigned and not null && !ismiss)
            {
                var addrole = roleClass.HaveAddRole();
                SendMessage(addrole.GetRoleInfo()?.Description?.FullFormatHelp ?? $"", player.PlayerId, ColorString(player.GetRoleColor(), GetString("AddRoleInfoTitle")), checkl: true);
            }

            GetAddonsHelp(player);

            var subArgs = args.Length < 2 ? "" : args[1];
            switch (subArgs)
            {
                case "a":
                case "all":
                case "allplayer":
                case "ap":
                    if (!player.IsHost()) break;
                    foreach (var player4 in PlayerCatch.AllPlayerControls.Where(p => p.PlayerId != player.PlayerId))
                    {
                        role = player4.GetCustomRole();
                        roleClass = player4.GetRoleClass();
                        ismiss = false;
                        if (player4.Is(CustomRoles.Amnesia))
                        {
                            ismiss = true;
                            role = player4.Is(CustomRoleTypes.Crewmate) ? CustomRoles.Crewmate : CustomRoles.Impostor;
                        }
                        if (player4.GetMisidentify(out var missrole))
                        {
                            ismiss = true;
                            role = missrole;
                        }
                        if (role is CustomRoles.Amnesiac)
                        {
                            if (roleClass is Amnesiac amnesiac && !amnesiac.Realized)
                                role = Amnesiac.IsWolf ? CustomRoles.WolfBoy : CustomRoles.Sheriff;
                        }

                        var RoleTextData = GetRoleColorCode(role);
                        string RoleInfoTitleString = $"{GetString("RoleInfoTitle")}";
                        string RoleInfoTitle = $"<{RoleTextData}>{RoleInfoTitleString}</color>";

                        if (role is CustomRoles.Crewmate or CustomRoles.Impostor)
                        {
                            SendMessage("<b><line-height=2.0pic><size=150%>" + GetString(role.ToString()).Color(player4.GetRoleColor()) + "\n</b><size=90%><line-height=1.8pic>" + player4.GetRoleDesc(true), player4.PlayerId, RoleInfoTitle);
                        }
                        else if (role.GetRoleInfo()?.Description is { } description)
                        {
                            SendMessage(description.FullFormatHelp, player4.PlayerId, RoleInfoTitle, checkl: true);
                        }
                        else
                        {
                            SendMessage($"<b><line-height=2.0pic><size=150%>{GetString(role.ToString()).Color(player4.GetRoleColor())}</b>\n<size=60%><line-height=1.8pic>{player4.GetRoleDesc(true)}", player4.PlayerId, RoleInfoTitle);
                        }
                        if (roleClass?.HaveAddRole() is not CustomRoles.NotAssigned and not null && !ismiss)
                        {
                            var addrole = roleClass.HaveAddRole();
                            SendMessage(addrole.GetRoleInfo()?.Description?.FullFormatHelp ?? $"", player4.PlayerId, ColorString(player4.GetRoleColor(), GetString("AddRoleInfoTitle")), checkl: true);
                        }

                        GetAddonsHelp(player4);

                        if (player4.IsGhostRole())
                            SendMessage(GetAddonsHelp(PlayerState.GetByPlayerId(player4.PlayerId).GhostRole), player4.PlayerId);
                    }
                    break;
                default:
                    break;
            }
        }

        [ChatCommand("impstorchat", "impct", "ic")]
        public static void ImpostorChat(PlayerControl player, string[] args)
        {
            if (GameStates.InGame && Options.ImpostorHideChat.GetBool() && player.IsAlive() && (player.GetCustomRole().IsImpostor() || player.GetCustomRole() is CustomRoles.Egoist))
            {
                if ((player.GetRoleClass() as Amnesiac)?.Realized == false || OneWolf.playerIdList.Contains(player.PlayerId)) return;
                if (player.Is(CustomRoles.RuthlessWolf) || (player.GetRoleClass() as StepShifter)?.CanIdentifyFellowImpostors == false) return;
                if (GameStates.ExiledAnimate) return;

                var send = args.Skip(1).Join(delimiter: " ");

                Logger.Info($"{player.Data.GetLogPlayerName()} : {send}", "ImpostorChat");
                List<PlayerControl> sendplayers = new();
                foreach (var imp in AllPlayerControls)
                {
                    if (imp.Is(CustomRoles.RuthlessWolf) || (imp.GetRoleClass() as StepShifter)?.CanIdentifyFellowImpostors == false) continue;
                    if ((imp.GetRoleClass() as Amnesiac)?.Realized == false && imp.IsAlive()) continue;
                    if (imp.PlayerId == player.PlayerId && player.IsHost()) continue;
                    if ((imp.GetCustomRole().IsImpostor() || imp.GetCustomRole() is CustomRoles.Egoist)
                    && OneWolf.playerIdList.Contains(imp.PlayerId) is false)
                    {
                        sendplayers.Add(imp);
                        continue;
                    }
                    if (!imp.IsAlive())
                    {
                        sendplayers.Add(imp);
                        continue;
                    }
                }
                foreach (var sendplayer in sendplayers)
                {
                    if (AmongUsClient.Instance.AmHost)
                    {
                        var clientid = sendplayer.GetClientId();
                        if (clientid == -1) continue;
                        string title = $"<#ff1919>☆{player.GetPlayerColor()}☆</line-height>";
                        string sendtext = send.Mark(Palette.ImpostorRed);
                        SendMessage(sendtext, sendplayer.PlayerId, title);
                    }
                }
                player.RpcProtectedMurderPlayer();
            }
        }

        [ChatCommand("jackalchat", "jacct", "jc")]
        public static void JackalChat(PlayerControl player, string[] args)
        {
            if (Assassin.NowUse || GameStates.ExiledAnimate) return;
            if (GameStates.InGame && Options.JackalHideChat.GetBool() && player.IsAlive() && player.GetCustomRole() is CustomRoles.Jackal or CustomRoles.Jackaldoll or CustomRoles.JackalMafia or CustomRoles.JackalAlien or CustomRoles.JackalWolf)
            {
                var send = args.Skip(1).Join(delimiter: " ");

                Logger.Info($"{player.Data.GetLogPlayerName()} : {send}", "JackalChat");
                foreach (var jac in PlayerCatch.AllPlayerControls)
                {
                    if (jac && ((jac.GetCustomRole() is CustomRoles.Jackal or CustomRoles.Jackaldoll or CustomRoles.JackalMafia or CustomRoles.JackalAlien or CustomRoles.JackalWolf) || (!jac.IsAlive())))
                    {
                        if (jac.PlayerId == player.PlayerId && player.IsHost()) continue;
                        if (AmongUsClient.Instance.AmHost)
                        {
                            var clientid = jac.GetClientId();
                            if (clientid == -1) continue;
                            string title = $"<#00b4eb>Φ{player.GetPlayerColor()}Φ</line-height>";
                            string sendtext = send.Mark(ModColors.JackalColor);
                            SendMessage(sendtext, jac.PlayerId, title);
                        }
                    }
                }
                player.RpcProtectedMurderPlayer();
            }
        }

        [ChatCommand("loverschat", "loverchat", "lc")]
        public static void LoversChat(PlayerControl player, string[] args)
        {
            if (Assassin.NowUse || GameStates.ExiledAnimate) return;
            if (GameStates.InGame && Options.LoversHideChat.GetBool() && player.IsAlive() && player.IsLovers())
            {
                var loverrole = player.GetLoverRole();
                if (loverrole is CustomRoles.NotAssigned or CustomRoles.OneLove || !loverrole.IsLovers()) return;

                var send = args.Skip(1).Join(delimiter: " ");

                Logger.Info($"{player.Data.GetLogPlayerName()} : {send}", "LoversChat");
                foreach (var lover in AllPlayerControls)
                {
                    if (lover && (lover.GetLoverRole() == loverrole || (!lover.IsAlive())))
                    {
                        if (lover.PlayerId == player.PlayerId && player.IsHost()) continue;
                        if (AmongUsClient.Instance.AmHost)
                        {
                            var clientid = lover.GetClientId();
                            if (clientid == -1) continue;
                            string title = ColorString(GetRoleColor(loverrole), $"♥{player.GetPlayerColor()}♥</line-height>");
                            string sendtext = send.Mark(GetRoleColor(loverrole));
                            SendMessage(sendtext, lover.PlayerId, title);
                        }
                    }
                }
                player.RpcProtectedMurderPlayer();
            }
        }

        [ChatCommand("Twinschat", "twinschet", "tc")]
        public static void TwinsChat(PlayerControl player, string[] args)
        {
            if (Assassin.NowUse || GameStates.ExiledAnimate) return;
            if (GameStates.InGame && Options.TwinsHideChat.GetBool() && player.IsAlive() && Twins.TwinsList.TryGetValue(player.PlayerId, out var twinsid))
            {
                var send = args.Skip(1).Join(delimiter: " ");

                Logger.Info($"{player.Data.GetLogPlayerName()} : {send}", "TwinsChat");
                foreach (var twins in AllPlayerControls)
                {
                    if (twins && (twins.PlayerId == twinsid || (!twins.IsAlive())))
                    {
                        if (twins.PlayerId == player.PlayerId && player.IsHost()) continue;
                        if (AmongUsClient.Instance.AmHost)
                        {
                            var clientid = twins.GetClientId();
                            if (clientid == -1) continue;
                            string title = ColorString(GetRoleColor(CustomRoles.Twins), $"∈{player.GetPlayerColor()}∋</line-height>");
                            string sendtext = send.Mark(GetRoleColor(CustomRoles.Twins));
                            SendMessage(sendtext, twins.PlayerId, title);
                        }
                    }
                }
                player.RpcProtectedMurderPlayer();
            }
        }

        [ChatCommand("Connectingchat", "cc")]
        public static void ConnectingChat(PlayerControl player, string[] args)
        {
            if (Assassin.NowUse || GameStates.ExiledAnimate || player.Is(CustomRoles.WolfBoy)) return;
            if (GameStates.InGame && Options.ConnectingHideChat.GetBool() && player.IsAlive() && player.Is(CustomRoles.Connecting))
            {
                var send = args.Skip(1).Join(delimiter: " ");

                Logger.Info($"{player.Data.GetLogPlayerName()} : {send}", "Connectingchat");
                foreach (var connect in AllPlayerControls)
                {
                    if (connect && ((connect.Is(CustomRoles.Connecting) && !connect.Is(CustomRoles.WolfBoy)) || (!connect.IsAlive())))
                    {
                        if (connect.PlayerId == player.PlayerId && player.IsHost()) continue;
                        if (AmongUsClient.Instance.AmHost)
                        {
                            var clientid = connect.GetClientId();
                            if (clientid == -1) continue;
                            string title = ColorString(GetRoleColor(CustomRoles.Connecting), $"Ψ{player.GetPlayerColor()}Ψ</line-height>");
                            string sendtext = send.Mark(GetRoleColor(CustomRoles.Connecting));
                            SendMessage(sendtext, connect.PlayerId, title);
                        }
                    }
                }
                player.RpcProtectedMurderPlayer();
            }
        }

        [ChatCommand("callmeeting", "cm")]
        [ChatCommandLevel(UsageLevel.Host)]
        [ChatCommandTime(UsageTime.InGame)]
        public static void CallMeeting(PlayerControl player, string[] args)
        {
            if (!AmongUsClient.Instance.AmHost) return;
            if (ReportDeadBodyPatch.reporternetid == 0) return;
            CustomRpcSender.Create("StartMeeting")
                .AutoStartRpc(ReportDeadBodyPatch.reporternetid, RpcCalls.StartMeeting, player.GetClientId())
                .Write(ReportDeadBodyPatch.targetid)
                .EndRpc()
                .SendMessage();
        }

        [ChatCommand("t", "template")]
        public static void Template(PlayerControl player, string[] args)
        {
            if (args.Length > 1) SystemMessageManager.TemplateManager.SendTemplate(args[1], player.PlayerId);
            else SendMessage($"{GetString("ForExample")}:\n/{args[0]} test", player.PlayerId);
        }

        [ChatCommand("mw", "messagewait")]
        [ChatCommandLevel(UsageLevel.Host)]
        public static void MessageWait(PlayerControl player, string[] args)
        {
            if (args.Length > 1 && float.TryParse(args[1], out float sec))
            {
                Main.MessageWait.Value = sec;
                SendMessage(string.Format(GetString("Message.SetToSeconds"), sec), 0);
            }
            else SendMessage($"{GetString("Message.MessageWaitHelp")}\n{GetString("ForExample")}:\n/{args[0]} 3", 0);
        }

        [ChatCommand("say")]
        [ChatCommandLevel(UsageLevel.Host)]
        public static void Say(PlayerControl player, string[] args)
        {
            if (args.Length > 1)
                SendMessage(args.Skip(1).Join(delimiter: " "), title: $"<#ff0000>{GetString("MessageFromTheHost")}</color>");
        }

        [ChatCommand("settask", "stt")]
        [ChatCommandLevel(UsageLevel.Host)]
        [ChatCommandTime(UsageTime.InLobby)]
        public static void SetTask(PlayerControl player, string[] args)
        {
            if (Main.HnSFlag || Main.NormalOptions == null) return;
            var chc = "";
            if (args.Length > 1 && int.TryParse(args[1], out var cot))
                if (Check(cot))
                {
                    Main.NormalOptions.SetInt(Int32OptionNames.NumCommonTasks, cot);
                    chc += Main.UsingJapanese ? $"通常タスクを{cot}にしました!\n" : $"CommonTask:{cot}\n";
                }
            if (args.Length > 2 && int.TryParse(args[2], out var lot))
                if (Check(lot))
                {
                    Main.NormalOptions.SetInt(Int32OptionNames.NumLongTasks, lot);
                    chc += Main.UsingJapanese ? $"ロングタスクを{lot}にしました!\n" : $"LongTask:{lot}\n";
                }
            if (args.Length > 3 && int.TryParse(args[3], out var sht))
                if (Check(sht))
                {
                    Main.NormalOptions.SetInt(Int32OptionNames.NumShortTasks, sht);
                    chc += Main.UsingJapanese ? $"ショートタスクを{sht}にしました!\n" : $"ShortTask:{sht}\n";
                }
            if (chc == "")
            {
                SendMessage($"/{args[0]}(/stt) Common Long Short", player.PlayerId);
                return;
            }
            GameOptionsSender.RpcSendOptions();
            SendMessage($"<size=70%>{chc}</size>");

            static bool Check(int n) => n >= 0 && n <= 99;
        }

        [ChatCommand("kc")]
        [ChatCommandLevel(UsageLevel.Host)]
        [ChatCommandTime(UsageTime.InLobby)]
        public static void KillCooldown(PlayerControl player, string[] args)
        {
            if (Main.HnSFlag || Main.NormalOptions == null) return;
            if (args.Length > 1 && float.TryParse(args[1], out var fl))
            {
                if (fl <= 0) fl = 0.00000000000000001f;
                Main.NormalOptions.SetFloat(FloatOptionNames.KillCooldown, fl);
            }
            GameOptionsSender.RpcSendOptions();
            try
            {
                StringOptionStartPatch.all.Do(x =>
                {
                    x.Value = Main.NormalOptions.GetInt(x.stringOptionName);
                    x.ValueText.text = Translator.GetString(x.Values[x.Value]);
                });
                NumberOptionStartPatch.all.Do(x =>
                {
                    var opt = x.intOptionName is Int32OptionNames.Invalid ? Main.NormalOptions.GetFloat(x.floatOptionName) : Main.NormalOptions.GetInt(x.intOptionName);
                    x.Value = opt;
                    x.ValueText.text = x.data.GetValueString(opt);
                });
            }
            catch { }
        }

        [ChatCommand("exile")]
        [ChatCommandLevel(UsageLevel.Host)]
        [ChatCommandTime(UsageTime.InGame)]
        public static void Exile(PlayerControl player, string[] args)
        {
            if (args.Length < 2 || !int.TryParse(args[1], out int id)) return;
            GetPlayerById(id)?.RpcExileV3();
        }

        [ChatCommand("kill")]
        [ChatCommandLevel(UsageLevel.Host)]
        [ChatCommandTime(UsageTime.InGame)]
        public static void Kill(PlayerControl player, string[] args)
        {
            if (args.Length < 2 || !int.TryParse(args[1], out int id2)) return;
            GetPlayerById(id2)?.RpcMurderPlayer(GetPlayerById(id2), true);
        }

        [ChatCommand("allplayertp", "apt")]
        [ChatCommandLevel(UsageLevel.Host)]
        [ChatCommandTime(UsageTime.InLobby)]
        public static void AllPlayerTeleport(PlayerControl player, string[] args)
        {
            if (!Main.IsCs()) return;
            foreach (var tp in PlayerCatch.AllPlayerControls)
            {
                Vector2 position = new(0.0f, 0.0f);
                tp.RpcSnapToForced(position);
            }
        }

        [ChatCommand("revive", "rev")]
        public static void Revive(PlayerControl player, string[] args)
        {
            if (!DebugModeManager.EnableDebugMode.GetBool()) return;
            //まぁ・・・期待してるような動作はしない。
            var revplayer = player;
            if (args.Length >= 2 && int.TryParse(args[1], out int revid))
            {
                revplayer = GetPlayerById(revid);
                if (revplayer == null) revplayer = player;
            }
            //ループ条件誤り(i == 20は初回からfalse)で一度も実行されていなかったため単文に修正
            revplayer.Data.IsDead = false;
        }

        [ChatCommand("id")]
        public static void Id(PlayerControl player, string[] args)
        {
            var sendchatid = "";
            foreach (var pc in PlayerCatch.AllPlayerControls)
            {
                sendchatid = $"{sendchatid}{pc.PlayerId}:{pc.name}\n";
            }
            SendMessage(sendchatid, player.PlayerId);
        }

        [ChatCommand("forceend", "fe")]
        [ChatCommandLevel(UsageLevel.Host)]
        public static void ForceEnd(PlayerControl player, string[] args)
        {
            if (!GameStates.InGame) return;
            SendMessage(GetString("ForceEndText"));
            GameManager.Instance.enabled = false;
            CustomWinnerHolder.WinnerTeam = CustomWinner.Draw;
            GameManager.Instance.RpcEndGame(GameOverReason.ImpostorDisconnect, false);
        }

        [ChatCommand("w")]
        [ChatCommandLevel(UsageLevel.Host)]
        public static void LastWins(PlayerControl player, string[] args)
        {
            ShowLastWins();
        }

        [ChatCommand("timer", "tr")]
        public static void Timer(PlayerControl player, string[] args)
        {
            if (!GameStates.IsInGame)
                ShowTimer(player.PlayerId);
        }

        [ChatCommand("tp")]
        public static void Teleport(PlayerControl player, string[] args)
        {
            if (!GameStates.IsLobby && Main.IsCs() && player.IsHost() && DebugModeManager.EnableTOHfDebugMode.GetBool())
            {
                var subArgs = args.Length < 2 ? "" : args[1];
                if (int.TryParse(subArgs, out var targetid))
                {
                    var target = GetPlayerById(targetid);
                    target?.RpcSnapToForced(player.GetTruePosition());
                }
            }
            else if (GameStates.IsLobby && args.Length >= 2 && Main.IsCs())
            {
                var subArgs = args[1];
                switch (subArgs)
                {
                    case "o":
                        player.RpcSnapToForced(new Vector2(3.0f, 0.0f));
                        break;
                    case "i":
                        player.RpcSnapToForced(new Vector2(0.0f, 0.0f));
                        break;
                }
            }
        }

        [ChatCommand("kf")]
        [ChatCommandTime(UsageTime.InGame)]
        public static void KillFlash(PlayerControl player, string[] args)
        {
            if (player.IsHost())
                AllPlayerKillFlash();
            else
                player.KillFlash(force: true);
        }

        [ChatCommand("MeeginInfo", "mi", "day")]
        public static void MeetingInfo(PlayerControl player, string[] args)
        {
            if (args.Length < 2)
            {
                if (GameStates.InGame)
                {
                    foreach (var messagedata in MeetingHudPatch.StartPatch.meetingsends)
                    {
                        if (messagedata.sentto is byte.MaxValue || messagedata.sentto == player.PlayerId)
                            SendMessage(messagedata.text, player.PlayerId, messagedata.title);
                    }
                }
            }
            else
            {
                var day = args[1];
                if (int.TryParse(day, out var _result))
                {
                    if (meetingsendhis.TryGetValue(_result, out var data))
                    {
                        foreach (var d in data)
                        {
                            if (d.sentto is byte.MaxValue || d.sentto == player.PlayerId)
                                SendMessage(d.text, player.PlayerId, d.title);
                        }
                    }
                }
            }
        }

        [ChatCommand("addwhite", "aw")]
        [ChatCommandLevel(UsageLevel.Host)]
        public static void AddWhite(PlayerControl player, string[] args)
        {
            if (args.Length < 2)
            {
                Logger.seeingame(Main.UsingJapanese ? "ロビーにいる全てのプレイヤーをホワイトリストに登録するぞ！"
                : "I'm whitelisting every player in the lobby!");
                foreach (var pc in AllPlayerControls)
                {
                    if (pc.PlayerId == player.PlayerId) continue;
                    BanManager.AddWhitePlayer(pc.GetClient());
                }
            }
            else
            {
                var targetname = args[1];
                var added = false;
                foreach (var pc in AllPlayerControls.Where(pc => (pc?.Data?.GetLogPlayerName() ?? "('ω')").RemoveDeltext(" ") == targetname))
                {
                    BanManager.AddWhitePlayer(pc.GetClient());
                    added = true;
                }
                if (!added)
                    SendMessage(Main.UsingJapanese ? $"{targetname}って名前のプレイヤーがいないよっ..." : "そんな名前のプレイヤーはいません！", 0);
            }
        }

        [ChatCommand("st", "setteam")]
        [ChatCommandLevel(UsageLevel.Host)]
        public static void SetTeam(PlayerControl player, string[] args, [ChatCommandInstance] ChatController __instance)
        {
            //モードがタスバトじゃない時はメッセージ表示
            if (Options.CurrentGameMode != CustomGameMode.TaskBattle)
            {
                __instance.AddChat(PlayerControl.LocalPlayer, Main.UsingJapanese ? "選択されているモードが<color=#9adfff>タスクバトル</color>のみ実行可能です。\nロビーにある設定から変えてみてね" : "Only the <color=#9adfff>Task Battle</color> mode is currently available. Try changing it from the settings in the lobby.");
                return;
            }

            if (!(GameStates.IsLobby && !GameStates.IsCountDown)) return;

            if (args.Length < 3)//引数がない場合
            {
                if (args.Length > 1 && args[1] == "None")
                {
                    TaskBattle.SelectedTeams.Clear();
                    SendMessage("チームをリセットしました。", player.PlayerId);
                    return;
                }

                StringBuilder tbSb = new();
                foreach (var (tbTeamId, tbPlayers) in TaskBattle.SelectedTeams)
                {
                    tbSb.Append($"・チーム{tbTeamId}\n");
                    foreach (var tbId in tbPlayers)
                        tbSb.Append(GetPlayerInfoById(tbId).PlayerName).Append('\n');
                    tbSb.Append('\n');
                }
                SendMessage($"現在のチーム:\n{tbSb}\n\n使用方法: 設定: /st プレイヤーid チーム番号\nリセット: /st None\nプレイヤーid確認方法: /id", player.PlayerId);
                return;
            }

            if (byte.TryParse(args[1], out var stPlayerId) && byte.TryParse(args[2], out var stTeamId))
            {
                List<byte> stData;
                TaskBattle.SelectedTeams.Values.Do(players => players.Remove(stPlayerId));
                TaskBattle.SelectedTeams.DoIf(teamData => teamData.Value.Count < 1, teamData => TaskBattle.SelectedTeams.Remove(teamData.Key));
                stData = TaskBattle.SelectedTeams.TryGetValue(stTeamId, out stData) ? stData : new();
                stData.Add(stPlayerId);
                TaskBattle.SelectedTeams[stTeamId] = stData;
                SendMessage($"{GetPlayerById(stPlayerId)?.name ?? stPlayerId.ToString()}をチーム{stTeamId}に設定しました！", player.PlayerId);
                return;
            }
            SendMessage("引数の値が正しくありません。", player.PlayerId);
        }

        // ---- 以下、TOHf デバッグモード限定コマンド ----

        [ChatCommand("changerole", "cr")]
        [ChatCommandLevel(UsageLevel.Host)]
        public static void ChangeRole(PlayerControl player, string[] args)
        {
            if (!DebugModeManager.EnableTOHfDebugMode.GetBool()) return;
            var subArgs = args.Length < 2 ? "" : args[1];
            var pc = player;
            if (args.Length > 2 && int.TryParse(args[2], out var taisho))
            {
                pc = GetPlayerById(taisho);
                if (pc == null) pc = player;
            }
            if (GetRoleByInputName(subArgs, out var role, true))
            {
                if (GameStates.InGame)
                {
                    NameColorManager.RemoveAll(pc.PlayerId);
                    pc.RpcSetCustomRole(role, true, true);
                }
                else
                {
                    if (role.IsAddOn() || role.IsGhostRole() || role.IsLovers()) return;
                    Main.HostRole = role;
                    var rolename = ColorString(GetRoleColor(role), GetString($"{role}"));
                    SendMessage($"ホストの役職を{rolename}にするよっ!!");
                }
            }
            else
            {
                if (Main.HostRole == CustomRoles.NotAssigned) SendMessage("役職変更に失敗したよ(´・ω・｀)", player.PlayerId);
                else
                {
                    Main.HostRole = CustomRoles.NotAssigned;
                    SendMessage("役職固定をリセットしたよっ!", player.PlayerId);
                }
            }
        }

        [ChatCommand("fps")]
        [ChatCommandLevel(UsageLevel.Host)]
        public static void Fps(PlayerControl player, string[] args)
        {
            if (!DebugModeManager.EnableTOHfDebugMode.GetBool() || !DebugModeManager.AmDebugger) return;
            CredentialsPatch.a = true;
            _ = new LateTask(() =>
            {
                CredentialsPatch.a = false;
                float goukei = 0;
                int count = 0;
                float min = 100;
                float max = 0;
                foreach (var fps in CredentialsPatch.fpss)
                {
                    count++;
                    goukei += fps;
                    if (min > fps) min = fps;
                    if (max < fps) max = fps;
                }
                SendMessage($"ave->{goukei / count} ({count})\nmin->{min} max->{max}");
                CredentialsPatch.fpss.Clear();
            }, 5, "a", true);
        }

        [ChatCommand("wi")]
        [ChatCommandLevel(UsageLevel.Host)]
        public static void WikiCopy(PlayerControl player, string[] args)
        {
            if (!DebugModeManager.EnableTOHfDebugMode.GetBool()) return;
            var subArgs = args.Length < 2 ? "" : args[1];
            if (GetRoleByInputName(subArgs, out var role, true))
            {
                if (role.GetRoleInfo()?.Description?.WikiText is not null and not "")
                {
                    ClipboardHelper.PutClipboardString(role.GetRoleInfo().Description.WikiText);
                    SendMessage($"{role}のwikiコピーしたよっ", player.PlayerId);
                    GetRolesInfo(subArgs, player.PlayerId);
                }
                else
                {
                    string str = GetWikitext(role);
                    ClipboardHelper.PutClipboardString(str);
                    SendMessage($"{role}のwikiコピーしたよっ", player.PlayerId);
                    GetRolesInfo(subArgs, player.PlayerId);
                }
            }
        }

        [ChatCommand("wiop")]
        [ChatCommandLevel(UsageLevel.Host)]
        public static void WikiOptionCopy(PlayerControl player, string[] args)
        {
            if (!DebugModeManager.EnableTOHfDebugMode.GetBool()) return;
            var subArgs = args.Length < 2 ? "" : args[1];
            if (GetRoleByInputName(subArgs, out var role, true))
            {
                if (role.GetRoleInfo()?.Description?.WikiOpt is not null and not "")
                {
                    ClipboardHelper.PutClipboardString(role.GetRoleInfo().Description.WikiOpt);
                    SendMessage($"{role}の設定コピーしたよっ", player.PlayerId);
                    GetRolesInfo(subArgs, player.PlayerId);
                }
                else
                {
                    var builder = new StringBuilder(256);
                    var sb = new StringBuilder();
                    if (Options.CustomRoleSpawnChances.TryGetValue(role, out var op))
                        RoleDescription.wikiOption(op, ref sb);

                    if (sb.ToString().RemoveHtmlTags() is not null and not "")
                    {
                        builder.Append($"\n## 設定\n").Append("|設定名|(設定値 / デフォルト値)|説明|\n").Append("|-----|----------------------|----|\n");
                        builder.Append($"{sb.ToString().RemoveHtmlTags()}\n");
                    }

                    ClipboardHelper.PutClipboardString(builder.ToString());
                    SendMessage($"{role}の設定コピーしたよっ", player.PlayerId);
                    GetRolesInfo(subArgs, player.PlayerId);
                }
            }
        }

        [ChatCommand("dgm")]
        [ChatCommandLevel(UsageLevel.Host)]
        [ChatCommandTime(UsageTime.InGame)]
        public static void DontGameSet(PlayerControl player, string[] args)
        {
            if (!DebugModeManager.EnableTOHfDebugMode.GetBool()) return;
            Main.DontGameSet = !Main.DontGameSet;
            SendMessage($"ゲームを終了しない設定を{Main.DontGameSet}にしたよっ!!");
        }

        [ChatCommand("debug", "dbg", "d")]
        [ChatCommandLevel(UsageLevel.Host)]
        public static void Debug(PlayerControl player, string[] args)
        {
            if (!DebugModeManager.EnableTOHfDebugMode.GetBool()) return;
            var subArgs = args.Length < 2 ? "" : args[1];
            switch (subArgs)
            {
                case "noimp":
                case "ni":
                    Main.NormalOptions.NumImpostors = 0;
                    break;
                case "setimp":
                case "si":
                    int d = 0;
                    var siArg = args.Length < 3 ? "0" : args[2];
                    if (int.TryParse(siArg, out d))
                    {
                        Logger.Info($"変換に成功-{d}", "setimp");
                    }
                    Main.NormalOptions.NumImpostors = d;
                    break;
                case "antiblackout":
                case "abo":
                    Main.DebugAntiblackout = !Main.DebugAntiblackout;
                    Logger.seeingame($"AntiBlockOut: {Main.DebugAntiblackout}");
                    break;
                case "winneradd":
                case "winadd":
                case "wa":
                    byte wid;
                    var waArg = args.Length < 3 ? "0" : args[2];
                    if (byte.TryParse(waArg, out wid))
                    {
                        Logger.Info($"変換に成功-{wid}", "winset");
                    }
                    CustomWinnerHolder.WinnerIds.Add(wid);
                    break;
                case "abort":
                case "a":
                    GameManager.Instance.LogicFlow.CheckEndCriteria();
                    GameManager.Instance.RpcEndGame(GameOverReason.ImpostorsByKill, false);
                    break;
                case "emptynickname":
                case "en":
                    Main.nickName = "<size=0>";
                    break;
                case "checkrole":
                case "chr":
                    StringBuilder sb = new();
                    foreach (var pc in PlayerCatch.AllPlayerControls)
                        sb.Append(pc.PlayerId + ": " + pc.name + " => " + pc.GetCustomRole() + "\n");
                    SendMessage(sb.ToString(), player.PlayerId);
                    break;
                case "alltags":
                case "at":
                    var name2 = string.Join(" ", args.Skip(2)).Trim();
                    if (string.IsNullOrEmpty(name2))
                    {
                        Main.nickName = "";
                        break;
                    }
                    if (name2.StartsWith(" ")) break;
                    name2 = RegexHelper.GetRegex(@"size=(\d+)").Replace(name2, "<size=$1>");
                    name2 = RegexHelper.GetRegex(@"pos=(\d+)").Replace(name2, "<pos=$1em>");
                    name2 = RegexHelper.GetRegex(@"space=(\d+)").Replace(name2, "<space=$1em>");
                    name2 = RegexHelper.GetRegex(@"line-height=(\d+)").Replace(name2, "<line-height=$1%>");
                    name2 = RegexHelper.GetRegex(@"space=(\d+)").Replace(name2, "<space=$1em>");
                    name2 = RegexHelper.GetRegex(@"color=(\w+)").Replace(name2, "<color=$1>");

                    name2 = name2.Replace("\\n", "\n").Replace("しかくうう", "■").Replace("/l-h", "</line-height>");
                    Main.nickName = name2; //これは何かって..? 気にしちゃﾏｹだ！
                    break;
                case "kill":
                case "k":
                    byte pcid;
                    byte seerid;
                    if (args.Length > 3 && byte.TryParse(args[2], out pcid) && byte.TryParse(args[3], out seerid))
                    {
                        var pc = GetPlayerById(pcid);
                        var seer = GetPlayerById(seerid);
                        MessageWriter writer = AmongUsClient.Instance.StartRpcImmediately(pc.NetId, (byte)RpcCalls.MurderPlayer, SendOption.Reliable, seer.GetClientId());
                        writer.WriteNetObject(pc);
                        writer.Write((int)ExtendedPlayerControl.SuccessFlags);
                        AmongUsClient.Instance.FinishRpcImmediately(writer);
                    }
                    break;
                case "resetcamera":
                case "rc":
                    if (args.Length < 3 || !int.TryParse(args[2], out int id3)) break;
                    GetPlayerById(id3)?.ResetPlayerCam(1f);
                    break;
                case "resetdoorairship":
                case "rda":
                    AirShipElectricalDoors.Initialize();
                    break;
                case "getvoice":
                case "gv":
                    foreach (var r in Yomiage.GetvoiceListAsync().Result)
                        Logger.Info(r.Value, "VoiceList");
                    break;
                case "revive":
                case "rev":
                case "r":
                    if (args.Length < 3 || !byte.TryParse(args[2], out byte idr)) break;
                    var revpc = GetPlayerById(idr);
                    revpc.Data.IsDead = false;
                    player.SetDirtyBit(0b_1u << idr);
                    AmongUsClient.Instance.SendAllStreamedObjects();
                    break;
                case "updatename":
                case "un":
                    UtilsNotifyRoles.NotifyRoles();
                    break;
                // tohf
                case "welcome":
                case "wel":
                    var _text = SystemMessageManager.GetWelcomeMessage();
                    SendMessage($"{_text}", 0, $"<{Main.SubModColor}>【Welcome To \"{Main.ForkId}\" Lobby】");
                    break;
                case "taskupdatesound":
                case "tu":
                    _ = SoundManager.Instance.PlaySound(DestroyableSingleton<HudManager>.Instance.TaskUpdateSound, false, 0.8f);
                    break;

                case "taskcompletesound":
                case "tc":
                    _ = SoundManager.Instance.PlaySound(DestroyableSingleton<HudManager>.Instance.TaskCompleteSound, false, 0.8f);
                    break;

                case "killsound":
                case "ks":
                    _ = SoundManager.Instance.PlaySound(player.KillSfx, false, 0.8f);
                    break;

                case "start":
                case "s":
                    subArgs = args.Length < 3 ? "" : args[2];
                    switch (subArgs)
                    {
                        case "meeting":
                        case "mtg":
                        case "m":
                            ReportDeadBodyPatch.ExReportDeadBody(player, player.GetNetworkedPlayerInfo(), false, "強制会議(デバッグ機能)", Main.ModColor);
                            break;

                        case "game":
                        case "g":
                            GameStartManager.Instance.BeginGame();
                            break;
                    }
                    break;

                case "end":
                case "e":
                    subArgs = args.Length < 3 ? "" : args[2];
                    switch (subArgs)
                    {
                        case "meeting":
                        case "mtg":
                        case "m":
                            if (!GameStates.IsMeeting) break;
                            if (GameStates.ExiledAnimate || MeetingVoteManager.Instance == null || MeetingVoteManager.Instance.IsEndingMeeting) break;
                            Main.CanUseAbility = false;
                            AntiBlackout.SetRole();
                            MeetingVoteManager.Voteresult = GetString("voteskip") + "※Host";
                            AddGameLog("Vote", GetString("voteskip") + "※Host");
                            GameStates.CalledMeeting = false;
                            ExileControllerWrapUpPatch.AntiBlackout_LastExiled = null;
                            MeetingVoteManager.Instance.ClearAndEndMeeting();
                            break;
                        case "game":
                        case "g":
                            if (!GameStates.InGame) break;
                            SendMessage(GetString("ForceEndText"));
                            GameManager.Instance.enabled = false;
                            CustomWinnerHolder.WinnerTeam = CustomWinner.Draw;
                            GameManager.Instance.RpcEndGame(GameOverReason.ImpostorDisconnect, false);
                            break;
                    }
                    break;

#if DEBUG
                case "ondebugmode":
                    TohfDebugModeManager.IsPowerfulDebuggingMode = true;
                    break;

                case "offdebugmode":
                    TohfDebugModeManager.IsPowerfulDebuggingMode = false;
                    break;

                case "switchdebugmode":
                    TohfDebugModeManager.IsPowerfulDebuggingMode = !TohfDebugModeManager.IsPowerfulDebuggingMode;
                    break;
#endif

                case "superspeed":
                case "ss":
                    if (args.Length > 1 && byte.TryParse(args[1], out byte ssId))
                        ssId.GetPlayerControl().RpcChangeSpeed(3f);
                    break;

                case "kick":
                    subArgs = args.Length < 3 ? "" : args[2];
                    if (!string.IsNullOrEmpty(subArgs) && byte.TryParse(subArgs, out byte idk))
                    {
                        AmongUsClient.Instance.KickPlayer(idk.GetPlayerControl()?.GetClientId() ?? -1, false);
                    }
                    break;

                case "ban":
                    subArgs = args.Length < 3 ? "" : args[2];
                    if (!string.IsNullOrEmpty(subArgs) && byte.TryParse(subArgs, out byte idb))
                    {
                        AmongUsClient.Instance.KickPlayer(idb.GetPlayerControl()?.GetClientId() ?? -1, true);
                    }
                    break;

                case "teleportmyposition":
                case "tmp":
                case "tm":
                    PlayerControl p = null;
                    if (args.Length > 1 && int.TryParse(args[2], out int resultttt) && (p = resultttt.GetPlayerControl()) != null)
                    {
                        p.RpcSnapToForced(player.GetPos());
                    }
                    break;

                case "setrole":
                case "sr":
                    if (args.Length > 2 && byte.TryParse(args[1], out byte result_id) && GetRoleByInputName(args[2], out CustomRoles result_role, true))
                    {
                        result_id.GetPlayerControl().RpcSetCustomRole(result_role);
                    }
                    break;
            }
        }
    }
}