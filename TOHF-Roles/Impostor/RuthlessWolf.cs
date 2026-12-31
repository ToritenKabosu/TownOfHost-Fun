// 考案: ぷりんさん

// メモ:
// リアクター::終わった時単独
// 通信::ベント不可
// 停電::インポスターにも効果あり
// キノコ::仲間が分からない
using System.Collections.Generic;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;

namespace TownOfHost.Roles.Impostor;

public sealed class RuthlessWolf : RoleBase, IKiller
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(RuthlessWolf),
            player => new RuthlessWolf(player),
            CustomRoles.RuthlessWolf,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            10003700,
            null,
            "rw",
            "#ff1919",
            (8, 202),
            isCantSeeTeammates: true,
            isTohfRole: true
        );
    public RuthlessWolf(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        isReactor = false;
        isComms = false;
        isElec = false;
        isMms = false;

        if (Main.NormalOptions.MapId == (byte)CustomMapNames.Fungle)
            impTypes = new();
    }

    enum Opts
    {

    }

    /// <summary>冷酷な狼がリアクターを起こしている最中かどうか</summary>
    public static bool isReactor;
    /// <summary>冷酷な狼が通信を起こしている最中かどうか</summary>
    public static bool isComms;
    /// <summary>冷酷な狼が停電を起こしている最中かどうか</summary>
    public static bool isElec;
    /// <summary>冷酷な狼がキノコカオスを起こしている最中かどうか</summary>
    public static bool isMms;

    Dictionary<byte, RoleTypes> impTypes; // キノコサボで使う、RoleType一覧

    public void OnMurderPlayerAsKiller(MurderInfo info)
    {
        if (info.AttemptTarget.GetCustomRole().IsImpostor())
            Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[0]);
    }

    public override bool OnInvokeSabotage(SystemTypes systemType)
    {
        if (systemType is SystemTypes.HeliSabotage or SystemTypes.LifeSupp or SystemTypes.Reactor or SystemTypes.Laboratory)
            isReactor = true;
        else if (systemType is SystemTypes.Comms)
            isComms = true;
        else if (systemType is SystemTypes.Electrical)
            isElec = true;
        else if (systemType is SystemTypes.MushroomMixupSabotage)
        {
            isMms = true;
            foreach (var pc in PlayerCatch.AllAlivePlayerControls)
            {
                if (!pc.GetCustomRole().IsImpostor()) continue;
                ToDesyncImp(pc);
            }
        }

        return true;
    }
    public override void AfterSabotage(SystemTypes systemType)
    {
        if (isMms)
        {
            foreach (var pc in PlayerCatch.AllAlivePlayerControls)
            {
                if (!pc.GetCustomRole().IsImpostor()) continue;
                ToDefaultImp(pc);
            }
        }
        isComms = false;
        isElec = false;
        isMms = false;
        // CheckWinnerに影響与えそうなので(?)
        _ = new LateTask(() =>
        {
            isReactor = false;
        }, 1.5f, "delay for isReactor to false by rw");
    }

    public override void CheckWinner(GameOverReason reason)
    {
        if (reason == GameOverReason.ImpostorsBySabotage && isReactor)
        {
            CustomWinnerHolder.ResetAndSetWinner(CustomWinner.RuthlessWolf);
            CustomWinnerHolder.WinnerIds.Clear();
            CustomWinnerHolder.WinnerIds.Add(Player.PlayerId);

            Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[1]);
        }
    }

    public override void StartGameTasks()
    {
        _ = new LateTask(() =>
        {
            ToDesyncImp();
        }, 1.2f + Main.LagTime, "to desync imp(ruthless wolf)");
    }

    public override void OnSpawn(bool initialState = true)
    {
        _ = new LateTask(() =>
        {
            ToDesyncImp();
        }, Main.LagTime - 0.1f, "to desync imp spawn(ruthless wolf)");
    }

    // StepShifterから
    private void ToDesyncImp()
    {
        RoleTypes type = RoleTypes.Impostor;

        foreach (var pc in PlayerCatch.AllAlivePlayerControls)
        {
            var role = pc.GetCustomRole();
            if (Is(pc))
                pc.RpcSetRoleDesync(type, Player.GetClientId());
            else
                pc.RpcSetRoleDesync(RoleTypes.Scientist, Player.GetClientId());
        }

        if (Is(PlayerControl.LocalPlayer))
        {
            PlayerControl.LocalPlayer.StartCoroutine(PlayerControl.LocalPlayer.CoSetRole(type, Main.SetRoleOverride));
            RoleManager.Instance.SetRole(PlayerControl.LocalPlayer, type);
        }

        Player.SetKillCooldown(Main.NormalOptions.KillCooldown, delay: true);
        LogInfo("RoleTypeをImpにしました");
    }

    private void ToDesyncImp(PlayerControl target)
    {
        if (!target.GetCustomRole().IsImpostor()) return;
        RoleTypes type = target.Data.RoleType;
        impTypes[target.PlayerId] = type;

        foreach (var pc in PlayerCatch.AllAlivePlayerControls)
        {
            var role = pc.GetCustomRole();
            if (target.Is(pc))
                pc.RpcSetRoleDesync(type, target.GetClientId());
            else
                pc.RpcSetRoleDesync(RoleTypes.Scientist, target.GetClientId());
        }

        if (target.Is(PlayerControl.LocalPlayer))
        {
            PlayerControl.LocalPlayer.StartCoroutine(PlayerControl.LocalPlayer.CoSetRole(type, Main.SetRoleOverride));
            RoleManager.Instance.SetRole(PlayerControl.LocalPlayer, type);
        }

        target.SetKillCooldown(Main.NormalOptions.KillCooldown, delay: true);
        LogInfo($"{target.GetRealName()}をDesyncImpostorにしました");
    }

    private void ToDefaultImp(PlayerControl target)
    {
        if (!target.GetCustomRole().IsImpostor()) return;
        if (impTypes.TryGetValue(target.PlayerId, out var type))
        {
            impTypes.Remove(target.PlayerId);

            foreach (var pc in PlayerCatch.AllAlivePlayerControls)
            {
                var role = pc.GetCustomRole();
                if (target.Is(pc) || pc.GetCustomRole().IsImpostor())
                    pc.RpcSetRoleDesync(type, target.GetClientId());
                else
                    pc.RpcSetRoleDesync(RoleTypes.Scientist, target.GetClientId());
            }

            if (target.Is(PlayerControl.LocalPlayer))
            {
                PlayerControl.LocalPlayer.StartCoroutine(PlayerControl.LocalPlayer.CoSetRole(type, Main.SetRoleOverride));
                RoleManager.Instance.SetRole(PlayerControl.LocalPlayer, type);
            }

            target.SetKillCooldown(Main.NormalOptions.KillCooldown, delay: true);
            LogInfo($"{target.GetRealName()}をDefaultImpostorにしました");
        }
    }

    public bool CanUseSabotageButton() => true;

    public static Dictionary<int, Achievement> achievements = new();
    [Attributes.DelayPluginModuleInitializer]
    public static void Load()
    {
        var a1 = new Achievement(RoleInfo, 0, 0, 0, Difficulty.Bronze);
        var a2 = new Achievement(RoleInfo, 1, 0, 0, Difficulty.Silver);
        achievements.Add(0, a1);
        achievements.Add(1, a2);
    }
}
