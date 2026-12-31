using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using HarmonyLib;
using UnityEngine;
using TownOfHost.Attributes;
using static TownOfHost.Translator;

namespace TownOfHost
{
    public static class BanManager
    {
        private static readonly string DENY_NAME_LIST_PATH = Main.BaseDirectory + "/DenyName.txt";
        private static readonly string BAN_LIST_PATH = Main.BaseDirectory + "/BanList.txt";
        private static readonly string WhiteList_LIST_PATH = Main.BaseDirectory + "/WhiteList.txt";
        private static FileSystemWatcher watcher;
        private static FileSystemEventHandler changedHandler;
        private static RenamedEventHandler renamedHandler;
        private static readonly object whiteListEventLock = new();
        private static Timer whiteListChangeTimer;
        private static volatile bool changedWhiteList = false;
        private static List<string> whiteList = new();

        [DelayPluginModuleInitializer]
        public static void Init()
        {
            if (watcher != null) return;

            Directory.CreateDirectory(Main.BaseDirectory);
            if (!File.Exists(DENY_NAME_LIST_PATH)) File.Create(DENY_NAME_LIST_PATH).Close();
            if (!File.Exists(BAN_LIST_PATH)) File.Create(BAN_LIST_PATH).Close();
            if (!File.Exists(WhiteList_LIST_PATH)) File.Create(WhiteList_LIST_PATH).Close();

            watcher = new FileSystemWatcher()
            {
                Path = Path.GetDirectoryName(WhiteList_LIST_PATH),
                Filter = Path.GetFileName(WhiteList_LIST_PATH),
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName
            };

            // 同じ保存で複数のイベントが来ても、少し待ってまとめて 1 回だけ再読み込みさせる
            void OnWhiteListFileEvent()
            {
                if (watcher == null) return;
                lock (whiteListEventLock)
                {
                    if (watcher == null) return;
                    if (whiteListChangeTimer == null)
                        whiteListChangeTimer = new Timer(_ => changedWhiteList = true, null, 50, Timeout.Infinite);
                    else
                        whiteListChangeTimer.Change(50, Timeout.Infinite);
                }
            }

            changedHandler = (_, __) => OnWhiteListFileEvent();
            renamedHandler = (_, __) => OnWhiteListFileEvent();
            watcher.Changed += changedHandler;
            watcher.Created += changedHandler;
            watcher.Deleted += changedHandler;
            watcher.Renamed += renamedHandler;
            watcher.EnableRaisingEvents = true;

            Application.quitting += new Action(() =>
            {
                var currentWatcher = watcher;
                if (currentWatcher == null) return;
                watcher = null;
                try
                {
                    currentWatcher.EnableRaisingEvents = false;
                    if (changedHandler != null)
                    {
                        currentWatcher.Changed -= changedHandler;
                        currentWatcher.Created -= changedHandler;
                        currentWatcher.Deleted -= changedHandler;
                    }
                    if (renamedHandler != null) currentWatcher.Renamed -= renamedHandler;
                    currentWatcher.Dispose();
                }
                catch (Exception ex)
                {
                    Logger.Exception(ex, "BanManager.Dispose");
                }
                finally
                {
                    changedHandler = null;
                    renamedHandler = null;
                    lock (whiteListEventLock)
                    {
                        whiteListChangeTimer?.Dispose();
                        whiteListChangeTimer = null;
                    }
                }
            });

            LoadWhiteList();
        }
        public static void AddBanPlayer(InnerNet.ClientData player)
        {
            if (!AmongUsClient.Instance.AmHost || player == null) return;
            if (!CheckBanList(player?.FriendCode, player?.ProductUserId))
            {
                if (player?.ProductUserId is not "" and not null and not "e3b0cb855")
                {
                    var additionalInfo = "";
                    File.AppendAllText(BAN_LIST_PATH, $"{player?.FriendCode},{player?.ProductUserId},{player.PlayerName.RemoveHtmlTags()}{additionalInfo}\n");
                    Logger.seeingame(string.Format(GetString("Message.AddedPlayerToBanList"), player.PlayerName));
                }
                else Logger.Info($"Failed to add player {player?.PlayerName.RemoveHtmlTags()}/{player?.FriendCode}/{player?.ProductUserId} to ban list!", "AddBanPlayer");
            }
        }
        public static void AddWhitePlayer(InnerNet.ClientData player)
        {
            if (!AmongUsClient.Instance.AmHost || player == null)
            {
                Logger.seeingame($"{player?.PlayerName} → ぬるぽ / ホストじゃないから処理キャンセル");
                return;
            }
            if (CheckWhiteList(player?.FriendCode, player?.ProductUserId))
            {
                Logger.seeingame($"{player?.PlayerName} → ホワイトリストに記載済みだよ！！");
                return;
            }

            if (!CheckBanList(player?.FriendCode, player?.ProductUserId))
            {
                if (player?.ProductUserId is not "" and not null and not "e3b0cb855")
                {
                    var additionalInfo = "";
                    File.AppendAllText(WhiteList_LIST_PATH, $"{player?.FriendCode},{player?.ProductUserId},{player.PlayerName.RemoveHtmlTags()}{additionalInfo}\n");
                    Logger.seeingame(string.Format(GetString("Message.AddedWhiteList"), player.PlayerName));
                }
                else
                {
                    Logger.seeingame($"{player?.PlayerName} → PUIDがぬるぽ！追加できませんでした！");
                    Logger.Info($"Failed to add player {player?.PlayerName.RemoveHtmlTags()}/{player?.FriendCode}/{player?.ProductUserId} to White list!", "AddWhitePlayer");
                }
            }
            else
            {
                Logger.seeingame($"{player?.PlayerName.RemoveHtmlTags()}はBANListに記載済み...");
            }
        }
        public static void CheckDenyNamePlayer(InnerNet.ClientData player)
        {
            if (!AmongUsClient.Instance.AmHost || !Options.ApplyDenyNameList.GetBool()) return;
            if (string.IsNullOrEmpty(player.PlayerName)) return;
            try
            {
                Directory.CreateDirectory(Main.BaseDirectory);
                if (!File.Exists(DENY_NAME_LIST_PATH)) File.Create(DENY_NAME_LIST_PATH).Close();
                using StreamReader sr = new(DENY_NAME_LIST_PATH);
                string line;
                while ((line = sr.ReadLine()) != null)
                {
                    if (line == "") continue;
                    if (Regex.IsMatch(player.PlayerName, line))
                    {
                        AmongUsClient.Instance.KickPlayer(player.Id, false);
                        Logger.seeingame(string.Format(GetString("Message.KickedByDenyName"), player.PlayerName, line));
                        Logger.Info($"{player.PlayerName}は名前が「{line}」に一致したためキックされました。", "Kick");
                        return;
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Exception(ex, "CheckDenyNamePlayer");
            }
        }
        public static void CheckBanPlayer(InnerNet.ClientData player)
        {
            if (!AmongUsClient.Instance.AmHost || !Options.ApplyBanList.GetBool()) return;
            if (CheckBanList(player?.FriendCode, player?.ProductUserId))
            {
                AmongUsClient.Instance.KickPlayer(player.Id, true);
                Logger.seeingame(string.Format(GetString("Message.BanedByBanList"), player.PlayerName));
                Logger.Info($"{player.PlayerName}は過去にBAN済みのためBANされました。", "BAN");
                return;
            }
        }
        public static bool CheckBanList(string code, string hashedpuid = "")
        {
            code ??= "";
            hashedpuid ??= "";
            bool OnlyCheckPuid = false;
            if (code == "" && hashedpuid != "") OnlyCheckPuid = true;
            else if (code == "") return false;
            try
            {
                if (!File.Exists(BAN_LIST_PATH)) File.Create(BAN_LIST_PATH).Close();
                using StreamReader sr = new(BAN_LIST_PATH);
                string line;
                while ((line = sr.ReadLine()) != null)
                {
                    if (line == "") continue;
                    // 空の値は照合しない
                    if (!OnlyCheckPuid && code != "")
                        if (line.Contains(code)) return true;
                    if (hashedpuid != "" && line.Contains(hashedpuid)) return true;
                }
            }
            catch (Exception ex)
            {
                Logger.Exception(ex, "CheckBanList");
            }
            return false;
        }

        public static void LoadWhiteList()
        {
            try
            {
                if (!File.Exists(WhiteList_LIST_PATH)) File.Create(WhiteList_LIST_PATH).Close();

                // 一時リストに読んでから差し替える。失敗時は前回の内容を残す
                var loaded = new List<string>();
                using (StreamReader sr = new(WhiteList_LIST_PATH))
                {
                    string line;
                    while ((line = sr.ReadLine()) != null)
                    {
                        if (line == "") continue;
                        loaded.Add(line);
                    }
                }
                whiteList = loaded;
            }
            catch (Exception ex)
            {
                Logger.Info($"WhiteListの読み込みに失敗しました。前回の内容を維持します: {ex.Message}", "LoadWhiteList");
            }
        }

        public static bool CheckWhiteList(string code, string hashedpuid = "")
        {
            bool OnlyCheckPuid = false;
            //nullなら空白
            code ??= "";
            hashedpuid ??= "";
            if (code == "" && hashedpuid != "") OnlyCheckPuid = true;
            else if (code == "") return false;
            try
            {
                if (changedWhiteList)
                {
                    changedWhiteList = false;
                    LoadWhiteList();
                }
                for (var i = 0; i < whiteList.Count; ++i)
                {
                    var line = whiteList[i];
                    // 空の値は照合しない
                    if (!OnlyCheckPuid && code != "")
                        if (line.Contains(code)) return true;
                    if (hashedpuid != "" && line.Contains(hashedpuid)) return true;
                }
            }
            catch (Exception ex)
            {
                Logger.Exception(ex, "CheckWhiteList");
            }
            return false;
        }
    }
    [HarmonyPatch(typeof(BanMenu), nameof(BanMenu.Select))]
    class BanMenuSelectPatch
    {
        public static void Postfix(BanMenu __instance, int clientId)
        {
            InnerNet.ClientData recentClient = AmongUsClient.Instance.GetRecentClient(clientId);
            if (recentClient == null) return;
            if (!BanManager.CheckBanList(recentClient?.FriendCode, recentClient?.ProductUserId)) __instance.BanButton.GetComponent<ButtonRolloverHandler>().SetEnabledColors();
        }
    }
}
