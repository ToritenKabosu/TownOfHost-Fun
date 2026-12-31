using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using TownOfHost.Attributes;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;

namespace TownOfHost;

class CheckGetNomalAchievement
{
    private static Dictionary<int, Achievement> achievements => NormalAchievement.achievements;
    private static Statistics statistics => Statistics.NowStatistics;
    private static byte playerid => PlayerControl.LocalPlayer?.PlayerId ?? byte.MaxValue;

    private static Dictionary<byte, int> turnkill;

    [GameModuleInitializer]
    public static void OnStartGame()
    {
        turnkill = new();
    }
    public static void OnGameEnd()
    {
        if (!achievements[(int)NormalAchievements.TOHF_Rookie].IsCompleted)
            Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.FirstMatch]);

        var st = statistics.gamemodecount.TryGetValue(CustomGameMode.Standard, out var _s) ? _s : (0, 0);
        if (3 <= st.Item1) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.TOHF_Rookie]);
        if (10 <= st.Item1) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.TOHF_Novice]);
        if (30 <= st.Item1) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.TOHF_Star]);
        if (50 <= st.Item1) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.VeteranPlayer]);
        if (100 <= st.Item1) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.ElitePlayer]);
        if (200 <= st.Item1) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.ExpertPlayer]);
        if (300 <= st.Item1) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.TOHF_Master]);
        if (400 <= st.Item1) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.UltimateMaster]);
        if (500 <= st.Item1) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.SupremeMaster]);
        if (1000 <= st.Item1) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.LegendaryMaster]);

        if (1 <= st.Item2) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.FirstVictory]);
        if (3 <= st.Item2) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.StandardWin3]);
        if (10 <= st.Item2) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.StandardWin10]);
        if (50 <= st.Item2) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.StandardWin50]);
        if (100 <= st.Item2) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.StandardWin100]);

        var allkill = 0;
        statistics.Killcount.Values.Do(x => allkill += x);
        if (3 <= allkill) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Kill_Total3]);
        if (10 <= allkill) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Kill_Total10]);
        if (50 <= allkill) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Kill_Total50]);
        if (100 <= allkill) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Kill_Total100]);
        if (300 <= allkill) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Kill_Total300]);
        if (1000 <= allkill) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Kill_Total1000]);

        if (3 <= (statistics.Killcount.TryGetValue(CustomDeathReason.Bombed, out var bomkill) ? bomkill : 0)) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Explosion3]);

        var nonkill = 0;
        statistics.Killcount.DoIf(x => x.Key is not CustomDeathReason.Kill, x => nonkill += x.Value);
        if (3 <= nonkill) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.SpecialKill3]);
        if (30 <= nonkill) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.SpecialKill30]);
        if (100 <= nonkill) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.SpecialKill100]);

        if (playerid.GetPlayerState().GetKillCount() <= 0 && playerid.GetPlayerControl().IsAlive() && PlayerControl.LocalPlayer.IsWinner() && !PlayerControl.LocalPlayer.IsLovers())
            Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.NoKillWin]);

        var HnSGame = statistics.gamemodecount.TryGetValue(CustomGameMode.HideAndSeek, out var _Hns) ? _Hns : (0, 0);
        if (statistics.gamemodecount.TryGetValue(CustomGameMode.StandardHAS, out var _shns))
        {
            HnSGame.Item1 += _shns.Item1;
            HnSGame.Item2 += _shns.Item2;
        }
        if (1 <= HnSGame.Item1) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.HnS_Play]);
        if (10 <= HnSGame.Item1) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.HnS_Play10]);
        if (50 <= HnSGame.Item1) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.HnS_Play50]);
        if (100 <= HnSGame.Item1) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.HnS_Play100]);
        if (200 <= HnSGame.Item1) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.HnS_Play200]);

        if (Options.CurrentGameMode is CustomGameMode.HideAndSeek or CustomGameMode.StandardHAS)
        {
            if (CustomWinnerHolder.WinnerTeam is CustomWinner.Impostor && PlayerControl.LocalPlayer.Is(CustomRoleTypes.Impostor))
            {
                Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.HnS_EscapeWin]);
                Achievements.RpcCompleteAchievement(playerid, 1, achievements[(int)NormalAchievements.HnS_EscapeWin3]);
                Achievements.RpcCompleteAchievement(playerid, 1, achievements[(int)NormalAchievements.HnS_EscapeWin10]);
                Achievements.RpcCompleteAchievement(playerid, 1, achievements[(int)NormalAchievements.HnS_EscapeWin30]);
                Achievements.RpcCompleteAchievement(playerid, 1, achievements[(int)NormalAchievements.HnS_EscapeWin50]);
            }
            if (CustomWinnerHolder.WinnerTeam is CustomWinner.Crewmate && PlayerControl.LocalPlayer.Is(CustomRoleTypes.Crewmate))
            {
                Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.HnS_OniWin]);
                Achievements.RpcCompleteAchievement(playerid, 1, achievements[(int)NormalAchievements.HnS_OniWin3]);
                Achievements.RpcCompleteAchievement(playerid, 1, achievements[(int)NormalAchievements.HnS_OniWin5]);
                Achievements.RpcCompleteAchievement(playerid, 1, achievements[(int)NormalAchievements.HnS_OniWin10]);
                Achievements.RpcCompleteAchievement(playerid, 1, achievements[(int)NormalAchievements.HnS_OniWin30]);
            }
        }
        var sudden = statistics.gamemodecount.TryGetValue(CustomGameMode.SuddenDeath, out var _sud) ? _sud : (0, 0);
        if (1 <= sudden.Item1) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Sudden_Play]);
        if (3 <= sudden.Item1) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Sudden_Play3]);
        if (10 <= sudden.Item1) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Sudden_Play10]);
        if (30 <= sudden.Item1) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Sudden_Play30]);
        if (100 <= sudden.Item1) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Sudden_Play100]);

        if (10 <= sudden.Item2) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Sudden_Win10]);
        if (50 <= sudden.Item2) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Sudden_Win50]);
        if (100 <= sudden.Item2) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Sudden_Win100]);

        if (Options.CurrentGameMode is CustomGameMode.SuddenDeath)
        {
            if (CustomWinnerHolder.WinnerTeam is CustomWinner.SuddenDeathRed && SuddenDeathMode.TeamRed.Contains(playerid))
                Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Sudden_RedWin]);
            if (CustomWinnerHolder.WinnerTeam is CustomWinner.SuddenDeathBlue && SuddenDeathMode.TeamBlue.Contains(playerid))
                Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Sudden_BlueWin]);
            if (CustomWinnerHolder.WinnerTeam is CustomWinner.SuddenDeathYellow && SuddenDeathMode.TeamYellow.Contains(playerid))
                Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Sudden_YellowWin]);
            if (CustomWinnerHolder.WinnerTeam is CustomWinner.SuddenDeathGreen && SuddenDeathMode.TeamGreen.Contains(playerid))
                Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Sudden_GreenWin]);
            if (CustomWinnerHolder.WinnerTeam is CustomWinner.SuddenDeathPurple && SuddenDeathMode.TeamPurple.Contains(playerid))
                Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Sudden_PurpleWin]);
        }

        if (statistics.gamemodecount.TryGetValue(CustomGameMode.TaskBattle, out var taskbattle))
        {
            if (1 <= taskbattle.count) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Task_Play]);
            if (50 <= taskbattle.count) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Task_Play50]);
            if (100 <= taskbattle.count) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Task_Play100]);
            if (1 <= taskbattle.win) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Task_Win]);
            if (5 <= taskbattle.win) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Task_Win5]);
            if (50 <= taskbattle.win) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Task_Win50]);
        }
        if (Options.CurrentGameMode is CustomGameMode.TaskBattle)
        {
            var alltask = Main.NormalOptions.NumCommonTasks + Main.NormalOptions.NumShortTasks + Main.NormalOptions.NumLongTasks;
            Achievements.RpcCompleteAchievement(playerid, 1, achievements[(int)NormalAchievements.Task_Complete100], PlayerControl.LocalPlayer.GetPlayerTaskState().CompletedTasksCount);
            Achievements.RpcCompleteAchievement(playerid, 1, achievements[(int)NormalAchievements.Task_Complete300], PlayerControl.LocalPlayer.GetPlayerTaskState().CompletedTasksCount);
            Achievements.RpcCompleteAchievement(playerid, 1, achievements[(int)NormalAchievements.Task_Complete500], PlayerControl.LocalPlayer.GetPlayerTaskState().CompletedTasksCount);
            Achievements.RpcCompleteAchievement(playerid, 1, achievements[(int)NormalAchievements.Task_Complete1000], PlayerControl.LocalPlayer.GetPlayerTaskState().CompletedTasksCount);
            Achievements.RpcCompleteAchievement(playerid, 1, achievements[(int)NormalAchievements.Task_Complete2200], PlayerControl.LocalPlayer.GetPlayerTaskState().CompletedTasksCount);

            if (250 <= allkill)
                Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Task_OneGame250]);
        }
        if (Options.CurrentGameMode is CustomGameMode.MurderMystery)
        {
            if (statistics.gamemodecount.TryGetValue(CustomGameMode.MurderMystery, out var mm))
            {
                if (1 <= mm.count) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.MM_Play]);
                if (10 <= mm.count) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.MM_Play10]);
                if (50 <= mm.count) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.MM_Play50]);
            }
            if (PlayerControl.LocalPlayer.IsWinner(CustomWinner.Crewmate))
            {
                Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.MM_CrewWin]);
                Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.MM_CrewWin5]);
                Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.MM_CrewWin50]);
            }
            if (PlayerControl.LocalPlayer.IsWinner(CustomWinner.Impostor))
            {
                Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.MM_KillerWin]);
                Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.MM_KillerWin3]);
                Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.MM_KillerWin30]);
            }
        }
        if (Options.CurrentGameMode is CustomGameMode.Standard)
        {
            var (imp, crew, mad, neu) = (0, 0, 0, 0);
            foreach (var roledata in statistics.Rolecount)
            {
                if (roledata.Key > CustomRoles.NotAssigned)
                {
                    continue;
                }
                switch (roledata.Key.GetCustomRoleTypes())
                {
                    case CustomRoleTypes.Impostor: imp += roledata.Value.Item2; break;
                    case CustomRoleTypes.Crewmate: crew += roledata.Value.Item2; break;
                    case CustomRoleTypes.Madmate: mad += roledata.Value.Item2; break;
                    case CustomRoleTypes.Neutral: neu += roledata.Value.Item2; break;
                }
            }
            if (3 <= imp) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Imp_Win3]);
            if (10 <= imp) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Imp_Win10]);
            if (30 <= imp) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Imp_Win30]);
            if (50 <= imp) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Imp_Win50]);
            if (100 <= imp) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Imp_Win100]);

            if (3 <= mad) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Mad_Win3]);
            if (25 <= mad) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Mad_Win25]);
            if (50 <= mad) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Mad_Win50]);

            if (10 <= crew) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Crew_Win10]);
            if (30 <= crew) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Crew_Win30]);
            if (50 <= crew) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Crew_Win50]);
            if (100 <= crew) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Crew_Win100]);
            if (200 <= crew) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Crew_Win200]);

            if (1 <= neu) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Neutral_Win]);
            if (5 <= neu) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Neutral_Win5]);
            if (30 <= neu) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Neutral_Win30]);

            if (100 <= statistics.task.Item1) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Task_100]);
            if (200 <= statistics.task.Item1) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Task_200]);
            if (300 <= statistics.task.Item1) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Task_300]);
            if (10 <= statistics.task.Item2) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Task_All10]);
            if (100 <= statistics.task.Item2) Achievements.RpcCompleteAchievement(playerid, 2, achievements[(int)NormalAchievements.Task_All100]);
        }
    }

    public static void OnMurderPlayer(MurderInfo info)
    {
        var (killer, target) = info.AppearanceTuple;

        if (info.KillPower is 2) Achievements.RpcCompleteAchievement(killer.PlayerId, 1, achievements[(int)NormalAchievements.KillPower2_3]);
        if (info.KillPower is 3) Achievements.RpcCompleteAchievement(killer.PlayerId, 1, achievements[(int)NormalAchievements.KillPower3_3]);
        if (info.KillPower is 10) Achievements.RpcCompleteAchievement(killer.PlayerId, 1, achievements[(int)NormalAchievements.KillPower10_3]);
        if (turnkill.TryAdd(killer.PlayerId, 1) is false) turnkill[killer.PlayerId] = turnkill[killer.PlayerId] + 1;
        if (turnkill.TryGetValue(killer.PlayerId, out var nowturnkill))
        {
            if (nowturnkill is 3) Achievements.RpcCompleteAchievement(killer.PlayerId, 0, achievements[(int)NormalAchievements.Kill3_OneTurn]);
            if (nowturnkill is 5) Achievements.RpcCompleteAchievement(killer.PlayerId, 0, achievements[(int)NormalAchievements.Kill5_OneTurn]);
        }
        if (target.GetCustomRole().IsImpostor()) Achievements.RpcCompleteAchievement(killer.PlayerId, 0, achievements[(int)NormalAchievements.KillImpostor]);

        if (Options.CurrentGameMode is CustomGameMode.HideAndSeek or CustomGameMode.StandardHAS)
        {
            Achievements.RpcCompleteAchievement(killer.PlayerId, 1, achievements[(int)NormalAchievements.HnS_Kill5]);
            Achievements.RpcCompleteAchievement(killer.PlayerId, 1, achievements[(int)NormalAchievements.HnS_Kill50]);
            Achievements.RpcCompleteAchievement(killer.PlayerId, 1, achievements[(int)NormalAchievements.HnS_Kill100]);
        }

        if (Camouflage.IsCamouflage/* || Camouflager.NowUse*/)
            Achievements.RpcCompleteAchievement(killer.PlayerId, 0, achievements[(int)NormalAchievements.Imp_CamoKill]);

        if (killer.Is(CustomRoleTypes.Impostor) && target.GetCustomRole().IsMadmate())
        {
            Achievements.RpcCompleteAchievement(target.PlayerId, 0, achievements[(int)NormalAchievements.Mad_KilledByImp]);
        }

        if (PlayerCatch.AllPlayersCount - PlayerCatch.AllAlivePlayersCount is 0 or 1)
            Achievements.RpcCompleteAchievement(target.PlayerId, 2, achievements[(int)NormalAchievements.Other_FirstKilled]);
    }
    public static void OnMeeting()
    {
        turnkill = new();
    }
    public static void CallEndGame(GameOverReason reason)
    {
        if (Options.CurrentGameMode is CustomGameMode.Standard)
        {
            if (CustomWinnerHolder.WinnerTeam is CustomWinner.Impostor)
            {
                if (reason is GameOverReason.ImpostorsBySabotage)
                {
                    PlayerCatch.AllPlayerControls.Where(pc => pc.Is(CustomRoleTypes.Impostor)).Do(pc =>
                    {
                        Achievements.RpcCompleteAchievement(pc.PlayerId, 0, achievements[(int)NormalAchievements.Imp_SabotageWin]);
                    });
                }
                if (PlayerCatch.AllPlayerControls.Any(pc => pc.GetPlayerState().DeathReason is CustomDeathReason.Vote) is false)
                {
                    PlayerCatch.AllPlayerControls.Where(pc => pc.Is(CustomRoleTypes.Impostor)).Do(pc =>
                    {
                        Achievements.RpcCompleteAchievement(pc.PlayerId, 0, achievements[(int)NormalAchievements.Imp_NoExile]);
                    });
                }
                if (PlayerCatch.AllPlayerControls.All(pc => !pc.Is(CustomRoleTypes.Impostor) || (pc.Is(CustomRoleTypes.Impostor) && pc.IsAlive())))
                {
                    PlayerCatch.AllPlayerControls.Where(pc => pc.Is(CustomRoleTypes.Impostor)).Do(pc =>
                    {
                        Achievements.RpcCompleteAchievement(pc.PlayerId, 0, achievements[(int)NormalAchievements.Imp_AllAliveWin]);
                    });
                }
            }

            if (PlayerCatch.AllPlayerControls.Any(pc => pc.GetCustomRole() is CustomRoles.Cakeshop))
            {
                PlayerCatch.AllPlayerControls.Do(pc =>
                {
                    Achievements.RpcCompleteAchievement(pc.PlayerId, 0, achievements[(int)NormalAchievements.Other_EventRolePlay]);
                });
            }
            if (Main.CustomName.Value && Event.IsEventDay)
            {
                PlayerCatch.AllPlayerControls.Do(pc =>
                {
                    Achievements.RpcCompleteAchievement(pc.PlayerId, 0, achievements[(int)NormalAchievements.Other_EventRoleName]);
                });
            }
            if (Main.GameCount is 30)
            {
                PlayerCatch.AllPlayerControls.Do(pc =>
                {
                    Achievements.RpcCompleteAchievement(pc.PlayerId, 0, achievements[(int)NormalAchievements.Other_30Matches]);
                });
            }
        }
    }
}