using System;
using System.Collections.Generic;
using TownOfHost.Modules;

namespace TownOfHost;

static class Event
{
    public static bool IsChristmas = DateTime.Now.Month == 12 && DateTime.Now.Day is 24 or 25;
    public static bool IsValentine = DateTime.Now.Month == 2 && DateTime.Now.Day is 14;
    public static bool White = DateTime.Now.Month == 3 && DateTime.Now.Day is 14;
    public static bool IsTOHKBirthday = DateTime.Now.Month == 10 && DateTime.Now.Day is 31;
    public static bool IsTOHFBirthday = false; // リリースいつにしようかなぁ...
    public static bool IsAmongUsBirthday = DateTime.Now.Month == 6 && DateTime.Now.Day is 15;
    public static bool IsHalloween = (DateTime.Now.Month == 10 && DateTime.Now.Day is 31) || (DateTime.Now.Month == 11 && DateTime.Now.Day is 1 or 2 or 3 or 4 or 5 or 6 or 7);
    public static bool GoldenWeek = DateTime.Now.Month == 5 && DateTime.Now.Day is 3 or 4 or 5;
    public static bool April = DateTime.Now.Month == 4 && DateTime.Now.Day is 1 or 2 or 3 or 4 or 5 or 6 or 7 or 8;
    public static bool Tanabata = DateTime.Now.Month == 7 && DateTime.Now.Day is > 6 and < 15;
    public static bool IsEventDay => IsChristmas || White || IsTOHKBirthday || IsHalloween || GoldenWeek || April;
    public static bool Special = false;
    public static bool NowRoleEvent => false;//DateTime.Now.Month == 8 && DateTime.Now.Year is 2025;//&& DateTime.Now.Day is 16 or 17 or 18 or 19 or 20 or 21 or 22 or 23;
    public static List<string> OptionLoad = new();
    public static bool IsE(this CustomRoles role) => role is CustomRoles.SpeedStar or CustomRoles.Chameleon or CustomRoles.Firecracker;


    public enum Events
    {
        None,
        Christmas,
        Valentine,
        WhiteDay,
        Halloween,
        GoldenWeek,
        AprilFools,
        Tanabata,
        NewYearSeason,
        TOHKInitialRelease,
        TOHFInitialRelease,
        CanUseEventRole,
        Now
    }

    public static bool IsEventActive(Events @event) => @event switch
    {
        Events.None => false,
        Events.Christmas => IsChristmas,
        Events.Valentine => IsValentine,
        Events.WhiteDay => White,
        Events.Halloween => IsHalloween,
        Events.GoldenWeek => GoldenWeek,
        Events.AprilFools => April,
        Events.Tanabata => Tanabata,
        Events.TOHKInitialRelease => IsTOHKBirthday,
        Events.TOHFInitialRelease => IsTOHFBirthday,
        Events.CanUseEventRole => NowRoleEvent,
        Events.Now => true,
        _ => false
    };

    // イベントフラグは起動時に確定するのでキャッシュ
    private static Events? _cachedActiveEvent;
    public static Events GetActiveEvent()
    {
        if (_cachedActiveEvent is Events cached) return cached;
        var result = Events.None;
        foreach (var e in EnumHelper.GetAllValues<Events>())
        {
            if (IsEventActive(e))
            {
                result = e;
                break;
            }
        }
        _cachedActiveEvent = result;
        return result;
    }

    /// <summary>
    /// 期間限定ロールが使用可能かをチェックします<br/>
    /// 通常ロールはtrueを返します
    /// </summary>
    /// <returns>ロールが使用可能ならtrueを返します</returns>
    public static bool CheckRole(CustomRoles role, bool useApiData = true)
    {
        //イベント役職以外はtrueを返す!!
        if (!EventRoles.TryGetValue(role, out var check)) return true;

        //キャッシュ済みならそっちを使う
        if (cachedEventFlags.TryGetValue((role, useApiData), out bool cachedData))
            return cachedData;

        bool result = check.Invoke();
        if (!useApiData || (VersionInfoManager.version?.Events == null && VersionInfoManager.allversion?.Events == null))
        {
            //apiが使えない状態orフラグがfalseの場合はローカルの状態を使用
            cachedEventFlags[(role, false)] = result;
            return result;
        }

        var roleId = (int)role;
        var events = VersionInfoManager.version?.Events;
        var allverevents = VersionInfoManager.allversion?.Events;

        //全イベント情報をチェック
        if (events != null)
        {
            foreach (var data in events)
            {
                if (result) continue;
                result |= data.RoleId == roleId && data.Period?.IsActive == true;
            }
        }
        if (allverevents != null)
        {
            foreach (var data in allverevents)
            {
                if (result) continue;
                result |= data.RoleId == roleId && data.Period?.IsActive == true;
            }
        }
        cachedEventFlags[(role, true)] = result;
        return result;
    }
    public static Dictionary<CustomRoles, Func<bool>> EventRoles = new()
    {
        {CustomRoles.Altair,() => Tanabata},
        {CustomRoles.Vega,() => Tanabata},
        {CustomRoles.Cakeshop , () => NowRoleEvent},
        {CustomRoles.SpeedStar, () => NowRoleEvent},
        {CustomRoles.Chameleon, () => NowRoleEvent}

        // tohf
        ,
        {CustomRoles.MischievousGhost, () => IsHalloween},
        /// 表示しないやつ
        {CustomRoles.Firecracker, () => false},
        {CustomRoles.SurviveKillerActivated, () => false},
        {CustomRoles.BlindGhost, () => false},
        {CustomRoles.HijackImpostor, () => false },
        {CustomRoles.FallenAngel, () => false },
        {CustomRoles.Wretch, () => false },
        {CustomRoles.Archangel, () => false},
        {CustomRoles.MadMedium, () => false},
        {CustomRoles.Weakling, () => false},
        {CustomRoles.Failure, () => false},
        {CustomRoles.TimeKeeping, () => false},
    };

    public static Dictionary<(CustomRoles role, bool isApiData), bool> cachedEventFlags = new(EventRoles.Count);
}