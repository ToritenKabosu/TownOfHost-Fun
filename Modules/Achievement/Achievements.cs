using System;
using System.Collections.Generic;
using System.Text;
using Hazel;
using TownOfHost.Attributes;
using TownOfHost.Roles.Core;

namespace TownOfHost;

class Achievements
{
    public static List<Achievement> GameCompleteAchievement = new();
    public static List<(Achievement achievement, int addcount)> UpdateStatesAchievement = new();
    [GameModuleInitializer]
    public static void init()
    {
        UpdateStatesAchievement.Clear();
        GameCompleteAchievement.Clear();
        AllPlayerAchievements = new();
    }
    public static Dictionary<string, List<Achievement>> AllPlayerAchievements = new();
    public static void RpcCompleteAchievement(byte playerid, int flug, int id)
    {
        var acchievement = Achievement.AllAchievements.TryGetValue(id, out var ac) ? ac : null;
        if (acchievement is not null)
            RpcCompleteAchievement(playerid, flug, acchievement);
    }
    public static void RpcCompleteAchievement(byte playerid, int flug, Achievement achievement, int addstate = 1)
    {
        try
        {
            if (flug == 0)
            {
                var key = playerid.GetPlayerControl().GetClient()?.ProductUserId ?? $"{PlayerCatch.GetPlayerInfoById(playerid).GetLogPlayerName()}";
                if (AllPlayerAchievements.TryGetValue(key, out var list))
                {
                    if (list.Contains(achievement) is false)
                    {
                        list.Add(achievement);
                        AllPlayerAchievements[key] = list;
                    }
                    else return;//もう送信済みなら以下の処理を行わない
                }
                else
                {
                    List<Achievement> achilist = [achievement];
                    AllPlayerAchievements.TryAdd(key, achilist);
                }
            }
            if (playerid == PlayerControl.LocalPlayer.PlayerId)
            {
                switch (flug)
                {
                    case 0:
                        if (achievement.IsCompleted) return;
                        if (!GameCompleteAchievement.Contains(achievement))
                            GameCompleteAchievement.Add(achievement);
                        break;
                    case 1:
                        UpdateStatesAchievement.Add((achievement, addstate));
                        break;
                    case 2:
                        if (achievement.IsCompleted) return;
                        if (!GameCompleteAchievement.Contains(achievement))
                            GameCompleteAchievement.Add(achievement);
                        break;
                }
                return;
            }
            else if (playerid.GetPlayerControl().IsModClient() && AmongUsClient.Instance.AmHost)
            {
                MessageWriter writer = AmongUsClient.Instance.StartRpcImmediately(PlayerControl.LocalPlayer.NetId, (byte)CustomRPC.GetAchievement, SendOption.None, -1);
                writer.Write(playerid);
                writer.Write(flug);
                writer.Write(achievement.id);
                AmongUsClient.Instance.FinishRpcImmediately(writer);
            }
        }
        catch (Exception ex)
        {
            Logger.Exception(ex, "Achievements_RpcCompleteAchievement");
        }
    }
    public static string ShowCompleteAchievement()
    {
        var text = "";
        foreach (var ach in GameCompleteAchievement)
        {
            text += GetAchievementNames(ach, "Title");
        }
        return text;
    }

    public static string GetAchievementNames(Achievement achievement, string key, int changetextflug = 0)
    {
        var name = $"{achievement.id}_{key}";
        if (Translator.achievementMaps.TryGetValue(name, out var n))
        {
            var text = n.GetValueOrDefault(Main.UsingJapanese ? 11 : 0, "");
            switch (changetextflug)
            {
                case 1: text = text.RemoveDeltext("<[^>]*?>", "???"); break;
                case 2: text = text.RemoveDeltext("<").RemoveDeltext(">"); break;
            }
            if (key == "Constraint" && text.StartsWith("-") && 0 < changetextflug) text = $"<i>{text}</i>";
            return text;
        }
        return "";
    }
    public static void UpdateAchievement()
    {
        if (Statistics.CheckAdd(false) is not "") return;
        foreach (var upac in UpdateStatesAchievement)
        {
            upac.achievement.UpdateStates(upac.addcount);
            if (upac.achievement.step <= upac.achievement.states && upac.achievement.IsCompleted is false && !GameCompleteAchievement.Contains(upac.achievement))
                GameCompleteAchievement.Add(upac.achievement);
        }
        foreach (var ac in GameCompleteAchievement)
        {
            ac.IsCompleted = true;
            // flug 0と2は回数を加算しないので、そのままだと 0/N と表示される
            if (ac.states < ac.step) ac.states = ac.step;
        }
        AchievementSaver.Save();
    }
    public static string GetAllAchievement()
    {
        var issave = Statistics.CheckAdd(false);
        if (issave is not "") return issave;
        var text = new StringBuilder("★Achievement\n");
        foreach (var achi in GameCompleteAchievement)
        {
            var mark = "";
            var color = "";
            switch (achi.Difficulty)
            {
                case 0: mark += "◎"; color = "<#674020>"; break;
                case 1: mark += "◆"; color = "<#aacbf7>"; break;
                case 2: mark += "★"; color = "<#ffea4e>"; break;
                case 3: mark += "ф"; color = "<#17f7aa>"; break;
            }
            text.Append($"{color}{mark}").Append("  ");
            text.Append($"～{GetAchievementNames(achi, "Title")}～</color>").Append(achi.role is CustomRoles.NotAssigned ? "" : $"<size=60%>({UtilsRoleText.GetRoleColorAndtext(achi.role)})</size>");
            text.Append($"<size=60%>{GetAchievementNames(achi, "Info")}</size>");
            text.Append('\n');
        }
        return text.ToString();
    }
}

public class Achievement
{
    public static Dictionary<int, Achievement> AllAchievements = new();
    public CustomRoles role;
    public int id;
    public int step;
    public int states;
    public int Difficulty;
    public bool IsHidden;
    public bool IsCompleted;

    /// <param name="step">条件達成に必要な回数</param>
    /// <param name="states">現在の進捗状況。回数記録用の変数として使用できます</param>
    /// <param name="difficulty">実績の達成難易度。0: ブロンズ 1:シルバー 2:ゴールド 3:青緑</param>
    /// <param name="IsHidden">隠し実績にするかどうか</param>
    public Achievement(SimpleRoleInfo roleinfo, int id, int step, int states, int difficulty, bool IsHidden = false)
    {
        this.role = roleinfo.RoleName;
        this.id = roleinfo.ConfigId + id;
        this.step = step;
        this.states = states;
        this.IsHidden = IsHidden;
        Difficulty = difficulty;
        IsCompleted = false;
        if (!AllAchievements.TryAdd(this.id, this))
        {
            Logger.Error($"{this.id}({role}-{id})が重複してます", "Achievement");
        }
    }
    /// <param name="step">条件達成に必要な回数</param>
    /// <param name="states">現在の進捗状況。回数記録用の変数として使用できます</param>
    /// <param name="difficulty">実績の達成難易度。0: ブロンズ 1:シルバー 2:ゴールド 3:青緑</param>
    /// <param name="IsHidden">隠し実績にするかどうか</param>
    public Achievement(CustomRoles role, int id, int step, int states, int difficulty, bool IsHidden = false)
    {
        this.role = role;
        this.id = id;
        this.step = step;
        this.states = states;
        this.IsHidden = IsHidden;
        Difficulty = difficulty;
        IsCompleted = false;
        if (!AllAchievements.TryAdd(this.id, this))
        {
            Logger.Error($"{this.id}({role}-{id})が重複してます", "Achievement");
        }
    }
    /// <param name="step">条件達成に必要な回数</param>
    /// <param name="states">現在の進捗状況。回数記録用の変数として使用できます</param>
    /// <param name="difficulty">実績の達成難易度。</param>
    /// <param name="IsHidden">隠し実績にするかどうか</param>
    public Achievement(SimpleRoleInfo roleinfo, int id, int step, int states, Difficulty difficulty, bool IsHidden = false)
        : this(roleinfo, id, step, states, (int)difficulty, IsHidden) { }
    /// <param name="step">条件達成に必要な回数</param>
    /// <param name="states">現在の進捗状況。回数記録用の変数として使用できます</param>
    /// <param name="difficulty">実績の達成難易度。</param>
    /// <param name="IsHidden">隠し実績にするかどうか</param>
    public Achievement(CustomRoles role, int id, int step, int states, Difficulty difficulty, bool IsHidden = false)
        : this(role, id, step, states, (int)difficulty, IsHidden) { }
    /// <param name="step">条件達成に必要な回数</param>
    /// <param name="states">現在の進捗状況。回数記録用の変数として使用できます</param>
    /// <param name="difficulty">実績の達成難易度。0: ブロンズ 1:シルバー 2:ゴールド 3:青緑</param>
    /// <param name="IsHidden">隠し実績にするかどうか</param>
    public Achievement(NormalAchievements achievementName, int step, int states, int difficulty, bool IsHidden = false)
    {
        this.role = CustomRoles.NotAssigned;
        this.id = (int)achievementName;
        this.step = step;
        this.states = states;
        this.IsHidden = IsHidden;
        Difficulty = difficulty;
        IsCompleted = false;
        if (!AllAchievements.TryAdd(this.id, this))
        {
            Logger.Error($"{this.id}({role}-{id})が重複してます", "Achievement");
        }
        var type = NormalAchievement.ConvertAchievementType(achievementName);
        // AllAchievements と同じく、重複しても例外にしない
        NormalAchievement.achievements.TryAdd(this.id, this);
        if (!NormalAchievement.typeachievement.TryAdd(type, [this]))
        {
            var list = NormalAchievement.typeachievement[type];
            list.Add(this);
            NormalAchievement.typeachievement[type] = list;
        }
    }
    public void UpdateStates(int addvalue = 1)
    {
        states += addvalue;
    }
    public void SetStates(int states, bool IsCompleted)
    {
        this.states = states;
        this.IsCompleted = IsCompleted;
    }
}

public enum Difficulty
{
    Bronze,
    Silver,
    Gold,
    BlueGreen
}