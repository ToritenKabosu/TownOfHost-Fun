using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using AmongUs.Data;
using AmongUs.GameOptions;
using HarmonyLib;
using Hazel;
using Il2CppInterop.Runtime.InteropTypes;
using InnerNet;
using TownOfHost.Attributes;
using TownOfHost.Modules;
using TownOfHost.Patches;
using TownOfHost.Roles;
using TownOfHost.Roles.AddOns.Common;
using TownOfHost.Roles.AddOns.Impostor;
using TownOfHost.Roles.AddOns.Neutral;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using TownOfHost.Roles.Crewmate;
using TownOfHost.Roles.Ghost;
using UnityEngine;
using static TownOfHost.Translator;
using static TownOfHost.UtilsRoleText;

namespace TownOfHost
{
    public static class Utils
    {
        public static bool IsActive(SystemTypes type)
        {
            if (GameStates.IsFreePlay && CustomSpawnEditor.ActiveEditMode) return false;
            if (ShipStatus.Instance is null) return false;
            // ないものはfalse
            if (!ShipStatus.Instance.Systems.ContainsKey(type))
            {
                return false;
            }
            int mapId = Main.NormalOptions.MapId;
            switch (type)
            {
                case SystemTypes.Electrical:
                    {
                        var SwitchSystem = ShipStatus.Instance.Systems[type].Cast<SwitchSystem>();
                        return SwitchSystem != null && SwitchSystem.IsActive;
                    }
                case SystemTypes.Reactor:
                    {
                        if (mapId == 2) return false;
                        else
                        {
                            var ReactorSystemType = ShipStatus.Instance.Systems[type].Cast<ReactorSystemType>();
                            return ReactorSystemType != null && ReactorSystemType.IsActive;
                        }
                    }
                case SystemTypes.Laboratory:
                    {
                        if (mapId != 2) return false;
                        var ReactorSystemType = ShipStatus.Instance.Systems[type].Cast<ReactorSystemType>();
                        return ReactorSystemType != null && ReactorSystemType.IsActive;
                    }
                case SystemTypes.LifeSupp:
                    {
                        if (mapId is 2 or 4) return false;
                        var LifeSuppSystemType = ShipStatus.Instance.Systems[type].Cast<LifeSuppSystemType>();
                        return LifeSuppSystemType != null && LifeSuppSystemType.IsActive;
                    }
                case SystemTypes.Comms:
                    {
                        if (mapId is 1 or 5)
                        {
                            var HqHudSystemType = ShipStatus.Instance.Systems[type].Cast<HqHudSystemType>();
                            return HqHudSystemType != null && HqHudSystemType.IsActive;
                        }
                        else
                        {
                            var HudOverrideSystemType = ShipStatus.Instance.Systems[type].Cast<HudOverrideSystemType>();
                            return HudOverrideSystemType != null && HudOverrideSystemType.IsActive;
                        }
                    }
                case SystemTypes.HeliSabotage:
                    {
                        var HeliSabotageSystem = ShipStatus.Instance.Systems[type].Cast<HeliSabotageSystem>();
                        return HeliSabotageSystem != null && HeliSabotageSystem.IsActive;
                    }
                case SystemTypes.MushroomMixupSabotage:
                    {
                        var mushroomMixupSabotageSystem = ShipStatus.Instance.Systems[type].TryCast<MushroomMixupSabotageSystem>();
                        return mushroomMixupSabotageSystem != null && mushroomMixupSabotageSystem.IsActive;
                    }
                default:
                    return false;
            }
        }
        public static bool IsCriticalSabotage(this SystemTypes system) =>
        system is SystemTypes.Laboratory or SystemTypes.HeliSabotage or SystemTypes.Reactor or SystemTypes.LifeSupp;

        public static SystemTypes GetCriticalSabotageSystemType() => (MapNames)Main.NormalOptions.MapId switch
        {
            MapNames.Polus => SystemTypes.Laboratory,
            MapNames.Airship => SystemTypes.HeliSabotage,
            _ => SystemTypes.Reactor,
        };
        /// <param name="player">色表示にするプレイヤー</param>
        /// <param name="borudo">trueの場合ボールドで返します。</param>
        public static string GetPlayerColor(byte player, bool borudo = false)
        {
            var pc = PlayerCatch.GetPlayerById(player);
            if (pc == null) return "";
            var name = Main.AllPlayerNames.TryGetValue(player, out var N) ? N : pc.Data.PlayerName;
            /*if (borudo) return "<b>" + ColorString(Main.PlayerColors[player], $"{name}</b>");
            else*/
            return ColorString(Main.PlayerColors[player], $"{name}");
        }
        public static string GetPlayerColor(PlayerControl player, bool borudo = false) => GetPlayerColor(player.PlayerId, borudo);
        /// <param name="player">色表示にするプレイヤー</param>
        /// <param name="borudo">trueの場合ボールドで返します。</param>
        public static string GetPlayerColor(NetworkedPlayerInfo player, bool borudo = false)
        {
            if (player == null) return "";
            var name = player.PlayerName;
            /*if (borudo) return "<b>" + ColorString(Main.PlayerColors[player.PlayerId], $"{name}</b>");
            else*/
            return ColorString(Main.PlayerColors[player.PlayerId], $"{name}");
        }
        //誰かが死亡したときのメソッド
        public static void TargetDies(MurderInfo info)
        {
            PlayerControl killer = info.AppearanceKiller, target = info.AttemptTarget;

            if (!target.Data.IsDead || GameStates.IsMeeting) return;

            List<PlayerControl> Players = new();
            foreach (var seer in PlayerCatch.AllPlayerControls)
            {
                if (KillFlashCheck(info, seer))
                {
                    seer.KillFlash();
                }
            }
        }
        public static bool KillFlashCheck(MurderInfo info, PlayerControl seer)
        {
            PlayerControl killer = info.AppearanceKiller, target = info.AttemptTarget;

            if (seer.Is(CustomRoles.GM)) return true;

            if (seer.Data.IsDead && (Options.GhostCanSeeKillflash.GetBool() || !Options.GhostOptions.GetBool()) && !seer.Is(CustomRoles.AsistingAngel) && (!seer.IsGhostRole() || Options.GhostRoleCanSeeKillflash.GetBool()) && target != seer) return true;
            if (seer.Data.IsDead || killer == seer || target == seer) return false;

            //ラスポスで付いてるのに！とかが一応ありえる。
            var check = false;

            if (seer.GetRoleClass() is IKillFlashSeeable killFlashSeeable)
            {
                if (Amnesia.CheckAbility(seer))
                {
                    var role = killFlashSeeable.CheckKillFlash(info);
                    if (role is null) return false;
                    check |= role is true;
                }
            }


            if (seer.Is(CustomRoles.LastImpostor) && LastImpostor.GiveSeeing.GetBool()) check |= !IsActive(SystemTypes.Comms) || LastImpostor.SeeingCanSeeComms.GetBool();
            if (seer.Is(CustomRoles.LastNeutral) && LastNeutral.GiveSeeing.GetBool()) check |= !IsActive(SystemTypes.Comms) || LastNeutral.SeeingCanSeeComms.GetBool();

            if (RoleAddAddons.GetRoleAddon(seer.GetCustomRole(), out var data, seer, subrole: CustomRoles.Seeing))
                if (data.GiveSeeing.GetBool()) check |= !IsActive(SystemTypes.Comms) || data.SeeingCanSeeComms.GetBool();

            if (SuddenDeathMode.SuddenCanSeeKillflash.GetBool()) return true;

            return check || seer.GetCustomRole() switch
            {
                // IKillFlashSeeable未適用役職はここに書く
                _ => (seer.Is(CustomRoleTypes.Madmate) && Options.MadmateCanSeeKillFlash.GetBool())
                || (seer.Is(CustomRoles.Seeing) && (!IsActive(SystemTypes.Comms) || Seeing.OptionCanSeeActiveComms.GetBool()))
            };
        }
        public static bool NowKillFlash = false;
        public static void KillFlash(this PlayerControl player, bool force = false)
        {
            //キルフラッシュ(ブラックアウト+リアクターフラッシュ)の処理
            bool ReactorCheck = IsActive(GetCriticalSabotageSystemType());

            var Duration = Options.KillFlashDuration.GetFloat();
            if (ReactorCheck) Duration += 0.2f; //リアクター中はブラックアウトを長くする

            //実行
            var state = PlayerState.GetByPlayerId(player.PlayerId);
            if (!force && !GameStates.CalledMeeting) state.IsBlackOut = true; //ブラックアウト
            if (player.IsModClient() && !force)
            {
                if (player.PlayerId == 0)
                {
                    FlashColor(new(1f, 0f, 0f, 0.5f));
                    if (Constants.ShouldPlaySfx()) RPC.PlaySound(player.PlayerId, Sounds.KillSound);
                }
                else
                {
                    var flashTargetClientId = player.GetClientId();
                    if (flashTargetClientId >= 0)
                    {
                        var sender = AmongUsClient.Instance.StartRpcImmediately(PlayerControl.LocalPlayer.NetId, (byte)CustomRPC.SyncModSystem, SendOption.None, flashTargetClientId);
                        sender.Write((int)RPC.ModSystem.ShowKillFlash);
                        sender.Write(player.PlayerId);
                        AmongUsClient.Instance.FinishRpcImmediately(sender);
                    }
                }
            }
            else if (!ReactorCheck) player.ReactorFlash(0f); //リアクターフラッシュ
            player.MarkDirtySettings();
            _ = new LateTask(() =>
            {
                if (!GameStates.CalledMeeting) state.IsBlackOut = false; //ブラックアウト解除
                player.MarkDirtySettings();
            }, Options.KillFlashDuration.GetFloat(), "RemoveKillFlash");
        }
        public static void AllPlayerKillFlash()
        {
            if (SuddenDeathMode.NowSuddenDeathMode || Options.CurrentGameMode is CustomGameMode.MurderMystery) return;

            if (IsActive(SystemTypes.Reactor) || IsActive(SystemTypes.HeliSabotage))
            {
                foreach (var pc in PlayerCatch.AllPlayerControls)
                {
                    pc.KillFlash(true);
                }
                return;
            }
            var systemtypes = GetCriticalSabotageSystemType();
            ShipStatus.Instance.RpcUpdateSystem(systemtypes, 128);

            NowKillFlash = true;
            _ = new LateTask(() =>
            {
                if (!GameStates.IsInGame || ShipStatus.Instance == null || PlayerControl.LocalPlayer == null || AmongUsClient.Instance == null)
                {
                    NowKillFlash = false;
                    return;
                }
                ShipStatus.Instance.RpcUpdateSystem(systemtypes, 16);

                if (Main.NormalOptions != null && Main.NormalOptions.MapId == 4) //Airship用
                {
                    var player = PlayerCatch.AllAlivePlayerControls.FirstOrDefault(pc => pc.PlayerId != PlayerControl.LocalPlayer.PlayerId);
                    if (player == null) player = PlayerControl.LocalPlayer;

                    MessageWriter messageWriter = AmongUsClient.Instance.StartRpcImmediately(ShipStatus.Instance.NetId, (byte)RpcCalls.UpdateSystem, SendOption.None, AmongUsClient.Instance.HostId);
                    messageWriter.Write((byte)systemtypes);
                    messageWriter.WriteNetObject(player);
                    messageWriter.Write((byte)17);
                    AmongUsClient.Instance.FinishRpcImmediately(messageWriter);
                }
            }, Options.KillFlashDuration.GetFloat(), "Fix Reactor");
            _ = new LateTask(() => NowKillFlash = false, Options.KillFlashDuration.GetFloat() * 2, "", true);
        }
        public static void BlackOut(this IGameOptions opt, bool IsBlackOut)
        {
            if (IsBlackOut)
            {
                opt.SetFloat(FloatOptionNames.ImpostorLightMod, 0);
                opt.SetFloat(FloatOptionNames.CrewLightMod, 0);
            }
            return;
        }
        public static bool CanDeathReasonKillerColor(this byte playerId)
        {
            var pc = PlayerCatch.GetPlayerById(playerId);
            if (pc == null) return false;
            var isAlive = pc.IsAlive();
            var GhostRole = pc.IsGhostRole();
            if (!isAlive && GhostRole) return Options.GhostRoleCanSeeKillerColor.GetBool();
            if (!isAlive && !GhostRole) return Options.GhostCanSeeKillerColor.GetBool() || !Options.GhostOptions.GetBool();
            return false;
        }
        public static string GetVitalText(byte playerId, bool? RealKillerColor = false, bool alivecolor = true)
        {
            var state = PlayerState.GetByPlayerId(playerId);

            if (state == null) return GetString("DeathReason.Disconnected");

            string deathReason = state.IsDead ? GetString("DeathReason." + state.DeathReason) : GetString("Alive");
            switch (RealKillerColor)
            {
                case true:
                    {
                        var KillerId = state.GetRealKiller();
                        if (alivecolor is false && KillerId == byte.MaxValue) return deathReason;
                        //rgb(97, 128, 163)
                        Color color = KillerId != byte.MaxValue && Main.PlayerColors.TryGetValue(KillerId, out var killerColor)
                            ? killerColor
                            : (state.DeathReason == CustomDeathReason.etc ? new Color32(97, 128, 163, 255) : new Color32(120, 120, 120, 255));
                        deathReason = ColorString(color, deathReason);
                    }
                    break;
                case null:
                    deathReason = $"<#80ffdd>{deathReason}</color>";
                    break;
            }
            return deathReason;
        }
        public static string GetDeathReason(CustomDeathReason status)
        {
            return GetString("DeathReason." + Enum.GetName(typeof(CustomDeathReason), status));
        }
        public static void ShowTimer(byte PlayerId = byte.MaxValue) => SendMessage(GetTimer(), PlayerId);
        public static string GetTimer()
        {
            var sb = new StringBuilder();
            float timerValue = GameStartManagerPatch.GetTimer();
            int minutes = (int)timerValue / 60;
            int seconds = (int)timerValue % 60;
            return $"{minutes:00}:{seconds:00}";
        }
        public enum CommandPermissions
        {
            Host,
            ModClient,
            Everyone,
            Debug
        }
        public record HelpCommand(
            CommandPermissions Permission,
            string CommandKey,
            string[]? Abbreviation = null,
            string? DescKey = null,
            Func<bool>? Condition = null
            );
        private static readonly HelpCommand[] AllCommands =
        [
            // Host
            new(CommandPermissions.Host, "rename", ["r"]),
            new(CommandPermissions.Host, "dis"),
            new(CommandPermissions.Host, "sw"),
            new(CommandPermissions.Host, "forceend", ["fe"]),
            new(CommandPermissions.Host, "mw"),
            new(CommandPermissions.Host, "kf"),
            new(CommandPermissions.Host, "addwhite", ["aw"]),
            new(CommandPermissions.Host, "setplayerslimit", ["sp", "setplayers"]),
            new(CommandPermissions.Host, "destroylobby", ["dl"]),
            new(CommandPermissions.Host, "getpromotion", ["gp"]),

            new(CommandPermissions.Host, "tp apt", ["allplayertp"], Condition: () => GameStates.IsLobby && Main.IsCs()),

            // Mod Client
            new(CommandPermissions.ModClient, "dump"),

            // Everyone
            new(CommandPermissions.Everyone, "now", ["n"]),
            new(CommandPermissions.Everyone, "now role", ["n r"]),
            new(CommandPermissions.Everyone, "now set", ["n s"]),
            new(CommandPermissions.Everyone, "now winner", ["n w"]),
            new(CommandPermissions.Everyone, "now slot", ["n sl"]),
            new(CommandPermissions.Everyone, "now guard", ["n k"]),
            new(CommandPermissions.Everyone, "help now", ["h n"]),
            new(CommandPermissions.Everyone, "help roles", ["h r"]),
            new(CommandPermissions.Everyone, "help addons", ["h a"]),
            new(CommandPermissions.Everyone, "help modes", ["h m"]),
            new(CommandPermissions.Everyone, "myrole", ["m"]),
            new(CommandPermissions.Everyone, "meetinginfo", ["mi", "day"]),

            new(CommandPermissions.Everyone, "bt", Condition: () => CustomRolesHelper.CheckGuesser() || CustomRoles.Guesser.IsPresent()),
            new(CommandPermissions.Everyone, "impostorchat", ["ic"], Condition: () => Options.ImpostorHideChat.GetBool()),
            new(CommandPermissions.Everyone, "jackalchat", ["jc"], Condition: () => Options.JackalHideChat.GetBool()),
            new(CommandPermissions.Everyone, "loverschat", ["lc"], Condition: () => Options.LoversHideChat.GetBool()),
            new(CommandPermissions.Everyone, "connectingchat", ["cc"], Condition: () => Options.ConnectingHideChat.GetBool()),
            new(CommandPermissions.Everyone, "twinschat", ["tc"], Condition: () => Options.TwinsHideChat.GetBool()),
            new(CommandPermissions.Everyone, "lastresult", ["l"], Condition: () => GameStates.IsLobby),
            new(CommandPermissions.Everyone, "killlog", ["kl"], Condition: () => GameStates.IsLobby),
            new(CommandPermissions.Everyone, "timer", Condition: () => GameStates.IsLobby),
            new(CommandPermissions.Everyone, "voice", Condition: () => Main.UseYomiage.Value),
            new(CommandPermissions.Everyone, "tp o", Condition: () => GameStates.IsLobby && Main.IsCs()),
            new(CommandPermissions.Everyone, "tp i", Condition: () => GameStates.IsLobby && Main.IsCs()),

            // Debug
        ];
        public static void ShowHelp(byte to = 255)
        {
            StringBuilder text = new(GetString("CommandList") + "<size=60%><line-height=1.3pic>");
            CommandPermissions befonePermission = CommandPermissions.Debug;
            foreach (var cmd in AllCommands)
            {
                if (befonePermission != cmd.Permission)
                    text.Append($"<size=80%></line-height>\n<#8cffff>【~~~~~~~{GetString($"Only{cmd.Permission}")}~~~~~~~】</color></size><line-height=1.3pic>");
                befonePermission = cmd.Permission;
                var name = cmd.CommandKey;
                var key = cmd.CommandKey.Replace(" ", "");

                if (cmd.Abbreviation is { Length: > 0 }) name += $"({string.Join(", ", cmd.Abbreviation)})";
                text.Append($"\n/cmd {name} - {GetString($"Command.{key}")}");
                if (!string.IsNullOrEmpty(cmd.DescKey)) text.Append($"\n    <size=70%>{GetString(cmd.DescKey)}</size>");
            }

            SendMessage(text.ToString(), to);
        }

        public static void SendMessage(string text, byte sendTo = byte.MaxValue, string title = "", bool checkl = true, bool isTowSend = false, bool setsize = false)
        {
            if (!AmongUsClient.Instance.AmHost) return;
            if (text.RemoveHtmlTags() == "") return;
            if (title == "") title = $"<{Main.SubModColor}>" + GetString($"DefaultSystemMessageTitle") + "</color>";
            if (IsRestriction() && isTowSend && title == "NonTitle") title = "";

            var towsend = "";
            if (text.Length > 280 || ((text.Split("\n")?.Count() ?? 0) > 13))
            {
                var sendtext = "";
                var alltext = text.Split("\n");
                (string size, string color, string hi, string b) tag = ("", "", "", "");
                var oldtext = text;
                var i = 0;
                for (i = 0; sendtext.Length < 280 || ((sendtext.Split("\n")?.Count() ?? 0) < 10); i++)
                {
                    if ((sendtext.Length + alltext[i].Length > 280 || ((sendtext.Split("\n")?.Count() ?? 0) > 10)) && i > 0)
                    {
                        break;
                    }
                    sendtext += $"{alltext[i]}\n";
                    var tagtex = alltext[i].RemoveText().RemoveDeltext("　").RemoveDeltext(" ").Split("<");
                    foreach (var tagtext in tagtex)
                    {
                        if (tagtext == "") continue;
                        switch (tagtext.Substring(0, 1))
                        {
                            case "s": if (!tagtext.Contains("sub")) tag.size = $"<{tagtext.Split(">")[0]}>"; break;
                            case "c": case "#": tag.color = $"<{tagtext.Split(">")[0]}>"; break;
                            case "l": tag.hi = $"<{tagtext.Split(">")[0]}>"; break;
                            case "b": tag.b = $"<{tagtext.Split(">")[0]}>"; break;
                            case "/":
                                switch (tagtext.Substring(1, 1))
                                {
                                    case "s": if (!tagtext.Contains("sub")) tag.size = ""; break;
                                    case "c": tag.color = ""; break;
                                    case "l": tag.hi = ""; break;
                                    case "b": tag.b = ""; break;
                                }
                                break;
                        }
                    }
                }
                i--;
                var send = "";
                for (var ii = i + 1; ii < alltext.Count(); ii++)
                {
                    send += $"{alltext[ii]}\n";
                }
                if (tag.color == "<#ffffff>") tag.color = "";
                towsend = $"{tag.b}{tag.hi}{tag.color}{tag.size}{send}";
                text = sendtext;
            }
            var textWithoutTags = text.RemoveHtmlTags();
            if (textWithoutTags.StartsWith("\n") || textWithoutTags.StartsWith("\r"))
            {
                var alltext = text.Split("\n");
                bool first = true;
                text = "";
                alltext.Do(t =>
                {
                    if (first)
                    {
                        text += t.RemoveDeltext("\n").RemoveDeltext("\r");
                        first = false;
                        return;
                    }
                    text += t + "\n";
                });
            }
            var fir = "<align=\"left\">";
            text = text.RemoveDeltext("color=#", "#").RemoveDeltext("FF>", ">");
            title = title.RemoveDeltext("color=#", "#").RemoveDeltext("FF>", ">");
            if (setsize is false) text = $"<size=70%>{(IsRestriction() ? "<#ffffff>" : "")}{text}";
            if (IsRestriction())
            {
                var sendtext = text;
                if (sendtext.RemoveHtmlTags().RemoveDeltext("\n") != "")
                {
                    if (!VersionInfoManager.GetCustomFlag(1))
                        sendtext = RegexHelper.GetRegex(@"(?s)<u>(.*?)</u>").Replace(text, m => $"<u><line-height=1.5em>{m.Groups[1].Value}</line-height></u>");
                    if (isTowSend && title == "") Main.MessagesToSend.Add(($" ", sendTo, $"{fir}{sendtext}"));
                    else Main.MessagesToSend.Add(($" ", sendTo, $"{fir}{title}\n{sendtext}"));
                }
            }
            else
                Main.MessagesToSend.Add(($"{fir}{text}", sendTo, $"{fir}{title}"));
            if (towsend is not "")
            {
                SendMessage(towsend, sendTo, IsRestriction() ? "NonTitle" : title, true, isTowSend: true);
            }
        }

        /// <summary> ホストがロビーでチャットする時に使用します </summary>
        public static void SendChat(string text)
        {
            if (GameStates.InGame) return;
            var name = Main.nickName == string.Empty ? DataManager.player.Customization.Name : Main.nickName;
            Main.MessagesToSend.Add((text, byte.MaxValue, name));
        }

        /// <param name="pc">seer</param>
        /// <param name="force">強制かつ全員に送信</param>
        public static void ApplySuffix(PlayerControl pc, bool force = false, bool countdown = false)
        {
            if (!AmongUsClient.Instance.AmHost) return;
            if (GameStates.IsOutro) return;
            if (GameStates.IsFreePlay) return;
            if (PlayerControl.LocalPlayer == null) return;

            var Iscountdown = countdown || GameStates.IsCountDown;
            string name = DataManager.player.Customization.Name;
            if (Main.nickName != "") name = Main.nickName;
            string n = name;
            bool RpcTimer = false;
            if (AmongUsClient.Instance.IsGameStarted)
            {
                if (!Camouflage.PlayerSkins.TryGetValue(PlayerControl.LocalPlayer.PlayerId, out var color)) return;

                if (Options.ColorNameMode.GetBool() && Main.nickName == "") name = Palette.GetColorName(color.ColorId);
            }
            else if (GameStates.IsLobby)
            {
                if (!Iscountdown)
                {
                    switch (Options.GetSuffixMode())
                    {
                        case SuffixModes.None:
                            break;
                        case SuffixModes.TOH:
                            name += $"<size=75%>(<{Main.ModColor}>TOH-F v{Main.PluginShowVersionWithDebugNumber})</color></size>";
                            break;
                        case SuffixModes.Streaming:
                            name += $"<size=75%>(<{Main.ModColor}>{GetString("SuffixMode.Streaming")})</color></size>";
                            break;
                        case SuffixModes.Recording:
                            name += $"<size=75%>(<{Main.ModColor}>{GetString("SuffixMode.Recording")})</color></size>";
                            break;
                        case SuffixModes.RoomHost:
                            name += $"<size=75%>(<{Main.ModColor}>{GetString("SuffixMode.RoomHost")})</color></size>";
                            break;
                        case SuffixModes.OriginalName:
                            name += $"<size=75%>(<{Main.ModColor}>{DataManager.player.Customization.Name})</color></size>";
                            break;
                        case SuffixModes.Timer:
                            if (GameStates.IsLocalGame
                            || Iscountdown) break;
                            float timerValue = GameStartManagerPatch.GetTimer();
                            if (timerValue < GameStartManagerPatch.Timer2 - 2 || GameStartManagerPatch.Timer2 < 25)
                                GameStartManagerPatch.Timer2 = timerValue;
                            timerValue = GameStartManagerPatch.Timer2;
                            int minutes = (int)timerValue / 60;
                            int seconds = (int)timerValue % 60;
                            string Color = "<#00ffff>";
                            if (minutes <= 4) Color = "<#9acd32>";//5分切ったら
                            if (minutes <= 2) Color = "<#ffa500>";//3分切ったら。
                            if (minutes <= 0) Color = "<#ff1919>";//1分切ったら。
                            name += $"<size=75%>({Color}{minutes:00}:{seconds:00}</color>)</size>";
                            RpcTimer = true;
                            break;
                    }
                }
            }
            //Dataのほう変えるのはなぁっておもいました。うん。
            if ((name != PlayerControl.LocalPlayer.name || countdown) && !PlayerControl.LocalPlayer.name.Contains("マーリン") && !PlayerControl.LocalPlayer.name.Contains("どちらも") && !RpcTimer && PlayerControl.LocalPlayer.CurrentOutfitType == PlayerOutfitType.Default)
            {
                if (0 < Main.MessagesToSend.Count)
                {
                    PlayerControl.LocalPlayer.RpcSetName(name);
                    if (!Iscountdown && GameStates.IsLobby) _ = new LateTask(() => ApplySuffix(null, force: true), 0.2f, "LobySetName", null);
                }
            }

            if (GameStates.IsLobby && !Iscountdown && !GameStates.InGame && (force || (pc.name != "Player(Clone)" && pc.PlayerId != PlayerControl.LocalPlayer.PlayerId && !pc.IsModClient())))
            {
                if (AmongUsClient.Instance.IsGameStarted) return;
                var sb = new StringBuilder();

                switch (Options.CurrentGameMode)
                {
                    case CustomGameMode.StandardHAS: sb.Append($"\r\n").Append(ColorString(Color.yellow, GetString("StandardHAS"))); break;
                    case CustomGameMode.HideAndSeek: sb.Append($"\r\n").Append(ColorString(Color.red, GetString("HideAndSeek"))); break;
                    case CustomGameMode.TaskBattle: sb.Append($"\r\n").Append(ColorString(Color.cyan, GetString("TaskBattle"))); break;
                    case CustomGameMode.SuddenDeath: sb.Append("\r\n").Append(ColorString(GetRoleColor(CustomRoles.Comebacker), GetString("SuddenDeathMode"))); break;
                    case CustomGameMode.MurderMystery: sb.Append("\r\n").Append($"<#1a389c>{GetString("MurderMystery")}"); break;
                }
                n = "<line-height=-100%>\n<b></line-height>" + name + $"\n<line-height=-200%>\n<size=60%><line-height=0%>{Main.ColorModNameCode} <#ffffff>v{Main.PluginShowVersionWithDebugNumber}</size><line-height=100%>\n<size=0> ";
                if (force)
                    PlayerCatch.AllPlayerControls.DoIf(x => x.name != "Player(Clone)" && x.PlayerId != PlayerControl.LocalPlayer.PlayerId && !x.IsModClient(), x => PlayerControl.LocalPlayer.RpcSetNamePrivate(n, true, x, true));
                else if (pc.PlayerId != PlayerControl.LocalPlayer.PlayerId)
                    PlayerControl.LocalPlayer.RpcSetNamePrivate(n, true, pc);
            }
        }

        static Dictionary<byte, HashSet<CustomRoles>> KillPowers;
        static Dictionary<byte, HashSet<CustomRoles>> GuardPowers;
        static Dictionary<CustomRoles, OptionItem> KillPowerOptions = new();
        static Dictionary<CustomRoles, OptionItem> GuardPowerOptions = new();
        public static OptionItem CreateKillPowerOption(SimpleRoleInfo roleInfo, int offset, Enum optName, int @default, OptionItem parent = null)
        {
            var opt = IntegerOptionItem.Create(roleInfo, offset, optName, new(1, 10, 1), @default, false, parent: parent);
            KillPowerOptions.Add(roleInfo.RoleName, opt);
            return opt;
        }
        public static OptionItem CreateGuardPowerOption(SimpleRoleInfo roleInfo, int offset, Enum optName, int @default, OptionItem parent = null)
        {
            var opt = IntegerOptionItem.Create(roleInfo, offset, optName, new(1, 10, 1), @default, false, parent: parent);
            GuardPowerOptions.Add(roleInfo.RoleName, opt);
            return opt;
        }
        public static OptionItem CreateGuardPowerOption(CustomRoles role, int id, string optName, TabGroup tab, int @default)
        {
            var opt = IntegerOptionItem.Create(id, optName, new(1, 10, 1), @default, tab, false);
            GuardPowerOptions.Add(role, opt);
            return opt;
        }
        public static void SendGuardDate(byte playerId = byte.MaxValue)
        {
            StringBuilder sb = new();

            sb.Append($"{GetString("GuardData")}\n<size=60%>{GetString("GuardDataInfo")}\n");
            sb.AppendLine($"<size=80%>-------------------------------------------</size>");

            KillPowers = Enumerable.Range(1, 10).ToDictionary(x => (byte)x, _ => new HashSet<CustomRoles>());
            KillPowers[1] = [];
            KillPowers[2] = [];
            KillPowers[3] = [];
            KillPowers[4] = [];
            KillPowers[5] = [];
            KillPowers[6] = [];
            KillPowers[7] = [];
            KillPowers[8] = [];
            KillPowers[9] = [];
            KillPowers[10] = [CustomRoles.ConnectSaver, CustomRoles.Shyboy, CustomRoles.Limiter, CustomRoles.EarnestWolf, CustomRoles.CurseMaker];
            foreach (var opt in KillPowerOptions)
            {
                KillPowers[(byte)opt.Value.GetInt()].Add(opt.Key);
            }

            GuardPowers = Enumerable.Range(1, 10).ToDictionary(x => (byte)x, _ => new HashSet<CustomRoles>());
            GuardPowers[1] = [CustomRoles.OneWolf, CustomRoles.Absorb];
            GuardPowers[2] = [];
            GuardPowers[3] = [];
            GuardPowers[4] = [];
            GuardPowers[5] = [];
            GuardPowers[6] = [];
            GuardPowers[7] = [];
            GuardPowers[8] = [];
            GuardPowers[9] = [CustomRoles.King, CustomRoles.Echo];
            GuardPowers[10] = [];
            foreach (var opt in GuardPowerOptions)
            {
                switch (opt.Key)
                {
                    case CustomRoles.VentOpener when !VentOpener.OptionBlockKill.GetBool(): continue;
                }
                GuardPowers[(byte)opt.Value.GetInt()].Add(opt.Key);
            }

            if (UltraStar.OptionCheckKill.GetBool())
                KillPowers[1].Add(CustomRoles.UltraStar);
            else
                KillPowers[2].Add(CustomRoles.UltraStar);

            string[] KillPowerColors =
            [
                "#99FF00",
                "#CCFF00",
                "#FFFF00",
                "#FFD500",
                "#FFB300",
                "#FF9500",
                "#FF7B00",
                "#FF6200",
                "#FF4800",
                "#FF2A00"
            ];
            string[] GuardPowerColors =
            [
                "#99FF00",
                "#8DFF4A",
                "#7DFF7D",
                "#6AF5A0",
                "#52F5B6",
                "#42F0C7",
                "#33EBCF",
                "#7CCCA8",
                "#3A91E6",
                "#0077CC"
            ];
            KillPowers = KillPowers.Where(kp => kp.Value.Count > 0).OrderByDescending(kp => kp.Key).ToDictionary(kp => kp.Key, kp => kp.Value);
            GuardPowers = GuardPowers.Where(gp => gp.Value.Count > 0).OrderByDescending(gp => gp.Key).ToDictionary(gp => gp.Key, gp => gp.Value);

            foreach (var power in KillPowers)
            {
                sb.AppendLine($"<size=80%><color={KillPowerColors[power.Key - 1]}>【~~~~~~~ {string.Format(GetString("KillPowerLv"), power.Key)} ~~~~~~~】</color></size>");
                if (power.Key == 1) sb.AppendLine(GetString("DeathReason.Kill"));
                foreach (var role in power.Value)
                {
                    string infotext = "";
                    /*
                    if (UltraStar.OptionCheckKill.GetBool() && role is CustomRoles.UltraStar)
                    {
                        killLv2.AddItem(role);
                        continue;
                    }
                    if (role is CustomRoles.NekoKabocha) infotext = $"({GetString("DeathReason.Revenge")})";
                    if (role is CustomRoles.Sniper) infotext = $"({GetString("DeathReason.Sniped")})";
                    if (role is CustomRoles.TeleportKiller) infotext = $"({GetString("DeathReason.TeleportKill")})";
                    if (role is CustomRoles.Bomber) infotext = $"({GetString("DeathReason.Bombed")})";
                    */
                    if (role.IsEnable())
                    {
                        sb.AppendLine($"{ColorString(GetRoleColor(role), '・' + GetString($"{role}"))}{infotext}");
                    }
                }
            }
            sb.AppendLine($"<size=80%>-------------------------------------------</size>");
            foreach (var power in GuardPowers)
            {
                sb.AppendLine($"<size=80%><color={GuardPowerColors[power.Key - 1]}>【~~~~~~~ {string.Format(GetString("GuardPowerLv"), power.Key)} ~~~~~~~】</color></size>");
                if (power.Key == 1) sb.AppendLine(GetString("Normal"));
                foreach (var role in power.Value)
                {
                    string infotext = "";
                    if (role.IsEnable())
                    {
                        sb.AppendLine($"{ColorString(GetRoleColor(role), '・' + GetString($"{role}"))}{infotext}");
                    }
                }
            }
            SendMessage(sb.ToString(), playerId, checkl: true);
        }
        #region AfterMeetingTasks
        public static bool CantUseVent;
        public static List<byte> RoleSendList = new();
        public static void AfterMeetingTasks()
        {
            MovingPlatformBehaviourPatch.SetPlatfrom();
            GameStates.CalledMeeting = false;
            //天秤会議だと送らない
            if (Balancer.Id == 255 && Balancer.target1 != 255 && Balancer.target2 != 255 && (!Options.firstturnmeeting || !MeetingStates.First))
            {
                foreach (var roleClass in CustomRoleManager.AllActiveRoles.Values)
                {
                    if (roleClass is Balancer balancer) balancer.BalancerAfterMeetingTasks();
                }
                GameStates.ExiledAnimate = false;
            }
            else
            {
                Balancer.AfterMeetingReset();
                if (!Options.firstturnmeeting || !MeetingStates.First)
                {
                    Amanojaku.Assign();
                    if (Amnesia.OptionCanRealizeDay.GetBool() && Amnesia.OptionRealizeDayCount.GetInt() <= UtilsGameLog.day)
                    {
                        foreach (var pc in PlayerCatch.AllPlayerControls)
                        {
                            if (pc.Is(CustomRoles.Amnesia))
                            {
                                if (!RoleSendList.Contains(pc.PlayerId)) RoleSendList.Add(pc.PlayerId);
                                Amnesia.RemoveAmnesia(pc.PlayerId);
                            }
                        }
                    }
                }
                foreach (var pc in PlayerCatch.AllPlayerControls)
                {
                    var roleClass = pc.GetRoleClass();
                    if (!Options.firstturnmeeting || !MeetingStates.First) roleClass?.AfterMeetingTasks();
                    pc.GetRoleClass()?.ChangeColor();//会議後、役職変更されてものやつ。
                }

                PlayerCatch.AllPlayerControls.Do(p =>
                {
                    p.GetNetworkedPlayerInfo()?.PlayerName = RegexHelper.GetRegex(@"<s>(.*?)</s>").Replace(p.GetNetworkedPlayerInfo()?.PlayerName, "");
                });

                if (!Options.firstturnmeeting || !MeetingStates.First)
                {
                    if (AsistingAngel.CanSetAsistTarget())
                    {
                        AsistingAngel.Limit++;
                    }

                    UtilsGameLog.day++;
                    UtilsGameLog.AddGameLogsub("\n" + string.Format(GetString("Message.Day").RemoveDeltext("【").RemoveDeltext("】"), UtilsGameLog.day).Color(Palette.Orange));
                }
            }

            if (AmongUsClient.Instance.AmHost)
            {
                if (Options.AirShipVariableElectrical.GetBool()) AirShipElectricalDoors.Initialize();
                DoorsReset.ResetDoors();
                // 空デデンバグ対応 会議後にベントを空にする
                var ventilationSystem = ShipStatus.Instance.Systems.TryGetValue(SystemTypes.Ventilation, out var systemType) ? systemType.TryCast<VentilationSystem>() : null;
                if (ventilationSystem != null)
                {
                    ventilationSystem.PlayersInsideVents.Clear();
                    ventilationSystem.IsDirty = true;
                }
                CoEnterVentPatch.VentPlayers.Clear();
                GuessManager.Reset();//会議後にリセット入れる
                GameStates.ExiledAnimate = false;
            }
        }
        #endregion
        public static void ChangeInt(ref int ChangeTo, int input, int max)
        {
            var tmp = ChangeTo * 10;
            tmp += input;
            ChangeTo = Math.Clamp(tmp, 0, max);
        }
        public static string PadRightV2(this object text, int num)
        {
            int bc = 0;
            var t = text.ToString();
            // UTF-8で1バイトになるのはASCII(0x00-0x7F)だけ
            foreach (char c in t) bc += c < 0x80 ? 1 : 2;
            return t?.PadRight(Mathf.Max(num - (bc - t.Length), 0));
        }
        #region Remove
        public static string RemoveHtmlTags(this string str) => RegexHelper.GetRegex("<[^>]*?>").Replace(str ?? "", "");
        public static string RemoveColorTags(this string str)
        {
            var removecolor = RegexHelper.GetRegex("</?color(=#[0-9a-fA-F]*)?>").Replace(str, "");
            removecolor = RegexHelper.GetRegex("<#[^>]*?>").Replace(removecolor, "");
            return removecolor;
        }
        public static string RemoveSizeTags(this string str) => RegexHelper.GetRegex("</?size[^>]*?>").Replace(str, "");
        public static string RemoveGiveAddon(this string str) => RegexHelper.GetRegex("を付与する").Replace(str, "");
        public static string RemoveSN(this string str) => RegexHelper.GetRegex("\n").Replace(str, "");
        public static string Changebr(this string str, bool nokosu) => RegexHelper.GetRegex("\n").Replace(str, $"{(nokosu ? "<br>\n" : "<br>")}");
        public static string RemoveaAlign(this string str) => RegexHelper.GetRegex("align").Replace(str, "");
        private static bool IsSimpleLiteralReplace(string del, string set)
        {
            if (set.Contains('$')) return false;
            for (int i = 0; i < del.Length; i++)
            {
                char c = del[i];
                if (c is '\\' or '.' or '+' or '*' or '?' or '^' or '$' or '(' or ')' or '[' or ']' or '{' or '}' or '|')
                    return false;
            }
            return true;
        }
        public static string RemoveDeltext(this string str, string del, string set = "")
        {
            if (string.IsNullOrEmpty(str) || string.IsNullOrEmpty(del)) return str;
            return IsSimpleLiteralReplace(del, set)
                ? str.Replace(del, set, StringComparison.Ordinal)
                : RegexHelper.GetRegex(del).Replace(str, set);
        }
        public static string RemoveText(this string str, bool Update = false)
        {
            bool Skip = false;
            string returns = "";
            if (Update)
            {
                for (var i = 0; i < str.Length; i++)
                {
                    string text = "";
                    text = str.Substring(i, 1);
                    if (text == RegexHelper.GetRegex("[0-9]").Replace(text, "")) continue;
                    returns += text;
                }
                return returns;
            }
            var sb = new StringBuilder(str.Length);
            for (var i = 0; i < str.Length; i++)
            {
                var text = str[i];

                {
                    if (text == '<')
                        Skip = true;
                    if (text == '>')
                    {
                        sb.Append('>');
                        Skip = false;
                    }

                    if (Skip)
                        sb.Append(text);
                    else
                        if (text != '>')
                        {
                            if (text == '\n')
                                sb.Append("\n ");
                            else if (text == '\r')
                                sb.Append('\r');
                            else
                                sb.Append(' ');
                        }
                }
            }
            return sb.ToString();
        }
        public static bool CheckColorTag(this string str) => RegexHelper.GetRegex(@"^#(?:[0-9a-fA-F]{4}|[0-9a-fA-F]{8}|[0-9a-fA-F]{3}|[0-9a-fA-F]{6})$").IsMatch(str);
        static string[] Systemmark =
        ["★", "◎", "【=", "▽", "Φ", "♥", "∈", "Ψ"];
        public static bool IsSystemMessage(this string text)
        {
            if (text.RemoveHtmlTags() != text) return true;
            /*
            foreach (var mark in Systemmark)
            {
                if (text.Contains(mark)) return true;
            }*/
            return false;
        }
        #endregion
        public static void FlashColor(Color color, float duration = 1f)
        {
            var hud = DestroyableSingleton<HudManager>.Instance;
            if (hud.FullScreen == null) return;
            var obj = hud.transform.FindChild("FlashColor_FullScreen")?.gameObject;
            if (obj == null)
            {
                obj = GameObject.Instantiate(hud.FullScreen.gameObject, hud.transform);
                obj.name = "FlashColor_FullScreen";
            }
            hud.StartCoroutine(Effects.Lerp(duration, new Action<float>((t) =>
            {
                obj.SetActive(t != 1f);
                obj.GetComponent<SpriteRenderer>().color = new(color.r, color.g, color.b, Mathf.Clamp01((-2f * Mathf.Abs(t - 0.5f) + 1) * color.a)); //アルファ値を0→目標→0に変化させる
            })));
        }

        public static string ColorString(Color32 color, string str) => $"<#{color.r:x2}{color.g:x2}{color.b:x2}{color.a:x2}>{str}</color>";
        /// <summary>
        /// Darkness:１の比率で黒色と元の色を混ぜる。マイナスだと白色と混ぜる。
        /// </summary>
        public static Color ShadeColor(this Color color, float Darkness = 0)
        {
            bool IsDarker = Darkness >= 0; //黒と混ぜる
            if (!IsDarker) Darkness = -Darkness;
            float Weight = IsDarker ? 0 : Darkness; //黒/白の比率
            float R = (color.r + Weight) / (Darkness + 1);
            float G = (color.g + Weight) / (Darkness + 1);
            float B = (color.b + Weight) / (Darkness + 1);
            return new Color(R, G, B, color.a);
        }

        /// <summary>
        /// 乱数の簡易的なヒストグラムを取得する関数
        /// <params name="nums">生成した乱数を格納したint配列</params>
        /// <params name="scale">ヒストグラムの倍率 大量の乱数を扱う場合、この値を下げることをお勧めします。</params>
        /// </summary>
        public static string WriteRandomHistgram(int[] nums, float scale = 1.0f)
        {
            int[] countData = new int[nums.Max() + 1];
            foreach (var num in nums)
            {
                if (0 <= num) countData[num]++;
            }
            StringBuilder sb = new();
            for (int i = 0; i < countData.Length; i++)
            {
                // 倍率適用
                countData[i] = (int)(countData[i] * scale);

                // 行タイトル
                sb.AppendFormat("{0:D2}", i).Append(" : ");

                // ヒストグラム部分
                for (int j = 0; j < countData[i]; j++)
                    sb.Append('|');

                // 改行
                sb.Append('\n');
            }

            // その他の情報
            sb.Append("最大数 - 最小数: ").Append(countData.Max() - countData.Min());

            return sb.ToString();
        }

        public static bool TryCast<T>(this Il2CppObjectBase obj, out T casted)
        where T : Il2CppObjectBase
        {
            casted = obj.TryCast<T>();
            return casted != null;
        }
        public static float Round(this float value, float digit)
        {
            var roundvalue = Mathf.Round(value / digit);
            if ((roundvalue * digit).ToString().Contains("."))
            {
                var roundvaluestring = $"{roundvalue * digit}";
                string[] ages = roundvaluestring.Split(".");
                if (ages[1].Count() > digit.ToString().RemoveDeltext("0.", ".").Count())
                {
                    var ages1 = ages[1].ToString().Substring(0, digit.ToString().RemoveDeltext("0.", ".").Count());

                    return float.TryParse(ages[0] + "." + ages1, out var result) ? result : roundvalue * digit;
                }
            }
            return roundvalue * digit;
        }
        public const string AdditionalWinnerMark = "<#dddd00>★</color>";
        public const string AdditionalAliveWinnerMark = "<#349121>★</color>";

        public static void SyncAllSettings()
        {
            // 設定を同期するための処理をここに記述
            // 例: 各プレイヤーの設定をサーバーと同期する
            Logger.Info("Syncing all settings...", "Utils");
            // 実際の同期処理をここに実装
        }
        /// <summary>
        /// バニラサーバーの処理を行うか
        /// </summary>
        public static bool IsRestriction()
        {
            //デバッグならカスタム・ローカル問わずバニラと同処理。
            if (DebugModeManager.AmDebugger && DebugModeManager.EnableTOHfDebugMode.GetBool()) return true;
            //カスタムサーバー か ローカルゲームならfalseを返す
            if (Main.IsCs() || GameStates.IsLocalGame) return false;

            return true;
        }
        public static Dictionary<int, ICollection<(byte sentto, string title, string text)>> meetingsendhis = new();
        [GameModuleInitializer]
        public static void Init()
        {
            meetingsendhis = new();
            MeetingHudPatch.SetJudgeOverrulePatch.OverruleNonce = ushort.MinValue;
            GameDataSerializePatch.DontTouch = false;
            Camouflage.ventplayr.Clear();
            PlayerCatch.OldAlivePlayerControles.Clear();
            ReportDeadBodyPatch.DontReport.Clear();
            RandomSpawn.SpawnMap.NextSporn.Clear();
            RandomSpawn.SpawnMap.NextSpornName.Clear();
            Patches.ISystemType.VentilationSystemUpdateSystemPatch.NowVentId.Clear();
            CoEnterVentPatch.VentPlayers.Clear();
            MeetingHudPatch.Oniku = "";
            MeetingHudPatch.Send = "";
            MeetingHudPatch.Title = "";
            MeetingVoteManager.Voteresult = "";
            IUsePhantomButton.IPPlayerKillCooldown.Clear();
            CustomButtonHud.CantJikakuIsPresent = null;
            RoleSendList.Clear();
            UtilsNotifyRoles.ExtendedMeetingText = "";
            Roles.Madmate.MadAvenger.Skill = false;
            Roles.Madmate.MadHacker.DeadPlayerList = new();
            Roles.Madmate.MadWare.RemoveSabotageCooldown = 0;
            Roles.Neutral.JackalDoll.NowSideKickCount = 0;
            Roles.Neutral.JackalDoll.BossAndSidekicks.Clear();
            Balancer.Id = 255;
            Main.DisableTaskPlayerList = new();
            Stolener.Killers.Clear();
            Options.firstturnmeeting = Options.FirstTurnMeeting.GetBool() && Options.CurrentGameMode is CustomGameMode.Standard;
            CoEnterVentPatch.OldOnEnterVent = new();

            if (Options.CantUseVentMode.GetBool() && (Options.CantUseVentTrueCount.GetFloat() >= PlayerCatch.AllAlivePlayerControls.Count())) CantUseVent = true;
            else CantUseVent = false;
        }

        //部屋の上限人数変更コマンド

    }
}
