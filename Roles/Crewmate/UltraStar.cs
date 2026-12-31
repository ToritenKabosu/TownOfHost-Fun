using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using UnityEngine;

namespace TownOfHost.Roles.Crewmate;

public sealed class UltraStar : RoleBase, IKiller, ISchrodingerCatOwner
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(UltraStar),
            player => new UltraStar(player),
            CustomRoles.UltraStar,
            () => OptionCanseeKillcooltime.GetBool() ? RoleTypes.Engineer : RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            9900,
            SetupOptionItem,
            "us",
            "#ffff8e",
            (4, 0)
        );
    public UltraStar(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        Speed = OptionSpeed.GetFloat();
        cankill = Optioncankill.GetBool();
        KillCool = Optionkillcool.GetFloat();
        PlayerColor = player.Data.DefaultOutfit.ColorId;
        CanseeAllplayer = OptionCanseeAllplayer.GetBool();
    }
    private static OptionItem OptionSpeed;
    private static OptionItem Optioncankill;
    private static OptionItem Optionkillcool;
    public static OptionItem OptionCheckKill;
    static OptionItem OptionCanseeKillcooltime;
    static OptionItem OptionCanseeAllplayer;
    enum OptionName
    {
        AddSpeed,
        UltraStarCankill,
        UltraStarcheckkill,
        UltraStarVentCanseekillcool,
        UltraStarCanseeallplayer
    }
    float colorchange;
    int PlayerColor;
    static bool CanseeAllplayer;
    private static float Speed;
    private static bool cankill;
    float KillCool;

    private static void SetupOptionItem()
    {
        OptionSpeed = FloatOptionItem.Create(RoleInfo, 9, OptionName.AddSpeed, new(0f, 5f, 0.25f), 2.0f, false)
            .SetValueFormat(OptionFormat.Multiplier);
        OptionCanseeAllplayer = BooleanOptionItem.Create(RoleInfo, 14, OptionName.UltraStarCanseeallplayer, false, false);
        Optioncankill = BooleanOptionItem.Create(RoleInfo, 10, OptionName.UltraStarCankill, false, false);
        Optionkillcool = FloatOptionItem.Create(RoleInfo, 13, GeneralOption.KillCooldown, new(0f, 180f, 0.5f), 30f, false, Optioncankill)
            .SetValueFormat(OptionFormat.Seconds);
        OptionCheckKill = BooleanOptionItem.Create(RoleInfo, 11, OptionName.UltraStarcheckkill, false, false, Optioncankill);
        OptionCanseeKillcooltime = BooleanOptionItem.Create(RoleInfo, 12, OptionName.UltraStarVentCanseekillcool, false, false, Optioncankill);
    }

    public override void OnFixedUpdate(PlayerControl player)
    {
        //ホストじゃない or タスクターンじゃない or 生存していない ならブロック
        if (!AmongUsClient.Instance.AmHost || GameStates.Intro || !GameStates.IsInTask || !player.IsAlive() || GameStates.CalledMeeting || GameStates.ExiledAnimate || !MyState.HasSpawned) return;
        {//参考→https://github.com/Yumenopai/TownOfHost_Y/releases/tag/v514.20.3
            colorchange %= 18;
            byte targetColor;
            switch (colorchange)
            {
                case 0: targetColor = 8; break;
                case 1: targetColor = 1; break;
                case 2: targetColor = 10; break;
                case 3: targetColor = 2; break;
                case 4: targetColor = 11; break;
                case 5: targetColor = 14; break;
                case 6: targetColor = 5; break;
                case 7: targetColor = 4; break;
                case 8: targetColor = 17; break;
                case 9: targetColor = 0; break;
                case 10: targetColor = 3; break;
                case 11: targetColor = 13; break;
                case 12: targetColor = 7; break;
                case 13: targetColor = 15; break;
                case 14: targetColor = 6; break;
                case 15: targetColor = 12; break;
                case 16: targetColor = 9; break;
                default: targetColor = 16; break;
            }
            if (player.Data.DefaultOutfit.ColorId != targetColor)
                player.RpcSetColor(targetColor);
            colorchange += Time.fixedDeltaTime * 1.5f;
        }
        if (cankill)
        {
            KillCool -= Time.fixedDeltaTime;
            Vector2 GSpos = player.transform.position;

            PlayerControl target = null;
            var KillRange = 0.4;

            foreach (var pc in PlayerCatch.AllAlivePlayerControls)
            {
                if (pc.PlayerId != player.PlayerId)
                {
                    float targetDistance = Vector2.Distance(GSpos, pc.transform.position);
                    if (targetDistance <= KillRange && player.CanMove && pc.CanMove)
                    {
                        target = pc;
                        break;
                    }
                }
            }
            if (target != null && cankill && KillCool <= 0)
            {
                KillCool = Optionkillcool.GetFloat();
                CustomRoleManager.OnCheckMurder(Player, target, Player, target, Killpower: OptionCheckKill.GetBool() ? 1 : 2);
                UtilsOption.MarkEveryoneDirtySettings();
                Player.RpcResetAbilityCooldown(Sync: true);
            }
        }
    }
    public override void OnMurderPlayerAsTarget(MurderInfo info)
    {
        if (cankill)
            Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[1]);
    }
    public override bool CanClickUseVentButton => false;
    public override bool OnEnterVent(PlayerPhysics physics, int ventId) => false;
    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.EngineerCooldown = KillCool;
    }
    public override void OnSpawn(bool initialState = false)
    {
        if (cankill)
        {
            KillCool = Optionkillcool.GetFloat() + 1.5f;
            Player.RpcResetAbilityCooldown(Sync: true);
        }
    }
    public override void OnReportDeadBody(PlayerControl _, NetworkedPlayerInfo __) => Player.RpcSetColor((byte)PlayerColor);
    public override void OverrideDisplayRoleNameAsSeen(PlayerControl seer, ref bool enabled, ref Color roleColor, ref string roleText, ref bool addon)
    {
        seer ??= Player;
        enabled |= CanseeAllplayer;
        roleText = $"{roleText}";
        addon |= false;
    }
    public override void StartGameTasks() => Main.AllPlayerSpeed[Player.PlayerId] += Speed;

    public override string GetAbilityButtonText() => GetString(StringNames.KillLabel);

    public bool CanUseSabotageButton() => false;
    bool IKiller.CanUseImpostorVentButton() => false;
    bool IKiller.CanKill => false;
    bool IKiller.IsKiller => true;
    public ISchrodingerCatOwner.TeamType SchrodingerCatChangeTo => ISchrodingerCatOwner.TeamType.Crew;
    public override void CheckWinner(GameOverReason reason)
    {
        if (Player.IsAlive() && Player.IsWinner(CustomWinner.Crewmate))
            Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[0]);
    }
    public static System.Collections.Generic.Dictionary<int, Achievement> achievements = new();
    [Attributes.DelayPluginModuleInitializer]
    public static void Load()
    {
        var n1 = new Achievement(RoleInfo, 0, 1, 0, 0);
        var l1 = new Achievement(RoleInfo, 1, 1, 0, 1);
        achievements.Add(0, n1);
        achievements.Add(1, l1);
    }
}