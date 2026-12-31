using System.Collections.Generic;
using System.Linq;

namespace TownOfHost;

public static class Moderators
{
    public struct Moderator
    {
        public byte PlayerId;
        public bool AllowKick;
        public bool AllowBan;
        public bool AllowGameStart;
        public bool AllowCommandAccess;
    }
    public enum ModeratorPermission
    {
        None,
        Kick,
        Ban,
        GameStart,
        CommandAccess
    }
    static List<Moderator> ModeratorList = new();

    public static void AddModerator(this PC pc, bool allowKick = false, bool allowBan = false, bool allowGameStart = false, bool allowCommandAccess = false)
        => AddModerator(pc.PlayerId, allowKick, allowBan, allowGameStart, allowCommandAccess);
    public static void RemoveModerator(this PC pc)
        => RemoveModerator(pc.PlayerId);
    public static bool IsModerator(this PC pc)
        => IsModerator(pc.PlayerId);
    public static void GrantPermission(this PC pc, ModeratorPermission permission)
        => GrantPermission(pc.PlayerId, permission);
    public static void RevokePermission(this PC pc, ModeratorPermission permission)
        => RevokePermission(pc.PlayerId, permission);
    public static bool HasPermission(this PC pc, ModeratorPermission permission)
        => HasPermission(pc.PlayerId, permission);

    public static void AddModerator(byte playerId, bool allowKick = false, bool allowBan = false, bool allowGameStart = false, bool allowCommandAccess = false)
    {
        ModeratorList.RemoveAll(m => m.PlayerId == playerId);
        ModeratorList.Add(new Moderator
        {
            PlayerId = playerId,
            AllowKick = allowKick,
            AllowBan = allowBan,
            AllowGameStart = allowGameStart,
            AllowCommandAccess = allowCommandAccess
        });
    }
    public static void RemoveModerator(byte playerId) => ModeratorList.RemoveAll(m => m.PlayerId == playerId);
    public static bool IsModerator(byte playerId) => ModeratorList.Any(m => m.PlayerId == playerId);
    public static void GrantPermission(byte playerId, ModeratorPermission permission)
    {
        int index = ModeratorList.FindIndex(m => m.PlayerId == playerId);
        if (index == -1) return;
        var moderator = ModeratorList[index];
        switch (permission)
        {
            case ModeratorPermission.Kick:
                moderator.AllowKick = true;
                break;
            case ModeratorPermission.Ban:
                moderator.AllowBan = true;
                break;
            case ModeratorPermission.GameStart:
                moderator.AllowGameStart = true;
                break;
            case ModeratorPermission.CommandAccess:
                moderator.AllowCommandAccess = true;
                break;
        }
        ModeratorList[index] = moderator;
    }
    public static void RevokePermission(byte playerId, ModeratorPermission permission)
    {
        int index = ModeratorList.FindIndex(m => m.PlayerId == playerId);
        if (index == -1) return;
        var moderator = ModeratorList[index];
        switch (permission)
        {
            case ModeratorPermission.Kick:
                moderator.AllowKick = false;
                break;
            case ModeratorPermission.Ban:
                moderator.AllowBan = false;
                break;
            case ModeratorPermission.GameStart:
                moderator.AllowGameStart = false;
                break;
            case ModeratorPermission.CommandAccess:
                moderator.AllowCommandAccess = false;
                break;
        }
        ModeratorList[index] = moderator;
    }
    public static bool HasPermission(byte playerId, ModeratorPermission permission)
    {
        int index = ModeratorList.FindIndex(m => m.PlayerId == playerId);
        if (index == -1) return false;
        var moderator = ModeratorList[index];
        return permission switch
        {
            ModeratorPermission.Kick => moderator.AllowKick,
            ModeratorPermission.Ban => moderator.AllowBan,
            ModeratorPermission.GameStart => moderator.AllowGameStart,
            ModeratorPermission.CommandAccess => moderator.AllowCommandAccess,
            _ => false
        };
    }
}
