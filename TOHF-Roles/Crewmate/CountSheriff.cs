// ===================================================================================================================================================================================================================== //
// ベース: Roles/Crewmate/Sheriff.cs
using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using TownOfHost.Roles.Impostor;
using TownOfHost.Roles.Neutral;
using UnityEngine;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

public sealed class CountSheriff : RoleBase, IKiller, ISchrodingerCatOwner, ICustomizeRoleHint
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(CountSheriff),
            player => new CountSheriff(player),
            CustomRoles.CountSheriff,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Crewmate,
            10004300,
            SetupOptionItem,
            "sh",
            "#f8cd46",
            (2, 3),
            true,
            introSound: () => AudioLoader.LoadAudio("TownOfHost.Resources.Audios.FromSoundEffectLab.Sheriff_Intro.wav"),
            isTohfRole: true,
            Desc: () => (CountType.GetValue() != 0 ? "CountSheriffDesc" : "CountSheriffDesc1").GetString()
            , showNoRandomKillNotice: () => ShowNoRandomKillNotice.GetBool()
        );
    public CountSheriff(PlayerControl player)
    : base(
        RoleInfo,
        player,
        () => HasTask.False
    )
    {
        ShotLimit = ShotLimitOpt.GetInt();
        CurrentKillCooldown = KillCooldown.GetFloat();
    }

    public static OptionItem KillCooldown;
    private static OptionItem MisfireKillsTarget;
    public static OptionItem ShotLimitOpt;
    public static OptionItem CanKillAllAlive;
    public static OptionItem CanKillNeutrals;
    public static OptionItem CanKillLovers;

    // CountSheriff
    public static OptionItem CountType,
        CrewmateCountUntilTurn, // Considered Crewmate until certain turns pass
        CrewmateCountUntilNumberOfTurn,
        ShowNoRandomKillNotice;

    public string GetRoleHint() => string.Format("CountSheriffCHint".GetString(), GetCountSheriffCountType().GetStringV2());

    enum OptionName
    {
        SheriffMisfireKillsTarget,
        SheriffShotLimit,
        SheriffCanKillAllAlive,
        SheriffCanKillNeutrals,
        SheriffCanKill,
        SheriffCanKillLovers

        , CountSheriffCountType,
        CrewmateCountUntilTurn,
        CrewmateCountUntilNumberOfTurn
    }
    public static Dictionary<CustomRoles, OptionItem> KillTargetOptions = new();
    public static Dictionary<ISchrodingerCatOwner.TeamType, OptionItem> SchrodingerCatKillTargetOptions = new();
    public int ShotLimit = 0;
    public float CurrentKillCooldown = 30;
    public static readonly string[] KillOption =
    {
        "SheriffCanKillAll", "SheriffCanKillSeparately"
    };

    ISchrodingerCatOwner.TeamType ISchrodingerCatOwner.SchrodingerCatChangeTo => ISchrodingerCatOwner.TeamType.Crew;

    enum CountSheriffCountTypes
    {
        Impostor,
        Jackal,
        Remotekiller,
        GrimReaper,
        Fox,
        Yandere,
        Jellyfish,
        CountSheriff
    }

    public static CountTypes GetCountSheriffCountType()
    {
        return CountType.GetValue() switch
        {
            0 => CountTypes.Impostor,
            1 => CountTypes.Jackal,
            2 => CountTypes.Remotekiller,
            3 => CountTypes.GrimReaper,
            4 => CountTypes.Fox,
            5 => CountTypes.Yandere,
            6 => CountTypes.Jellyfish,
            7 => CountTypes.CountSheriff,
            _ => CountTypes.None
        };
    }

    private static void SetupOptionItem()
    {
        KillCooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.KillCooldown, new(0f, 990f, 0.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        OverrideKilldistance.Create(RoleInfo, 8);
        MisfireKillsTarget = BooleanOptionItem.Create(RoleInfo, 11, OptionName.SheriffMisfireKillsTarget, false, false);
        ShotLimitOpt = IntegerOptionItem.Create(RoleInfo, 12, OptionName.SheriffShotLimit, new(1, 15, 1), 15, false)
            .SetValueFormat(OptionFormat.Times);
        CanKillAllAlive = BooleanOptionItem.Create(RoleInfo, 15, OptionName.SheriffCanKillAllAlive, true, false);
        SetUpKillTargetOption(CustomRoles.Madmate, 13);
        CanKillNeutrals = StringOptionItem.Create(RoleInfo, 14, OptionName.SheriffCanKillNeutrals, KillOption, 0, false);
        SetUpNeutralOptions(30);
        CanKillLovers = BooleanOptionItem.Create(RoleInfo, 16, OptionName.SheriffCanKillLovers, true, false);

        CountType = StringOptionItem.Create(RoleInfo, 17, OptionName.CountSheriffCountType, EnumHelper.GetAllNames<CountSheriffCountTypes>(), (byte)CountSheriffCountTypes.CountSheriff, false);
        CrewmateCountUntilTurn = UtilsF.BoolOpt(RoleInfo, 18, OptionName.CrewmateCountUntilTurn, false).SetInfo("CrewmateCountUntilTurnInfo".GetString());
        CrewmateCountUntilNumberOfTurn = IntegerOptionItem.Create(RoleInfo, 19, OptionName.CrewmateCountUntilNumberOfTurn, new(1, 20, 1), 3, false, parent: CrewmateCountUntilTurn).SetValueFormat(OptionFormat.day);
        ShowNoRandomKillNotice = UtilsF.SetupShowNoRandomKillNoticeOption(RoleInfo, 20);
    }
    public static void SetUpNeutralOptions(int idOffset)
    {
        foreach (var neutral in CustomRolesHelper.AllStandardRoles.Where(x => x.IsNeutral()).ToArray())
        {
            if (neutral is CustomRoles.SchrodingerCat) continue;
            SetUpKillTargetOption(neutral, idOffset, true, CanKillNeutrals);
            idOffset++;
        }
        foreach (var catType in EnumHelper.GetAllValues<ISchrodingerCatOwner.TeamType>())
        {
            if ((byte)catType < 50)
            {
                continue;
            }
            SetUpSchrodingerCatKillTargetOption(catType, idOffset, true, CanKillNeutrals);
            idOffset++;
        }
    }
    public static void SetUpKillTargetOption(CustomRoles role, int idOffset, bool defaultValue = true, OptionItem parent = null)
    {
        var id = RoleInfo.ConfigId + idOffset;
        if (parent == null) parent = RoleInfo.RoleOption;
        var roleName = UtilsRoleText.GetRoleName(role);
        Dictionary<string, string> replacementDic = new()
        {
            { "%role%", Utils.ColorString(UtilsRoleText.GetRoleColor(role), roleName) }
        };
        KillTargetOptions[role] = BooleanOptionItem.Create(id, OptionName.SheriffCanKill + "%role%", defaultValue, RoleInfo.Tab, false).SetParent(parent).SetParentRole(CustomRoles.CountSheriff);
        KillTargetOptions[role].ReplacementDictionary = replacementDic;
    }
    public static void SetUpSchrodingerCatKillTargetOption(ISchrodingerCatOwner.TeamType catType, int idOffset, bool defaultValue = true, OptionItem parent = null)
    {
        var id = RoleInfo.ConfigId + idOffset;
        parent ??= RoleInfo.RoleOption;
        Dictionary<string, string> replacementDic = new()
        {
            { "%cat%", $"<color={StringHelper.ColorCode(SchrodingerCat.GetCatColor(catType))}>{UtilsRoleText.GetRoleName(CustomRoles.SchrodingerCat)}({GetRoleString(catType.ToString())})</color>" },
        };
        SchrodingerCatKillTargetOptions[catType] = BooleanOptionItem.Create(id, OptionName.SheriffCanKill + "%cat%", defaultValue, RoleInfo.Tab, false).SetParent(parent).SetParentRole(CustomRoles.CountSheriff);
        SchrodingerCatKillTargetOptions[catType].ReplacementDictionary = replacementDic;
    }
    public override void Add()
    {
        var playerId = Player.PlayerId;
        CurrentKillCooldown = KillCooldown.GetFloat();

        ShotLimit = ShotLimitOpt.GetInt();
        LogInfo($"{PlayerCatch.GetPlayerById(playerId)?.GetNameWithRole().RemoveHtmlTags()} : 残り{ShotLimit}発");
    }
    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(ShotLimit);
    }
    public override void ReceiveRPC(MessageReader reader)
    {
        ShotLimit = reader.ReadInt32();
    }
    public float CalculateKillCooldown() => CanUseKillButton() ? CurrentKillCooldown : 0f;
    public bool CanUseKillButton()
        => Player.IsAlive()
        && (CanKillAllAlive.GetBool() || GameStates.AlreadyDied)
        && ShotLimit > 0;
    public bool CanUseImpostorVentButton() => false;
    public bool CanUseSabotageButton() => false;
    public override void ApplyGameOptions(IGameOptions opt)
    {
        opt.SetVision(false);
    }
    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (Is(info.AttemptKiller) && !info.IsSuicide)
        {
            (var killer, var target) = info.AttemptTuple;

            LogInfo($"{killer.GetNameWithRole().RemoveHtmlTags()} : 残り{ShotLimit}発");
            if (ShotLimit <= 0)
            {
                info.DoKill = false;
                return;
            }
            ShotLimit--;
            SendRPC();
            var AlienTairo = false;
            var targetroleclass = target.GetRoleClass();
            if ((targetroleclass as Alien)?.CheckSheriffKill(target) == true) AlienTairo = true;
            if ((targetroleclass as JackalAlien)?.CheckSheriffKill(target) == true) AlienTairo = true;
            if ((targetroleclass as AlienHijack)?.CheckSheriffKill(target) == true) AlienTairo = true;
            if ((targetroleclass as SurviveKillerActivated)?.CheckSheriffKill(target) == true) AlienTairo = true;

            if (!CanBeKilledBy(target) || AlienTairo)
            {
                //ターゲットが大狼かつ死因を変える設定なら死因を変える、それ以外はMisfire
                PlayerState.GetByPlayerId(killer.PlayerId).DeathReason =
                            target.Is(CustomRoles.Tairou) && Tairou.TairoDeathReason ? CustomDeathReason.Counter :
                            target.Is(CustomRoles.SurviveKillerActivated) && SurviveKillerNormal.TairoNotify.GetBool() ? CustomDeathReason.Counter :
                            target.Is(CustomRoles.Alien) && Alien.TairoDeathReason ? CustomDeathReason.Counter :
                            (target.Is(CustomRoles.JackalAlien) && JackalAlien.TairoDeathReason ? CustomDeathReason.Counter :
                            (target.Is(CustomRoles.AlienHijack) && Alien.TairoDeathReason ? CustomDeathReason.Counter : CustomDeathReason.Misfire));
                killer.RpcMurderPlayer(killer);
                UtilsGameLog.AddGameLog("CountSheriff", string.Format(GetString("SheriffMissLog"), UtilsName.GetPlayerColor(target.PlayerId)));
                if (!MisfireKillsTarget.GetBool())
                {
                    info.DoKill = false;
                    return;
                }
            }

            killer.ResetKillCooldown();
        }
        return;
    }
    public override string GetProgressText(bool comms = false, bool gamelog = false) => Utils.ColorString(CanUseKillButton() ? Color.yellow : Color.gray, $"({ShotLimit})");
    public static bool CanBeKilledBy(PlayerControl player)
    {
        var cRole = player.GetCustomRole();

        if (player.GetRoleClass() is SchrodingerCat schrodingerCat)
        {
            if (schrodingerCat.Team == ISchrodingerCatOwner.TeamType.None)
            {
                Logger.Warn($"カウントシェリフ({player.GetRealName()})にキルされたシュレディンガーの猫のロールが変化していません", nameof(CountSheriff));
                return false;
            }
            else
            {
                if (player.IsLovers() && CanKillLovers.GetBool()) return true;
            }
            return schrodingerCat.Team switch
            {
                ISchrodingerCatOwner.TeamType.Mad => KillTargetOptions.TryGetValue(CustomRoles.Madmate, out var option) && option.GetBool(),
                ISchrodingerCatOwner.TeamType.Crew => false,
                _ => CanKillNeutrals.GetValue() == 0 || (SchrodingerCatKillTargetOptions.TryGetValue(schrodingerCat.Team, out var option) && option.GetBool()),
            };
        }

        if (player.IsLovers() && CanKillLovers.GetBool()) return true;

        if (cRole == CustomRoles.Jackaldoll) return CanKillNeutrals.GetValue() == 0 || (KillTargetOptions.TryGetValue(CustomRoles.Jackal, out var option) && option.GetBool()) || (KillTargetOptions.TryGetValue(CustomRoles.JackalMafia, out var op) && op.GetBool());
        if (cRole == CustomRoles.SKMadmate) return KillTargetOptions.TryGetValue(CustomRoles.Madmate, out var option) && option.GetBool();
        if (player.Is(CustomRoles.Amanojaku)) return CanKillNeutrals.GetValue() == 0;

        return cRole.GetCustomRoleTypes() switch
        {
            CustomRoleTypes.Impostor => cRole is not CustomRoles.Tairou,
            CustomRoleTypes.Madmate => KillTargetOptions.TryGetValue(CustomRoles.Madmate, out var option) && option.GetBool(),
            CustomRoleTypes.Neutral => CanKillNeutrals.GetValue() == 0 || (KillTargetOptions.TryGetValue(cRole, out var option) && option.GetBool()),
            CustomRoleTypes.Crewmate => cRole is CustomRoles.WolfBoy,
            _ => false,
        };
    }
    public bool OverrideKillButton(out string text)
    {
        text = "Sheriff_Kill";
        return true;
    }
    bool achievementNotified;
    public override void OnFixedUpdate(PC player)
    {
        if (achievementNotified) return;
        if (Player.IsAlive() && PlayerCatch.AllAlivePlayersCount == 2)
        {
            achievementNotified = true;
            Achievements.RpcCompleteAchievement(Player.PlayerId, 1, achievement);
        }
    }


    public static Achievement achievement;
    [Attributes.DelayPluginModuleInitializer]
    public static void Load()
    {
        achievement = new Achievement(RoleInfo, 0, 0, 0, Difficulty.Silver);
    }
    // ===================================================================================================================================================================================================================== //
}
