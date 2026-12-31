

using System;
using System.Collections.Generic;

namespace TownOfHost;

class GameModeManager
{
    static CustomOptionTags[] GameAndOther = [CustomOptionTags.GameOption, CustomOptionTags.OtherOption];
    static CustomOptionTags[] Standard = Combine([CustomOptionTags.Standard, CustomOptionTags.Role], GameAndOther);
    static CustomOptionTags[] HideAndSeek = Combine([CustomOptionTags.HideAndSeek], GameAndOther);
    static CustomOptionTags[] TaskBattle = Combine([CustomOptionTags.TaskBattle], GameAndOther);
    static CustomOptionTags[] SuddenDeath = Combine([CustomOptionTags.SuddenDeath], GameAndOther);
    static CustomOptionTags[] StandardHAS = Combine([CustomOptionTags.StandardHAS], GameAndOther);
    static CustomOptionTags[] MurderMystery = Combine([CustomOptionTags.MurderMystery], GameAndOther);
    /// <summary>
    /// 現在のゲームモードに応じたタグを取得します。
    /// </summary>
    public static CustomOptionTags[] GetTags(CustomGameMode gamemode = CustomGameMode.All)
    {
        return gamemode switch
        {
            CustomGameMode.Standard => Standard,
            CustomGameMode.HideAndSeek => HideAndSeek,
            CustomGameMode.TaskBattle => TaskBattle,
            CustomGameMode.SuddenDeath => SuddenDeath,
            CustomGameMode.StandardHAS => StandardHAS,
            CustomGameMode.MurderMystery => MurderMystery,
            _ => [CustomOptionTags.All]
        };
    }

    static CustomOptionTags[] Combine(params CustomOptionTags[][] parts) // いつかUtilsF.csとかに入れたい
    {
        var total = 0;
        foreach (var p in parts) total += p.Length;
        var result = new CustomOptionTags[total];
        var offset = 0;
        foreach (var p in parts)
        {
            Array.Copy(p, 0, result, offset, p.Length);
            offset += p.Length;
        }
        return result;
    }

    public static bool IsStandardClass()
        => Options.CurrentGameMode is CustomGameMode.Standard or CustomGameMode.StandardHAS or CustomGameMode.SuddenDeath or CustomGameMode.MurderMystery;
}
