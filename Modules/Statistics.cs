using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TownOfHost.Roles.Core;
using UnityEngine;
using static TownOfHost.PlayerCatch;
using static TownOfHost.Translator;
using static TownOfHost.UtilsRoleText;

namespace TownOfHost
{
    public class SaveStatistics
    {
        private const int HEADER = 0x544F4846;
        public static bool IsOldVersion = false;//過去バージョンで起動されているかの確認。データが壊れる可能性があるので統計しない。
        private static readonly string PATH = $"{Application.persistentDataPath}/TownOfHost-Fun/Statistics.txt";
        public static void SetLogFolder()
        {
            try
            {
                if (!Directory.Exists($"{Application.persistentDataPath}/TownOfHost-Fun"))
                    Directory.CreateDirectory($"{Application.persistentDataPath}/TownOfHost-Fun");
            }
            catch (System.Exception ex)
            {
                Logger.Exception(ex, "SaveStatistics_SetLogFolder");
            }
        }

        public static void Save()
        {
            if (IsOldVersion) return;

            // 書き込み中に失敗しても既存の統計を壊さないよう、一時ファイルに書いてから置き換える
            var temp = PATH + ".tmp";
            if (TrySaveStatistics(temp)) return;
            Logger.Warn($"統計の保存に失敗したため、もう一度だけ試します(一時ファイル: {temp})", "Statistics");
            if (!TrySaveStatistics(temp))
                Logger.Error($"統計の保存に失敗しました(対象: {PATH})。一時ファイルはそのまま残します", "Statistics");
        }
        private static bool TrySaveStatistics(string temp)
        {
            try
            {
                SetLogFolder();

                if (Statistics.NowStatistics == null || Statistics.riset)
                {
                    using var fs = File.Create(temp);
                    using var bw = new BinaryWriter(fs);

                    bw.Write(HEADER);
                    // format
                    bw.Write(1);
                    // gamecount
                    bw.Write(0);
                    // roles
                    var roles = EnumHelper.GetAllValues<CustomRoles>();
                    bw.Write(roles.Length);
                    foreach (var role in roles)
                    {
                        bw.Write((ushort)role);
                        bw.Write((uint)0);
                        bw.Write((uint)0);
                    }
                    // killcount
                    var kills = EnumHelper.GetAllValues<CustomDeathReason>();
                    bw.Write(kills.Length);
                    foreach (var kill in kills)
                    {
                        bw.Write((uint)kill);
                        bw.Write(0);
                    }
                    // diecount
                    var dies = EnumHelper.GetAllValues<CustomDeathReason>();
                    bw.Write(dies.Length);
                    foreach (var dei in dies)
                    {
                        bw.Write((uint)dei);
                        bw.Write(0);
                    }
                    // task
                    bw.Write(0);
                    bw.Write(0);
                    // gamemodecount
                    var modes = EnumHelper.GetAllValues<CustomGameMode>();
                    bw.Write(modes.Length);
                    foreach (var mode in modes)
                    {
                        bw.Write((uint)mode);
                        bw.Write(0);
                        bw.Write(0);
                    }
                    // version
                    bw.Write(Main.version.ToString());

                    ReplaceStatisticsFile(temp);
                    Statistics.riset = false;
                    Logger.Info($"や<color>っ<size>ほ<line=ad>～！".RemoveHtmlTags(), "Statistics");

                    Statistics.NowStatistics = Load();
                    return true;
                }

                {
                    using var fs = File.Create(temp);
                    using var bw = new BinaryWriter(fs);

                    bw.Write(HEADER);
                    // format
                    bw.Write(1);
                    // gamecount
                    bw.Write(Statistics.NowStatistics.gamecount);
                    // roles
                    bw.Write(Statistics.NowStatistics.Rolecount.Count);
                    foreach (var role in Statistics.NowStatistics.Rolecount)
                    {
                        bw.Write((ushort)role.Key);
                        bw.Write((uint)role.Value.Item1);
                        bw.Write((uint)role.Value.Item2);
                    }
                    // killcount
                    bw.Write(Statistics.NowStatistics.Killcount.Count);
                    foreach (var kill in Statistics.NowStatistics.Killcount)
                    {
                        bw.Write((uint)kill.Key);
                        bw.Write((uint)kill.Value);
                    }
                    // diecount
                    bw.Write(Statistics.NowStatistics.diecount.Count);
                    foreach (var dei in Statistics.NowStatistics.diecount)
                    {
                        bw.Write((uint)dei.Key);
                        bw.Write((uint)dei.Value);
                    }
                    // task
                    bw.Write((uint)Statistics.NowStatistics.task.Item1);
                    bw.Write((uint)Statistics.NowStatistics.task.Item2);
                    // gamemodecount
                    bw.Write(Statistics.NowStatistics.gamemodecount.Count);
                    foreach (var mode in Statistics.NowStatistics.gamemodecount)
                    {
                        bw.Write((uint)mode.Key);
                        bw.Write((uint)mode.Value.count);
                        bw.Write((uint)mode.Value.win);
                    }
                    // version
                    bw.Write(Main.version.ToString());
                }
                ReplaceStatisticsFile(temp);
                return true;
            }
            catch (Exception ex)
            {
                Logger.Error($"統計の保存に失敗しました(対象: {PATH}, 一時ファイル: {temp})\n{ex}", "Statistics");
                return false;
            }
        }
        private static void ReplaceStatisticsFile(string temp)
        {
            if (File.Exists(PATH))
            {
                File.SetAttributes(PATH, FileAttributes.Normal);
                File.Replace(temp, PATH, null);
            }
            else
            {
                File.Move(temp, PATH);
            }
            File.SetAttributes(PATH, FileAttributes.Hidden);
        }
        public static Statistics Load()
        {
            if (IsOldFormat())
            {
                Logger.Info("古い形式を検知しました", "Statistics");
                Statistics.NowStatistics = Load_Old();
                Save();
            }

            try
            {
                SetLogFolder();
                if (!File.Exists(PATH))
                {
                    File.WriteAllText(PATH, "");
                }
                CustomRoleManager.CustomRoleIds.TryAdd(19100, CustomRoles.Amanojaku);
                CustomRoleManager.CustomRoleIds.TryAdd(22000, CustomRoles.AsistingAngel);

                using var fs = File.OpenRead(PATH);
                using var br = new BinaryReader(fs);

                Dictionary<CustomRoles, (int win, int loss)> RoleCount = new();
                Dictionary<CustomDeathReason, int> Killcount = new();
                Dictionary<CustomDeathReason, int> diecount = new();
                Dictionary<CustomGameMode, (int count, int win)> gamemodecount = new();

                var header = br.ReadInt32();
                var format = br.ReadInt32();
                int gamecount = br.ReadInt32();
                // roles
                int roleCount = br.ReadInt32();
                for (int i = 0; i < roleCount; i++)
                {
                    var role = (CustomRoles)br.ReadInt16();
                    int _all = (int)br.ReadUInt32();
                    int win = (int)br.ReadUInt32();

                    RoleCount.Add(role, (_all, win));
                }
                // killcount
                int killCount = br.ReadInt32();
                for (int i = 0; i < killCount; i++)
                {
                    var reason = (CustomDeathReason)((int)br.ReadUInt32());
                    int count = (int)br.ReadUInt32();

                    Killcount.Add(reason, count);
                }
                // diecount
                int dieCount = br.ReadInt32();
                for (int i = 0; i < dieCount; i++)
                {
                    var reason = (CustomDeathReason)((int)br.ReadUInt32());
                    int count = (int)br.ReadUInt32();
                    diecount.Add(reason, count);
                }
                int task = (int)br.ReadUInt32();
                int all = (int)br.ReadUInt32();
                // gamemodecount
                int modeCount = br.ReadInt32();
                for (int i = 0; i < modeCount; i++)
                {
                    var mode = (CustomGameMode)((int)br.ReadUInt32());
                    int count = (int)br.ReadUInt32();
                    int win = (int)br.ReadUInt32();
                    gamemodecount.Add(mode, (count, win));
                }
                // ファイル作成後に追加された役職・死因・モードは辞書にないので、0で補完する
                foreach (var r in EnumHelper.GetAllValues<CustomRoles>())
                {
                    RoleCount.TryAdd(r, (0, 0));
                }
                foreach (var reason in EnumHelper.GetAllValues<CustomDeathReason>())
                {
                    Killcount.TryAdd(reason, 0);
                    diecount.TryAdd(reason, 0);
                }
                foreach (var m in EnumHelper.GetAllValues<CustomGameMode>())
                {
                    gamemodecount.TryAdd(m, (0, 0));
                }
                var version = Version.Parse(br.ReadString());
                return new Statistics(gamecount, RoleCount, Killcount, diecount, (task, all), gamemodecount, version);
            }
            catch
            {
                Logger.Error("Loadでエラーを吐いたのでリセット", "Statistics");
                Statistics.riset = true;
                return null;
            }
        }
        public static string ShowText()
        {
            var text = "";

            if (Statistics.NowStatistics == null)
            {
                return GetString("StatisticsError.Null");
            }
            if (IsOldVersion)
            {
                return GetString("StatisticsError.Oldversion");
            }

            var role = "";
            var wincount = 0;
            var i = 0;
            Dictionary<CustomRoleTypes, (int all, int win)> typecount = new();

            foreach (var roledata in Statistics.NowStatistics.Rolecount.OrderBy(x => x.Key))
            {
                if (roledata.Value.Item1 == roledata.Value.Item2 && roledata.Value.Item2 == 0) continue;
                if (roledata.Key.IsE()) continue;
                if (!Event.CheckRole(roledata.Key)) continue;

                var line = $"{GetRoleColorAndtext(roledata.Key)}：{roledata.Value.Item2}/{roledata.Value.Item1}<size=30%>({Getpercent(roledata.Value.Item2, roledata.Value.Item1)})</size>";
                role += i % 2 == 0
                    ? $"\n{line}"
                    : $"<pos=70%>{line}</pos>";
                i++;

                if (roledata.Key > CustomRoles.NotAssigned) continue;

                var roleTypes = roledata.Key.GetCustomRoleTypes();
                if (typecount.TryAdd(roleTypes, (roledata.Value.Item1, roledata.Value.Item2)) is false)
                {
                    typecount[roleTypes] = (typecount[roleTypes].all + roledata.Value.Item1,
                                            typecount[roleTypes].win + roledata.Value.Item2);
                }
            }

            var modetext = "";
            foreach (var gamemodedata in Statistics.NowStatistics.gamemodecount)
            {
                if (gamemodedata.Value.Item1 == gamemodedata.Value.Item2 && gamemodedata.Value.Item2 == 0) continue;
                if (gamemodedata.Key is CustomGameMode.All) continue;
                var colorcode = "#ffffff";
                switch (gamemodedata.Key)
                {
                    case CustomGameMode.Standard: colorcode = Main.ModColor; break;
                    case CustomGameMode.HideAndSeek: colorcode = "#ff1919"; break;
                    case CustomGameMode.StandardHAS: colorcode = "#ffff00"; break;
                    case CustomGameMode.SuddenDeath: colorcode = "#ff9966"; break;
                    case CustomGameMode.TaskBattle: colorcode = "#8cb8ff"; break;
                    case CustomGameMode.MurderMystery: colorcode = "#1a389c"; break;
                }
                wincount += gamemodedata.Value.win;
                modetext += $"\n<{colorcode}>{GetString(gamemodedata.Key.ToString())}</color> ： {gamemodedata.Value.win}/{gamemodedata.Value.count}<size=30%>({Getpercent(gamemodedata.Value.win, gamemodedata.Value.count)})</size>";
            }

            text += $"<size=60%><u>★{GetString("Statistics.BasicInfo")}</u>";
            text += $"\n{GetString("Statistics.WinCount")} {wincount}/{Statistics.NowStatistics.gamecount}({"Statistics.Win/All".GetString()})";
            text += $"\n{GetString("Statistics.taskcount")}：{Statistics.NowStatistics.task.Item1}"
                  + $"\n{GetString("Statistics.completetaskcount")}：{Statistics.NowStatistics.task.Item2}";

            var typetext = "";
            foreach (var data in typecount)
            {
                if (data.Value.Item1 == data.Value.Item2 && data.Value.Item2 == 0) continue;

                var colorcode = "#8cffff";
                switch (data.Key)
                {
                    case CustomRoleTypes.Madmate: colorcode = "#ff7f50"; break;
                    case CustomRoleTypes.Impostor: colorcode = "#ff1919"; break;
                    case CustomRoleTypes.Neutral: colorcode = "#cccccc"; break;
                }
                typetext += $"\n<{colorcode}>{GetString($"{data.Key}")}</color> ： {data.Value.win}/{data.Value.all}<size=30%>({Getpercent(data.Value.win, data.Value.all)})</size>";
            }
            if (typetext != "") text += $"\n<u>★{GetString("Statistics.Typecount")}</u><size=50%>{typetext}</size>";
            if (modetext != "") text += $"\n<u>★{GetString("Statistics.Modecount")}</u><size=50%>{modetext}</size>";
            if (role != "") text += $"\n<u>★{GetString("Statistics.RoleWinCount")}</u><size=50%>{role}</size>";

            var kill = "";
            foreach (var killdata in Statistics.NowStatistics.Killcount)
            {
                if (killdata.Value == 0) continue;
                kill += $"\n{GetString($"DeathReason.{killdata.Key}")} : {killdata.Value}";
            }
            if (kill != "") text += $"\n<u>★{GetString("Statistics.Killcount")}</u><size=50%>{kill}</size>";

            var die = "";
            foreach (var diedata in Statistics.NowStatistics.diecount)
            {
                if (diedata.Value == 0) continue;
                die += $"\n{GetString($"DeathReason.{diedata.Key}")} : {diedata.Value}";
            }
            if (die != "") text += $"\n<u>★{GetString("Statistics.deadcount")}</u><size=50%>{die}</size>";

            return text;

            string Getpercent(float a, float b)
            {
                if (a == 0 && b == 0) return "--";
                float value = a / b;
                double ret = Math.Round(value * 100);
                return $"{ret}%";
            }
        }

        private static bool IsOldFormat()
        {
            try
            {
                if (!File.Exists(PATH)) return false;
                using var fs = File.OpenRead(PATH);
                if (fs.Length < 4) return false;
                using var br = new BinaryReader(fs);

                return br.ReadInt32() != HEADER;
            }
            catch (Exception ex)
            {
                // 読めないファイルは新形式として扱い、Load()側の失敗処理に任せる
                Logger.Warn($"統計ファイルの形式確認に失敗しました: {ex.Message}", "Statistics");
                return false;
            }
        }

        private static Statistics Load_Old()
        {
            try
            {
                SetLogFolder();
                if (!File.Exists(PATH))
                {
                    File.WriteAllText(PATH, "");
                }
                CustomRoleManager.CustomRoleIds.TryAdd(19100, CustomRoles.Amanojaku);
                CustomRoleManager.CustomRoleIds.TryAdd(22000, CustomRoles.AsistingAngel);

                string Text = File.ReadAllText(PATH);

                if (Text == "")
                {
                    Logger.Info("からぽ！", "Statistics-Load");
                    Save();
                    return null;
                }
                var age = Text.Split("!");
                if (age.Count() is not 9 and not 7) return null;
                int.TryParse(age[0], out int gamecount);

                Dictionary<CustomRoles, (int win, int loss)> RoleCount = new();
                Dictionary<CustomDeathReason, int> Killcount = new();
                Dictionary<CustomDeathReason, int> diecount = new();
                Dictionary<CustomGameMode, (int count, int win)> gamemodecount = new();

                var rolea = age[1];
                var roleage = rolea.Split("&");
                foreach (var text in roleage)
                {
                    var subage = text.Split("$");

                    if (subage.Count() != 3) { Logger.Error($"roleのsubageが3以外({subage.Count()})", "Statistics"); continue; }
                    if (!int.TryParse(subage[0], out int roleid)) continue;
                    if (!int.TryParse(subage[1], out int win)) continue;
                    if (!int.TryParse(subage[2], out int loss)) continue;
                    if (!CustomRoleManager.CustomRoleIds.TryGetValue(roleid, out var role)) continue;

                    RoleCount.TryAdd(role, (win, loss));
                }
                var killa = age[2];
                var kage = killa.Split("&");
                foreach (var text in kage)
                {
                    var subage = text.Split("$");
                    if (subage.Count() != 2) { Logger.Error($"killのsubageが2以外({subage.Count()})", "Statistics"); continue; }
                    if (!int.TryParse(subage[0], out int dr)) continue;
                    if (!int.TryParse(subage[1], out int count)) continue;

                    CustomDeathReason deathReason = (CustomDeathReason)dr;
                    Killcount.TryAdd(deathReason, count);
                }

                var diea = age[3];
                var dieage = diea.Split("&");
                /*if ((age[4] ?? "-") != Main.SKey.Value && (Main.SKey.Value is not "141c2e1c"))
                {
                    Statistics.riset = true;
                    return null;
                }*/
                foreach (var text in dieage)
                {
                    var subage = text.Split("$");
                    if (subage.Count() != 2) { Logger.Error($"dieのsubageが2以外({subage.Count()})", "Statistics"); continue; }
                    if (!int.TryParse(subage[0], out int dr)) continue;
                    if (!int.TryParse(subage[1], out int count)) continue;

                    CustomDeathReason deathReason = (CustomDeathReason)dr;
                    diecount.TryAdd(deathReason, count);
                }
                if (!int.TryParse(age[5], out int task)) task = 0;
                if (!int.TryParse(age[6], out int all)) all = 0;

                var version = Main.version;
                if (age.Count() is not 7)
                {
                    var mode = age[7];
                    var modeage = mode.Split("&");
                    foreach (var text in modeage)
                    {
                        var subage = text.Split("$");
                        if (subage.Count() != 3) { Logger.Error($"modeのsubageが3以外({subage.Count()})", "Statistics"); continue; }
                        if (!int.TryParse(subage[0], out int gamemodenumber)) continue;
                        if (!int.TryParse(subage[1], out int count)) continue;
                        if (!int.TryParse(subage[2], out int win)) continue;

                        CustomGameMode gamemode = (CustomGameMode)gamemodenumber;
                        gamemodecount.TryAdd(gamemode, (count, win));
                    }
                    version = Version.Parse(age[8]);
                    if (Main.version < version) IsOldVersion = true;
                }
                else
                {
                    foreach (var mo in EnumHelper.GetAllValues<CustomGameMode>())
                    {
                        gamemodecount.TryAdd(mo, (0, 0));
                    }
                }
                return new Statistics(gamecount, RoleCount, Killcount, diecount, (task, all), gamemodecount, version);
            }
            catch
            {
                Logger.Error("Loadでエラーを吐いたのでリセット", "Statistics");
                Statistics.riset = true;
                return null;
            }
        }
    }
    public class Statistics
    {
        public static Statistics NowStatistics = null;
        public static bool riset = false;
        public int gamecount;
        public Dictionary<CustomRoles, (int, int)> Rolecount;
        public Dictionary<CustomDeathReason, int> Killcount;
        public Dictionary<CustomDeathReason, int> diecount;
        public (int, int) task;
        public Dictionary<CustomGameMode, (int count, int win)> gamemodecount;
        public Version version;

        public Statistics(int gamecount, Dictionary<CustomRoles, (int, int)> Rolecount, Dictionary<CustomDeathReason, int> Killcount, Dictionary<CustomDeathReason, int> diecount, (int, int) task
        , Dictionary<CustomGameMode, (int count, int win)> gamemodecount, Version version)
        {
            this.gamecount = gamecount;
            this.Rolecount = Rolecount;
            this.Killcount = Killcount;
            this.diecount = diecount;
            this.task = task;
            this.gamemodecount = gamemodecount;
            this.version = version;
        }

        public static string CheckAdd(bool InLoby)
        {
            if (SaveStatistics.IsOldVersion) return GetString("StatisticsError.Oldversion");
            if (CustomWinnerHolder.WinnerTeam == CustomWinner.Default && !InLoby) return GetString("StatisticsError.forceend");
#if DEBUG
            if (DebugModeManager.EnableDebugMode.GetBool() || DebugModeManager.EnableTOHfDebugMode.GetBool()) return GetString("StatisticsError.Debug");
#endif
            if (GameStates.IsLocalGame) return GetString("StatisticsError.Local");
            if (UtilsGameLog.LastLogRole.Count <= 4 && !InLoby) return GetString("StatisticsError.insufficient");
            if (InLoby && AllPlayerControls.Count() <= 4) return GetString("StatisticsError.insufficient") + GetString("LobbyError.insufficient");

            return "";
        }

        public static void Update()
        {
            var check = CheckAdd(false);
            if (check is not "")
            {
                Logger.Info(check, "Statistics");
                return;
            }
            if (NowStatistics == null)
            {
                // 読み込みに失敗した統計はここで作り直す(破損ファイルでも起動を止めない)
                SaveStatistics.Save();
                return;
            }

            var pc = PlayerControl.LocalPlayer;
            var role = pc.GetCustomRole();
            var mystate = PlayerState.GetByPlayerId(pc.PlayerId);
            var rc = NowStatistics.Rolecount;
            var kc = NowStatistics.Killcount;
            var dc = NowStatistics.diecount;
            bool Iswinner = false;

            if (Main.winnerList.Contains(pc.PlayerId))
            {
                Iswinner = true;
            }

            if (Options.CurrentGameMode is not CustomGameMode.Standard) goto pyoon;

            {
                if (!rc.TryGetValue(role, out var data)) data = (0, 0);
                var i1 = data.Item1;
                var i2 = data.Item2;

                if (pc.Is(CustomRoles.AsistingAngel))
                {
                    if (!rc.TryGetValue(CustomRoles.AsistingAngel, out var asidata)) asidata = (0, 0);
                    rc[CustomRoles.AsistingAngel] = (asidata.Item1 + 1, asidata.Item2 + (Iswinner ? 1 : 0));
                }
                else if (pc.Is(CustomRoles.Amanojaku))
                {
                    if (!rc.TryGetValue(CustomRoles.Amanojaku, out var asidata)) asidata = (0, 0);
                    rc[CustomRoles.Amanojaku] = (asidata.Item1 + 1, asidata.Item2 + (Iswinner ? 1 : 0));
                }
                if (Iswinner)
                {
                    i2 += 1;
                }
                rc[role] = (i1 + 1, i2);
            }
            goto pyoon;

        pyoon:
            var task = NowStatistics.task;
            if (Options.CurrentGameMode is CustomGameMode.Standard)
            {
                if (!pc.IsAlive() && mystate != null)
                {
                    if (dc.TryAdd(mystate.DeathReason, 1) is false)
                    {
                        dc[mystate.DeathReason] = dc[mystate.DeathReason] + 1;
                    }
                }
                foreach (var diedata in Main.HostKill)
                {
                    if (kc.TryAdd(diedata.Value, 1) is false)
                    {
                        kc[diedata.Value] = kc[diedata.Value] + 1;
                    }
                }

                if (pc.Is(CustomRoleTypes.Crewmate) && role.GetRoleInfo()?.IsDesyncImpostor == false)
                {
                    var state = pc.GetPlayerTaskState();

                    task = (task.Item1 + state.CompletedTasksCount, task.Item2 + (state.IsTaskFinished ? 1 : 0));
                }
            }
            var newgamemodecount = NowStatistics.gamemodecount;
            var modecount = NowStatistics.gamemodecount.TryGetValue(Options.CurrentGameMode, out var gamedata) ? gamedata : (0, 0);
            var newcount = (modecount.Item1 + 1, modecount.Item2 + (Iswinner ? 1 : 0));
            if (!newgamemodecount.TryAdd(Options.CurrentGameMode, newcount))
            {
                newgamemodecount[Options.CurrentGameMode] = newcount;
            }

            NowStatistics = new Statistics(NowStatistics.gamecount + 1, rc, kc, dc, task, newgamemodecount, Main.version);

            SaveStatistics.Save();
        }
    }
}