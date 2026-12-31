using System.Collections.Generic;

namespace TownOfHost;

static class NormalAchievement
{
    public static Dictionary<int, Achievement> achievements = new();
    public static Dictionary<NormalAchievementType, List<Achievement>> typeachievement = new();
    [Attributes.DelayPluginModuleInitializer]
    public static void Load()
    {
        // ===== Standard =====
        new Achievement(NormalAchievements.FirstMatch, 1, 0, 3);
        new Achievement(NormalAchievements.TOHF_Rookie, 3, 0, 0);
        new Achievement(NormalAchievements.TOHF_Novice, 10, 0, 0);
        new Achievement(NormalAchievements.TOHF_Star, 30, 0, 1);
        new Achievement(NormalAchievements.VeteranPlayer, 50, 0, 1);
        new Achievement(NormalAchievements.ElitePlayer, 100, 0, 2, true);
        new Achievement(NormalAchievements.ExpertPlayer, 200, 0, 2, true);
        new Achievement(NormalAchievements.TOHF_Master, 300, 0, 2, true);
        new Achievement(NormalAchievements.UltimateMaster, 400, 0, 2, true);
        new Achievement(NormalAchievements.SupremeMaster, 500, 0, 3, true);
        new Achievement(NormalAchievements.LegendaryMaster, 1000, 0, 3, true);

        new Achievement(NormalAchievements.FirstVictory, 1, 0, 0);
        new Achievement(NormalAchievements.StandardWin3, 3, 0, 0);
        new Achievement(NormalAchievements.StandardWin10, 10, 0, 1);
        new Achievement(NormalAchievements.StandardWin50, 50, 0, 2);
        new Achievement(NormalAchievements.StandardWin100, 100, 0, 3, true);

        // ===== HnS =====
        new Achievement(NormalAchievements.HnS_Play, 1, 0, 0);
        new Achievement(NormalAchievements.HnS_Play10, 10, 0, 0);
        new Achievement(NormalAchievements.HnS_Play50, 50, 0, 1);
        new Achievement(NormalAchievements.HnS_Play100, 100, 0, 2);
        new Achievement(NormalAchievements.HnS_Play200, 200, 0, 3, true);

        new Achievement(NormalAchievements.HnS_EscapeWin, 1, 0, 0);
        new Achievement(NormalAchievements.HnS_EscapeWin3, 3, 0, 0);
        new Achievement(NormalAchievements.HnS_EscapeWin10, 10, 0, 1);
        new Achievement(NormalAchievements.HnS_EscapeWin30, 30, 0, 1);
        new Achievement(NormalAchievements.HnS_EscapeWin50, 50, 0, 2);

        new Achievement(NormalAchievements.HnS_OniWin, 1, 0, 0);
        new Achievement(NormalAchievements.HnS_OniWin3, 3, 0, 0);
        new Achievement(NormalAchievements.HnS_OniWin5, 5, 0, 0);
        new Achievement(NormalAchievements.HnS_OniWin10, 10, 0, 1);
        new Achievement(NormalAchievements.HnS_OniWin30, 30, 0, 2);

        new Achievement(NormalAchievements.HnS_Kill5, 5, 0, 0);
        new Achievement(NormalAchievements.HnS_Kill50, 50, 0, 1);
        new Achievement(NormalAchievements.HnS_Kill100, 100, 0, 2);

        // ===== SuddenDeath =====
        new Achievement(NormalAchievements.Sudden_Play, 1, 0, 0);
        new Achievement(NormalAchievements.Sudden_Play3, 3, 0, 0);
        new Achievement(NormalAchievements.Sudden_Play10, 10, 0, 1);
        new Achievement(NormalAchievements.Sudden_Play30, 30, 0, 2);
        new Achievement(NormalAchievements.Sudden_Play100, 100, 0, 3, true);

        new Achievement(NormalAchievements.Sudden_Win10, 10, 0, 0);
        new Achievement(NormalAchievements.Sudden_Win50, 50, 0, 1);
        new Achievement(NormalAchievements.Sudden_Win100, 100, 0, 2);

        new Achievement(NormalAchievements.Sudden_RedWin, 1, 0, 0);
        new Achievement(NormalAchievements.Sudden_BlueWin, 1, 0, 0);
        new Achievement(NormalAchievements.Sudden_YellowWin, 1, 0, 0);
        new Achievement(NormalAchievements.Sudden_GreenWin, 1, 0, 0);
        new Achievement(NormalAchievements.Sudden_PurpleWin, 1, 0, 0);

        // ===== TaskBattle =====
        new Achievement(NormalAchievements.Task_Play, 1, 0, 0);
        new Achievement(NormalAchievements.Task_Play50, 50, 0, 0);
        new Achievement(NormalAchievements.Task_Play100, 100, 0, 1);

        new Achievement(NormalAchievements.Task_Win, 1, 0, 0);
        new Achievement(NormalAchievements.Task_Win5, 5, 0, 1);
        new Achievement(NormalAchievements.Task_Win50, 50, 0, 2);

        new Achievement(NormalAchievements.Task_Complete100, 100, 0, 0);
        new Achievement(NormalAchievements.Task_Complete300, 300, 0, 0);
        new Achievement(NormalAchievements.Task_Complete500, 500, 0, 1);
        new Achievement(NormalAchievements.Task_Complete1000, 1000, 0, 2);
        new Achievement(NormalAchievements.Task_Complete2200, 2200, 0, 3, true);

        new Achievement(NormalAchievements.Task_OneGame250, 1, 0, 3, true);

        // ===== MurderMystery =====
        new Achievement(NormalAchievements.MM_Play, 1, 0, 0);
        new Achievement(NormalAchievements.MM_Play10, 10, 0, 0);
        new Achievement(NormalAchievements.MM_Play50, 50, 0, 1);

        new Achievement(NormalAchievements.MM_CrewWin, 1, 0, 0);
        new Achievement(NormalAchievements.MM_CrewWin5, 5, 0, 0);
        new Achievement(NormalAchievements.MM_CrewWin50, 50, 0, 1);

        new Achievement(NormalAchievements.MM_KillerWin, 1, 0, 0);
        new Achievement(NormalAchievements.MM_KillerWin3, 3, 0, 1);
        new Achievement(NormalAchievements.MM_KillerWin30, 30, 0, 2);

        // ===== Killer =====
        new Achievement(NormalAchievements.Kill_Total3, 3, 0, 0);
        new Achievement(NormalAchievements.Kill_Total10, 10, 0, 0);
        new Achievement(NormalAchievements.Kill_Total50, 50, 0, 0);
        new Achievement(NormalAchievements.Kill_Total100, 100, 0, 1);
        new Achievement(NormalAchievements.Kill_Total300, 300, 0, 2);
        new Achievement(NormalAchievements.Kill_Total1000, 1000, 0, 3, true);

        new Achievement(NormalAchievements.Explosion3, 3, 0, 0);

        new Achievement(NormalAchievements.SpecialKill3, 3, 0, 0);
        new Achievement(NormalAchievements.SpecialKill30, 30, 0, 1);
        new Achievement(NormalAchievements.SpecialKill100, 100, 0, 2);

        new Achievement(NormalAchievements.KillPower2_3, 3, 0, 0);
        new Achievement(NormalAchievements.KillPower3_3, 3, 0, 0);
        new Achievement(NormalAchievements.KillPower10_3, 3, 0, 0);

        new Achievement(NormalAchievements.Kill3_OneTurn, 1, 0, 1);
        new Achievement(NormalAchievements.Kill5_OneTurn, 1, 0, 2);

        new Achievement(NormalAchievements.KillImpostor, 1, 0, 0);

        new Achievement(NormalAchievements.Kill3_OneGame, 1, 0, 0);
        new Achievement(NormalAchievements.Kill5_OneGame, 1, 0, 1);
        new Achievement(NormalAchievements.Kill7_OneGame, 1, 0, 2, true);

        new Achievement(NormalAchievements.NoKillWin, 1, 0, 2, true);

        // ===== Impostor =====
        new Achievement(NormalAchievements.Imp_Win3, 3, 0, 0);
        new Achievement(NormalAchievements.Imp_Win10, 10, 0, 0);
        new Achievement(NormalAchievements.Imp_Win30, 30, 0, 0);
        new Achievement(NormalAchievements.Imp_Win50, 50, 0, 1);
        new Achievement(NormalAchievements.Imp_Win100, 100, 0, 2);

        new Achievement(NormalAchievements.Imp_SabotageWin, 1, 0, 1, true);
        new Achievement(NormalAchievements.Imp_CamoKill, 1, 0, 0);
        new Achievement(NormalAchievements.Imp_NoExile, 1, 0, 1);
        new Achievement(NormalAchievements.Imp_AllAliveWin, 1, 0, 0);

        // ===== Madmate =====
        new Achievement(NormalAchievements.Mad_Win3, 3, 0, 0);
        new Achievement(NormalAchievements.Mad_Win25, 25, 0, 1);
        new Achievement(NormalAchievements.Mad_Win50, 50, 0, 2);
        new Achievement(NormalAchievements.Mad_KilledByImp, 1, 0, 1);

        // ===== Crew =====
        new Achievement(NormalAchievements.Crew_Win10, 10, 0, 0);
        new Achievement(NormalAchievements.Crew_Win30, 30, 0, 0);
        new Achievement(NormalAchievements.Crew_Win50, 50, 0, 0);
        new Achievement(NormalAchievements.Crew_Win100, 100, 0, 1, true);
        new Achievement(NormalAchievements.Crew_Win200, 200, 0, 2, true);

        new Achievement(NormalAchievements.Task_100, 100, 0, 0);
        new Achievement(NormalAchievements.Task_200, 200, 0, 0);
        new Achievement(NormalAchievements.Task_300, 300, 0, 1);
        new Achievement(NormalAchievements.Task_All10, 10, 0, 0);
        new Achievement(NormalAchievements.Task_All100, 100, 0, 2);

        // ===== Neutral =====
        new Achievement(NormalAchievements.Neutral_Win, 1, 0, 0);
        new Achievement(NormalAchievements.Neutral_Win5, 5, 0, 0);
        new Achievement(NormalAchievements.Neutral_Win30, 30, 0, 1);

        // ===== Other =====
        new Achievement(NormalAchievements.Other_EventRoleName, 1, 0, 0);
        new Achievement(NormalAchievements.Other_EventRolePlay, 1, 0, 0);
        new Achievement(NormalAchievements.Other_30Matches, 30, 0, 1);
        new Achievement(NormalAchievements.Other_FirstKilled, 1, 0, 0);
    }
    public static string GetButtonName(this NormalAchievements achievementName)
        => ConvertAchievementType(achievementName).GetButtonName();
    public static string GetButtonName(this NormalAchievementType achievementName)
    {
        return achievementName switch
        {
            NormalAchievementType.Standard1 => $"<{Main.ModColor}>Standard</color>",
            NormalAchievementType.HideAndSeek => $"<#ff1919>Hide<#ffff00>And<#8cffff>Seek",
            NormalAchievementType.SuddenDeath => $"<#ff9966>SuddenDeath</color>",
            NormalAchievementType.TaskBattle => $"<#8cb8ff>TaskBattle</color>",
            NormalAchievementType.MurderMystery => $"<#1a389c>MurderMystery</color>",
            NormalAchievementType.KillerRole1 => $"<#e7959a>Killer</color>",
            NormalAchievementType.ImpostorRole1 => $"<#ff1919>Impostor</color>",
            NormalAchievementType.CrewmateRole1 => $"<#8cffff>Crewmate</color>",
            NormalAchievementType.MadmateRole1 => "<#ff7f50>Madmate</color>",
            NormalAchievementType.NeutralRole1 => "<#cccccc>Neutral</color>",
            NormalAchievementType.Other => $"<#17f7aa>Other</color>",
            _ => "",
        };
    }
    public static NormalAchievementType ConvertAchievementType(NormalAchievements achievementName)
    {
        var id = (int)achievementName;

        if (id >= 100000 && id < 200000) return NormalAchievementType.Standard1;
        if (id >= 200000 && id < 300000) return NormalAchievementType.HideAndSeek;
        if (id >= 300000 && id < 400000) return NormalAchievementType.SuddenDeath;
        if (id >= 400000 && id < 500000) return NormalAchievementType.TaskBattle;
        if (id >= 500000 && id < 600000) return NormalAchievementType.MurderMystery;
        if (id >= 600000 && id < 700000) return NormalAchievementType.KillerRole1;
        if (id >= 700000 && id < 800000) return NormalAchievementType.ImpostorRole1;
        if (id >= 800000 && id < 900000) return NormalAchievementType.MadmateRole1;
        if (id >= 900000 && id < 1000000) return NormalAchievementType.CrewmateRole1;
        if (id >= 1000000 && id < 1100000) return NormalAchievementType.NeutralRole1;

        return NormalAchievementType.Other;
    }
}

public enum NormalAchievementType
{
    Standard1,
    HideAndSeek,
    SuddenDeath,
    TaskBattle,
    MurderMystery,
    KillerRole1,
    ImpostorRole1,
    MadmateRole1,
    CrewmateRole1,
    NeutralRole1,
    Other,
}