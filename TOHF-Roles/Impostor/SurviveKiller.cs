// 考案: みつやさん
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using AmongUs.GameOptions;
using HarmonyLib;
using Hazel;
using InnerNet;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using TownOfHost.Roles.Crewmate;
using TownOfHost.Roles.Neutral;
using UnityEngine;
using static TownOfHost.Roles.Core.RoleBase;
using static TownOfHost.Roles.Impostor.SurviveKillerNormal;
using static TownOfHost.Roles.Impostor.SurviveKillerState;
using static TownOfHost.UtilsF;

namespace TownOfHost.Roles.Impostor;

/// コードの長さがエイリアン並み
// ⚠注意⚠
// メアーモードは通常メアーと違い、停電が入るとキルクリセットが入ります

// 追加したいの:
// カーサー

// 能力が使えないバグ?
// 修正済みリスト:
// メアー
// 爆弾魔
public sealed class SurviveKillerNormal : RoleBase, IPet, IUsePhantomButton, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(SurviveKillerNormal),
            player => new SurviveKillerNormal(player),
            CustomRoles.SurviveKillerNormal,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            10005200,
            SetupOptionItem,
            "skn",
            OptionSort: (1, 200),
            isTohfRole: true,
            Desc: () => GetDesc(),
            SpritSettings: true,
            useRoleHelpButton: true
        );

    public SurviveKillerNormal(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        select = ReleaseRoles.Mole;
        // 有効なスロットが1つも無い場合に無限ループしないよう、列挙数分だけ試す
        int slotTries = (int)RELEASEROLES_LAST_VALUE - (int)ReleaseRoles.Mole + 1;
        while (slotTries-- > 0)
        {
            if (RoleSlots[(int)select].Item1.GetBool() == true) break;
            select++;
            if ((int)select == ((int)RELEASEROLES_LAST_VALUE) + 1) select = ReleaseRoles.Mole;
        }
        point = GetState(Player)?.point ?? 0;
        if (GetState(Player) == null)
            AddState(Player);

    }

    private static string GetDesc()
    {
        string str = "";
        str = string.Format("SurviveKillerNormalDesc".GetString(), KillPoint.GetFloat(), VentPoint.GetFloat(), SabotagePoint.GetFloat(), ExileNotImpostorPoint.GetFloat());
        return str;
    }

    public static string GetSlot()
    {
        StringBuilder slot = new();
        foreach (var role in EnumHelper.GetAllValues<ReleaseRoles>())
        {
            if (!RoleSlots[(int)role].Item1.GetBool()) continue;
            slot.AppendLine(string.Format("SurviveKillerNormalSlot".GetString(), role.GetStringV2(), RoleSlots[(int)role].Item2.GetFloat()));
        }
        return slot.ToString();
    }

    enum Opts
    {
        SabotagePoint,
        VentPoint,
        KillPoint,
        ExileNotImpostorPoint,
        IncludeMadmateInImpostorTeam,
        ReleaseRolePoint,
        // メアー
        MareKillCooldownInLightsOut,
        MareAddSpeedInLightsOut,
        MareCanSeeNameColor,
        MareDarkKilldistance,
        // イレイサー
        EraserDelTimingAfterMeeting,
        EraserCanDelCrewmate,
        EraserCanDelSheriffRole,
        EraserCanDelMadmate,
        EraserCanDelNeutral,
        // カリスマスター
        CharismaStarGatherCooldown,
        CharismaStarGatherMaxCount,
        CharismaStarNotGatherPlayerKill,
        CharismaStarCanAllPlayerGather,
        // 大狼
        TairoDeathReason,
        TairouNotify,
        // 爆弾魔
        BomberKillDelay,
        blastrange,
        BomberExplosion,
        // シリアルキラー
        SerialKillerLimit,
        SerialKillerStartsWithTimeLimit,
        // ステルス
        StealthExcludeImpostors,
        StealthDarkenDuration,
        StealthAddDarkenRoom,
        StateAddRoomMax,
        // イビルテラー
        EvilTellerTellTime,
        EvilTellerDistance,
        EvilTellertellrole,
        EvilTellerCanTellCount,
        // バウンティハンター
        BountyTargetChangeTime,
        BountySuccessKillCooldown,
        BountyFailureKillCooldown,
        BountyShowTargetArrow,
        // スカベンジャー
        ScavengerCool,
        // アンチレポーター
        AntiReporterMaximum,
        AntiReporterResetMeeting,
        AntiReporterResetse
    }

    public enum ReleaseRoles
    {
        // MoleとMareってなんか似てる(?)
        Mole, // モグラ
        Mare, // メアー
        Eraser, // イレイサー
        CharismaStar, // カリスマスター(TownOfHost-Yより)
        Tairou, // 大狼
        Bomber, // 爆弾魔
        SerialKiller, // シリアルキラー
        Stealth, // ステルス
        EvilTeller, // イビルテラー
        BountyHunter, // バウンティハンター
        Scavenger, // スカベンジャー
        AntiReporter, // アンチレポーター
    }

    public enum SurviveKillerRpcTypes
    {
        ActivatedRole,
        SyncPoint,
        SyncPointWhenEnterVent,

        SyncBomberCount = 5,
        SyncStealthDarken,
        SyncBountyTargetId,
        SyncAntiReporterCount,
    }

    static OptionItem
        Cooldown,
        SabotagePoint,
        VentPoint,
        KillPoint,
        ExileNotImpostorPoint,
        IncludeMadmateInImpostorTeam
        ;

    // メアー
    public static OptionItem
        KillCooldownInLightsOut,
        SpeedInLightsOut,
        CanSeeNameColor,
        DarkKilldis
        ;

    // イレイサー
    public static OptionItem
        DelCD,
        EraserMax,
        DeltimingAfterMeeting,
        CanDelCrew,
        CanDelSheriff,
        CanDelMad,
        CanDelNeutral
        ;

    // カリスマスター
    public static OptionItem
        GatherCooldown,
        GatherMax,
        NotGatherPlayerKill,
        CanAllPlayerGather
        ;

    // 大狼
    public static OptionItem
        TairoDeathReason,
        TairoNotify
        ;

    // 爆弾魔
    public static OptionItem
        BomberKillDelay,
        Blastrange,
        BomberExplosion,
        BomberCooldown
        ;

    // シリアルキラー
    public static OptionItem
        //SerialKillCD,
        SerialTimeLimit,
        StartsWithTimeLimit
        ;

    // ステルス
    public static OptionItem
        ExcludeImpostors,
        DarkenDuration,
        AddDarkenRoom,
        StealthMax,
        StealthCooldown
        ;

    // イビルテラー
    public static OptionItem
        EvilTellerCooldown,
        EvilTellerTellTime,
        EvilTellerDistance,
        EvilTellerTellRoleTeam,
        EvilTellerTellRole,
        EvilTellerSetKillcooldown,
        EvilTellerMax
        ;

    // バウンティハンター
    public static OptionItem
        TargetChangeTime,
        SuccessKillCooldown,
        FailureKillCooldown,
        ShowTargetArrow
        ;

    // スカベンジャー
    public static OptionItem
        ScavengeCooldown,
        ScavengeKillMaximumCounts;
    // アンチレポーター
    public static OptionItem
        AntiReporterColldown,
        AntiReporterMax,
        AntiReporterResetMeeting,
        AntiReporterResetse;

    public static Dictionary<int, (OptionItem, OptionItem, OptionItem)> RoleSlots;

    ReleaseRoles select; // 選んでいる役職
    float point;

    static ReleaseRoles RELEASEROLES_LAST_VALUE =
        EnumHelper.GetAllValues<ReleaseRoles>()
        .OrderByDescending(rr => (int)rr)
        .First();

    private static void SetupOptionItem()
    {
        var offset = 10;
        Cooldown = UtilsF.SkillCdOpt(RoleInfo, (byte)offset++, GeneralOption.Cooldown);
        SabotagePoint = FloatOptionItem.Create(RoleInfo, offset++, Opts.SabotagePoint, new(0f, 20f, 0.1f), 4f, false);
        VentPoint = FloatOptionItem.Create(RoleInfo, offset++, Opts.VentPoint, new(0f, 20f, 0.1f), 0.5f, false);
        KillPoint = FloatOptionItem.Create(RoleInfo, offset++, Opts.KillPoint, new(0f, 20f, 0.1f), 10f, false);
        ExileNotImpostorPoint = FloatOptionItem.Create(RoleInfo, offset++, Opts.ExileNotImpostorPoint, new(0f, 20f, 0.1f), 2f, false);
        IncludeMadmateInImpostorTeam = UtilsF.BoolOpt(RoleInfo, (byte)offset++, Opts.IncludeMadmateInImpostorTeam, false, ExileNotImpostorPoint);

        ObjectOptionitem.Create(RoleInfo, offset++, "Ability Settings", true, "").SetOptionName(() => "Ability Setting");
        RoleSlots = new();
        offset = SetupRoleSlots(offset);
    }

    // RoleSlots[(int)ReleaseRoles.xx]でOptionItem入手
    private static int SetupRoleSlots(int offset)
    {
        var length = 0;
        foreach (var value in EnumHelper.GetAllValues<ReleaseRoles>())
        {
            var slot = BooleanOptionItem.Create(RoleInfo, offset++, string.Format("SurviveKillerSlot%role%"), true, false).SetRoleHelpButton((CustomRoles)Enum.Parse(typeof(CustomRoles), value.ToString()));
            var point = FloatOptionItem.Create(RoleInfo, offset++, Opts.ReleaseRolePoint, new(0f, 100f, 0.1f), 20f, false, slot);
            var DefalutKillCooldown = UtilsF.KillCdOpt(RoleInfo, (byte)offset++, parent: slot);

            Dictionary<string, string> rDict = new()
            {
                { "%role%", value.GetStringV2() }
            };
            var index = length++;
            RoleSlots.Add(index, (slot, point, DefalutKillCooldown));
            RoleSlots[index].Item1.ReplacementDictionary = rDict;
            // メアー
            if (value is ReleaseRoles.Mare)
            {
                var mare = RoleSlots[(int)ReleaseRoles.Mare].Item1;
                KillCooldownInLightsOut = FloatOptionItem.Create(RoleInfo, offset++, Opts.MareKillCooldownInLightsOut, new(0f, 180f, 0.5f), 15f, false, mare)
                    .SetValueFormat(OptionFormat.Seconds);
                SpeedInLightsOut = FloatOptionItem.Create(RoleInfo, offset++, Opts.MareAddSpeedInLightsOut, new(0.0f, 5.0f, 0.2f), 0.0f, false, mare);
                CanSeeNameColor = UtilsF.BoolOpt(RoleInfo, (byte)offset++, Opts.MareCanSeeNameColor, true, mare);
                DarkKilldis = StringOptionItem.Create(RoleInfo, offset++, Opts.MareDarkKilldistance, EnumHelper.GetAllNames<OverrideKilldistance.KillDistance>(), 0, false, mare);
            }
            // イレイサー
            else if (value is ReleaseRoles.Eraser)
            {
                var eraser = RoleSlots[(int)ReleaseRoles.Eraser].Item1;
                DelCD = FloatOptionItem.Create(RoleInfo, offset++, GeneralOption.Cooldown, OptionBaseCoolTime, 20f, false, eraser).SetValueFormat(OptionFormat.Seconds);
                EraserMax = IntegerOptionItem.Create(RoleInfo, offset++, GeneralOption.OptionCount, new(1, 20, 1), 2, false, eraser).SetValueFormat(OptionFormat.Times);
                DeltimingAfterMeeting = UtilsF.BoolOpt(RoleInfo, (byte)offset++, Opts.EraserDelTimingAfterMeeting, true, eraser);
                CanDelCrew = UtilsF.BoolOpt(RoleInfo, (byte)offset++, Opts.EraserCanDelCrewmate, false, eraser);
                CanDelSheriff = UtilsF.BoolOpt(RoleInfo, (byte)offset++, Opts.EraserCanDelSheriffRole, false, CanDelCrew);
                CanDelMad = UtilsF.BoolOpt(RoleInfo, (byte)offset++, Opts.EraserCanDelMadmate, true, eraser);
                CanDelNeutral = UtilsF.BoolOpt(RoleInfo, (byte)offset++, Opts.EraserCanDelNeutral, true, eraser);
            }
            // カリスマスター
            else if (value is ReleaseRoles.CharismaStar)
            {
                var charismastar = RoleSlots[(int)ReleaseRoles.CharismaStar].Item1;
                GatherCooldown = FloatOptionItem.Create(RoleInfo, offset++, Opts.CharismaStarGatherCooldown, new(2.5f, 180f, 2.5f), 30f, false, charismastar).SetValueFormat(OptionFormat.Seconds);
                GatherMax = IntegerOptionItem.Create(RoleInfo, offset++, Opts.CharismaStarGatherMaxCount, new(1, 10, 1), 3, false, charismastar).SetValueFormat(OptionFormat.Pieces);
                NotGatherPlayerKill = UtilsF.BoolOpt(RoleInfo, (byte)offset++, Opts.CharismaStarNotGatherPlayerKill, true, charismastar);
                CanAllPlayerGather = UtilsF.BoolOpt(RoleInfo, (byte)offset++, Opts.CharismaStarCanAllPlayerGather, true, charismastar);
            }
            // 大狼
            else if (value is ReleaseRoles.Tairou)
            {
                var tairou = RoleSlots[(int)ReleaseRoles.Tairou].Item1;
                TairoDeathReason = UtilsF.BoolOpt(RoleInfo, (byte)offset++, Opts.TairoDeathReason, true, tairou);
                TairoNotify = UtilsF.BoolOpt(RoleInfo, (byte)offset++, Opts.TairouNotify, true, tairou);
            }
            // 爆弾魔
            else if (value is ReleaseRoles.Bomber)
            {
                var bomber = RoleSlots[(int)ReleaseRoles.Bomber].Item1;
                BomberKillDelay = FloatOptionItem.Create(RoleInfo, offset++, Opts.BomberKillDelay, new(1f, 1000f, 1f), 10f, false, bomber).SetValueFormat(OptionFormat.Seconds);
                Blastrange = FloatOptionItem.Create(RoleInfo, offset++, Opts.blastrange, new(0.5f, 30f, 0.5f), 1f, false, bomber).SetValueFormat(OptionFormat.Multiplier);
                BomberExplosion = IntegerOptionItem.Create(RoleInfo, offset++, Opts.BomberExplosion, new(1, 99, 1), 2, false, bomber);
                BomberCooldown = FloatOptionItem.Create(RoleInfo, offset++, GeneralOption.Cooldown, new(0f, 999f, 0.5f), 15f, false, bomber).SetValueFormat(OptionFormat.Seconds);
            }
            // シリアルキラー
            else if (value is ReleaseRoles.SerialKiller)
            {
                var serial = RoleSlots[(int)ReleaseRoles.SerialKiller].Item1;
                //SerialKillCD = FloatOptionItem.Create(RoleInfo, offset++, GeneralOption.KillCooldown, new(0f, 180f, 0.5f), 20f, false, serial).SetValueFormat(OptionFormat.Seconds);
                SerialTimeLimit = FloatOptionItem.Create(RoleInfo, offset++, Opts.SerialKillerLimit, new(5f, 900f, 1f), 60f, false, serial).SetValueFormat(OptionFormat.Seconds);
                StartsWithTimeLimit = UtilsF.BoolOpt(RoleInfo, (byte)offset++, Opts.SerialKillerStartsWithTimeLimit, false, serial);
            }
            // ステルス
            else if (value is ReleaseRoles.Stealth)
            {
                var stealth = RoleSlots[(int)ReleaseRoles.Stealth].Item1;
                ExcludeImpostors = UtilsF.BoolOpt(RoleInfo, (byte)offset++, Opts.StealthExcludeImpostors, true, stealth);
                DarkenDuration = FloatOptionItem.Create(RoleInfo, (byte)offset++, Opts.StealthDarkenDuration, new(0.5f, 30f, 0.5f), 1f, false, stealth).SetValueFormat(OptionFormat.Seconds);
                AddDarkenRoom = UtilsF.BoolOpt(RoleInfo, (byte)offset++, Opts.StealthAddDarkenRoom, true, stealth);
                StealthMax = IntegerOptionItem.Create(RoleInfo, offset++, Opts.StateAddRoomMax, (1, 20, 1), 1, false, AddDarkenRoom);
                StealthCooldown = FloatOptionItem.Create(RoleInfo, (byte)offset++, GeneralOption.Cooldown, (0, 180, 0.5f), 25f, false, AddDarkenRoom).SetValueFormat(OptionFormat.Seconds);
            }
            // イビルテラー
            else if (value is ReleaseRoles.EvilTeller)
            {
                var evilteller = RoleSlots[(int)ReleaseRoles.EvilTeller].Item1;
                EvilTellerCooldown = FloatOptionItem.Create(RoleInfo, offset++, GeneralOption.Cooldown, OptionBaseCoolTime, 30f, false, evilteller).SetValueFormat(OptionFormat.Seconds);
                EvilTellerMax = IntegerOptionItem.Create(RoleInfo, offset++, Opts.EvilTellerCanTellCount, new(1, 99, 1), 3, false, evilteller);
                EvilTellerTellTime = FloatOptionItem.Create(RoleInfo, offset++, Opts.EvilTellerTellTime, new(0, 100, 0.5f), 5, false, evilteller).SetValueFormat(OptionFormat.Seconds);
                EvilTellerDistance = FloatOptionItem.Create(RoleInfo, offset++, Opts.EvilTellerDistance, new(1f, 30f, 0.25f), 1.75f, false, evilteller);
                EvilTellerTellRoleTeam = BooleanOptionItem.Create(RoleInfo, offset++, "TellRole", false, false, evilteller);
                EvilTellerTellRole = BooleanOptionItem.Create(RoleInfo, offset++, Opts.EvilTellertellrole, false, false, evilteller);
                EvilTellerSetKillcooldown = BooleanOptionItem.Create(RoleInfo, offset++, "OptionSetKillcooldown", false, false, evilteller);
            }
            // バウンティハンター
            else if (value is ReleaseRoles.BountyHunter)
            {
                var bounty = RoleSlots[(int)ReleaseRoles.BountyHunter].Item1;
                TargetChangeTime = FloatOptionItem.Create(RoleInfo, offset++, Opts.BountyTargetChangeTime, new(5f, 900f, 1f), 60f, false, bounty).SetValueFormat(OptionFormat.Seconds);
                SuccessKillCooldown = FloatOptionItem.Create(RoleInfo, offset++, Opts.BountySuccessKillCooldown, new(0f, 180f, 0.5f), 2.5f, false, bounty).SetValueFormat(OptionFormat.Seconds);
                FailureKillCooldown = FloatOptionItem.Create(RoleInfo, offset++, Opts.BountyFailureKillCooldown, new(0f, 180f, 0.5f), 50f, false, bounty).SetValueFormat(OptionFormat.Seconds);
                ShowTargetArrow = BooleanOptionItem.Create(RoleInfo, offset++, Opts.BountyShowTargetArrow, false, false, bounty);
            }
            // スカベンジャー
            else if (value is ReleaseRoles.Scavenger)
            {
                var scavenger = RoleSlots[(int)ReleaseRoles.Scavenger].Item1;
                ScavengeCooldown = SkillCdOpt(RoleInfo, (byte)offset++, Opts.ScavengerCool, 35, scavenger);
                ScavengeKillMaximumCounts = SkillMaximumCountsOpt_Game(RoleInfo, (byte)offset++, parent: scavenger);
            }
            // アンチレポーター
            else if (value is ReleaseRoles.AntiReporter)
            {
                var antireporter = RoleSlots[(int)ReleaseRoles.AntiReporter].Item1;
                AntiReporterColldown = FloatOptionItem.Create(RoleInfo, offset++, GeneralOption.Cooldown, new(1f, 1000f, 1f), 20f, false, parent: antireporter).SetValueFormat(OptionFormat.Seconds);
                AntiReporterMax = IntegerOptionItem.Create(RoleInfo, offset++, Opts.AntiReporterMaximum, new(1, 1000, 1), 3, false, parent: antireporter)
                    .SetValueFormat(OptionFormat.Times);
                AntiReporterResetMeeting = BooleanOptionItem.Create(RoleInfo, offset++, Opts.AntiReporterResetMeeting, true, false, parent: antireporter);
                AntiReporterResetse = IntegerOptionItem.Create(RoleInfo, offset++, Opts.AntiReporterResetse, new(0, 999, 1), 20, false, parent: antireporter)
                    .SetValueFormat(OptionFormat.Seconds).SetZeroNotation(OptionZeroNotation.Infinity);
            }
        }
        return offset;
    }

    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.PhantomCooldown = Cooldown.GetFloat();
    }

    // ------ ポイント ------
    public override bool OnInvokeSabotage(SystemTypes systemType)
    {
        point += SabotagePoint.GetFloat();
        GetState(Player.PlayerId).point = point;
        SurviveKillerSendRPC(SurviveKillerRpcTypes.SyncPoint, null, new float[] { point });
        return true;
    }
    public override bool OnEnterVent(PlayerPhysics physics, int ventId)
    {
        point += VentPoint.GetFloat();
        GetState(Player.PlayerId).point = point;
        SurviveKillerSendRPC(SurviveKillerRpcTypes.SyncPoint, null, new float[] { point });
        UtilsNotifyRoles.NotifyRoles();
        return true;
    }
    public override void OnExileWrapUp(NetworkedPlayerInfo exiled, ref bool DecidedWinner)
    {
        var exiledPc = exiled?.GetPlayerControl();
        if (exiledPc == null)
        {
            UtilsNotifyRoles.NotifyRoles();
            return;
        }
        var role = exiledPc.GetCustomRole();
        if (!(role.IsImpostor() || (IncludeMadmateInImpostorTeam.GetBool() && role.IsMadmate())))
        {
            point += ExileNotImpostorPoint.GetFloat();
            GetState(Player.PlayerId).point = point;
            SurviveKillerSendRPC(SurviveKillerRpcTypes.SyncPoint, null, new float[] { point });
        }
        UtilsNotifyRoles.NotifyRoles();
    }
    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        point += KillPoint.GetFloat();
        GetState(Player.PlayerId).point = point;
        SurviveKillerSendRPC(SurviveKillerRpcTypes.SyncPoint, null, new float[] { point });
    }

    public void OnPetButton(PlayerControl pc)
    {
        // 有効なスロットが1つも無い場合に無限ループしないよう、列挙数分だけ試す
        int slotTries = (int)RELEASEROLES_LAST_VALUE - (int)ReleaseRoles.Mole + 1;
        while (slotTries-- > 0)
        {
            select++;
            if ((int)select == ((int)RELEASEROLES_LAST_VALUE) + 1) select = ReleaseRoles.Mole;
            // 無理やり()
            if (RoleSlots[(int)select].Item1.GetBool() == true) break;
        }
        UtilsNotifyRoles.NotifyRoles();
    }

    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        var state = GetState(Player.PlayerId);
        if (RoleSlots[(int)select].Item2.GetInt() - point > 0)
        {
            ResetCooldown = false;
            AdjustKillCooldown = false;
            return;
        }
        LogInfo($"{select}の能力を解放するよ!!");
        point -= RoleSlots[(int)select].Item2.GetInt();
        state.point = point;
        SurviveKillerSendRPC(SurviveKillerRpcTypes.SyncPoint, null, new float[] { point });
        state.role = select;
        UtilsGameLog.AddGameLog("SurviveKiller", string.Format("SurviveKillerActivatedLog".GetString(), select.GetStringV2(), Utils.GetPlayerColor(Player)));

        Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[(int)select]);
        achievements[80].states++;
        achievements[81].states++;
        achievements[82].states++;
        if (achievements[80].states >= achievements[80].step) Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[80]);
        if (achievements[81].states >= achievements[81].step) Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[81]);
        if (achievements[82].states >= achievements[82].step) Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[82]);


        SurviveKillerSendRPC(SurviveKillerRpcTypes.ActivatedRole, [(int)select], new float[] { point });
        ActivatedRole(Player);
    }

    // Class破棄されても大丈夫なようにstatic
    private static void ActivatedRole(PlayerControl pc)
    {
        _ = new LateTask(() =>
        {
            pc.RpcSetCustomRole(CustomRoles.SurviveKillerActivated);
        }, 1f + Main.LagTime, "SurviveKillerNormal_ActivatedRole");
    }

    public override string GetLowerText(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
    {
        if (isForMeeting) return "";
        var state = GetState(Player);
        seen ??= seer;
        if (!Is(seen)) return "";
        return string.Format("SurviveKillerSelectRole".GetString(), select.GetStringV2(), (RoleSlots[(int)select].Item2.GetInt() - point <= 0 ? "0" : RoleSlots[(int)select].Item2.GetFloat() - point)) + ("\n" + "<size=60%>" + $"SurviveKiller_{select}Desc".GetString() + "</size>");
    }

    public override string GetProgressText(bool comms = false, bool GameLog = false)
    {
        var state = GetState(Player.PlayerId);
        return $"<color=#{(RoleSlots[(int)select].Item2.GetInt() - point <= 0 ? "8cffff" : "758593")}>({state.point}p)</color>";
    }


    public override string GetAbilityButtonText() => "SurviveKillerAbilitytext".GetString();
    public bool GetPetButtonText(ref string text)
    {
        text = "SurviveKillerPettext".GetString();
        return true;
    }

    #region RPC
    public void SurviveKillerSendRPC(SurviveKillerRpcTypes type, int[] ints = null, float[] floats = null)
    {
        LogInfo($"RPCを送るよ!! type: {type} ints: {ints} floats: {floats}");
        using var sender = CreateSender();
        sender.Writer.Write(Player.PlayerId);
        sender.Writer.Write((byte)type);
        if (ints != null)
        {
            foreach (var val in ints)
            {
                sender.Writer.Write(val);
            }
        }
        if (floats != null)
        {
            foreach (var val in floats)
            {
                sender.Writer.Write(val);
            }
        }
    }
    public override void ReceiveRPC(MessageReader reader)
    {
        var id = reader.ReadByte();
        var type = reader.ReadByte();

        // 役職の奴は処理しない
        //if (type >= (byte)SurviveKillerRpcTypes.SyncBomberCount) return;

        switch ((SurviveKillerRpcTypes)type)
        {
            case SurviveKillerRpcTypes.ActivatedRole:
                int roleInt;
                float recvPoint;
                try
                {
                    roleInt = reader.ReadInt32();
                    recvPoint = reader.ReadSingle();
                }
                catch (Exception ex)
                {
                    LogError($"ReceiveRPCで例外が!! {ex.Message}");
                    return;
                }
                var state = GetState(id);
                state.role = (ReleaseRoles)roleInt;
                id.GetPlayerControl().RpcSetCustomRole(CustomRoles.SurviveKillerActivated);
                break;

            case SurviveKillerRpcTypes.SyncPoint:
                var point = reader.ReadSingle();
                var state2 = GetState(id);
                state2.point = point;
                break;
        }
    }

    public static void ReceiveSurviveKillerSyncRpc(MessageReader reader)
    {
        var player = reader.ReadNetObject<PlayerControl>();
        var point = reader.ReadPackedInt32();
    }
    #endregion

    public static Dictionary<int, Achievement> achievements = new();
    [Attributes.DelayPluginModuleInitializer]
    public static void Load()
    {
        foreach (var role in EnumHelper.GetAllValues<ReleaseRoles>())
        {
            var a = new Achievement(RoleInfo, (int)role, 0, 0, Difficulty.Bronze);
            achievements.Add((int)role, a);
        }
        var a1 = new Achievement(RoleInfo, 80, 3, 0, Difficulty.Bronze);
        var a2 = new Achievement(RoleInfo, 81, 15, 0, Difficulty.Silver);
        var a3 = new Achievement(RoleInfo, 82, 30, 0, Difficulty.Gold);
        achievements.Add(80, a1);
        achievements.Add(81, a2);
        achievements.Add(82, a3);
    }
}

public static class Abilities
{
    public sealed class Mole : AbilityBase
    {
        int ventcount;
        public Mole(SurviveKillerActivated role) : base(role)
        {

        }

        public override bool CanVentMoving(PlayerPhysics physics, int ventId) => false;
        public override bool OnEnterVent(PlayerPhysics physics, int ventId)
        {
            ventcount++;
            _ = new LateTask(() =>
            {
                if (ventcount > 1)
                {
                    ventcount--;
                    return;//2つ以上溜まっている場合は処理無し。
                }
                ventcount--;
                //簡単の方がええやろ(拗)
                int chance = IRandom.Instance.Next(0, ShipStatus.Instance.AllVents.Count);
                Player.RpcSnapToForced((Vector2)ShipStatus.Instance.AllVents[chance].transform.position + SharedVector.ventExitOffset);
                if (Patches.ISystemType.VentilationSystemUpdateSystemPatch.NowVentId.ContainsKey(Player.PlayerId))
                {
                    Patches.ISystemType.VentilationSystemUpdateSystemPatch.NowVentId[Player.PlayerId] = (byte)ShipStatus.Instance.AllVents[chance].Id;
                }
            }, 0.7f, $"TP-{ventcount}", null);
            return true;
        }
        public bool OverrideImpVentButton(out string text)
        {
            text = "Mole_Vent";
            return true;
        }
    }
    public sealed class Mare : AbilityBase
    {
        private bool isElecActive;
        public Mare(SurviveKillerActivated role) : base(role)
        {

        }

        public override void Init()
        {
            isElecActive = false;
        }

        public override bool OnCheckMurderAsKiller(ref MurderInfo info)
        {
            if (!isElecActive)
            {
                info.DoKill = false;
                LogInfo("停電中じゃないからキルできないよ！");
            }

            return true;
        }

        public override float CalculateKillCooldown()
        {
            return isElecActive
                ? KillCooldownInLightsOut.GetFloat()
                : RoleSlots[(int)ReleaseRoles.Mare].Item3.GetFloat();
        }

        public override void OnFixedUpdate(PC player)
        {
            if (!GameStates.IsInTask)
                return;

            var active = Utils.IsActive(SystemTypes.Electrical);

            if (!isElecActive && active)
            {
                Player.RpcEventAttachSpeed(SpeedInLightsOut.GetFloat());
                Player.ResetKillCooldown();
                LogInfo("停電が鳴ったぞ!!");
            }
            else if (isElecActive && !active)
            {
                Player.RpcEventDetachSpeed(SpeedInLightsOut.GetFloat());
                LogInfo("停電が直ったぞ!!");
            }

            isElecActive = active;
        }

        public override string GetLowerText(PC seer, PC seen = null, bool isForMeeting = false, bool isForHud = false)
        {
            return string.Format(
                "SurviveKiller_MareLower".GetString(),
                KillCooldownInLightsOut.GetFloat(),
                SpeedInLightsOut.GetFloat(),
                DarkKilldis.GetValue().GetStringV2());
        }

        public override bool KnowTargetRoleColor(bool isMeeting)
            => isElecActive && !isMeeting;

        public override void ApplyGameOptions(IGameOptions opt)
        {
            AURoleOptions.KillDistance = isElecActive
                ? DarkKilldis.GetInt()
                : Main.NormalOptions.KillDistance;
        }
    }
    public sealed class Eraser : AbilityBase
    {
        private List<(byte, bool?)> eraseTargets;
        private byte eraserCount;

        public Eraser(SurviveKillerActivated role) : base(role)
        {

        }

        public override void Init()
        {
            eraserCount = 0;
            eraseTargets = new();
        }

        public override string GetAbilityButtonText()
            => "EraserAbility".GetString();

        public override void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
        {
            var target = Player.GetKillTarget(true);

            if (eraserCount >= EraserMax.GetInt()
                || target == null
                || eraseTargets.Contains((target.PlayerId, true)))
            {
                ResetCooldown = false;
                AdjustKillCooldown = false;
                return;
            }

            LogInfo($"{target.GetRealName()}の役職を消します");

            eraseTargets.Add((target.PlayerId, null));
            eraseTargets.Add((target.PlayerId, true));

            eraserCount++;

            _ = new LateTask(() =>
                Player.SetKillCooldown(target: target),
                Main.LagTime,
                "SK_Eraser");

            if (!DeltimingAfterMeeting.GetBool())
                Erase();
        }

        public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
        {
            seen ??= seer;

            if (eraseTargets.Contains((seen.PlayerId, false)))
                return "<color=#ff1919>□</color>";

            if (Player.IsAlive() && eraseTargets.Contains((seen.PlayerId, null)))
                return "<color=#ff1919>■</color>";

            return "";
        }

        public override void ApplyGameOptions(IGameOptions opt)
        {
            AURoleOptions.PhantomCooldown = DelCD.GetFloat();
        }

        public override float Destroy()
        {
            if (DeltimingAfterMeeting.GetBool())
                Erase();

            return 0.4f;
        }

        private void Erase()
        {
            if (!Player.IsAlive())
                return;

            foreach (var pl in PlayerCatch.AllPlayerControls.Where(x => eraseTargets.Contains((x.PlayerId, true))))
            {
                var roleType = pl.GetCustomRole();
                var type = roleType.GetRoleInfo().CustomRoleType;

                switch (type)
                {
                    case CustomRoleTypes.Impostor:
                        continue;

                    case CustomRoleTypes.Crewmate:
                        if (!CanDelCrew.GetBool())
                            break;

                        if (roleType.IsSheriffRole() && !CanDelSheriff.GetBool())
                            break;

                        Delete(pl);
                        break;

                    case CustomRoleTypes.Madmate:
                        if (CanDelMad.GetBool())
                            Delete(pl);
                        break;

                    case CustomRoleTypes.Neutral:
                        if (CanDelNeutral.GetBool())
                            Delete(pl);
                        break;
                }

                eraseTargets.Add((pl.PlayerId, false));
            }

            eraseTargets = eraseTargets
                .Where(x => x.Item2 != true)
                .ToList();
        }

        private void Delete(PlayerControl pc)
        {
            LogInfo($"{pc.GetRealName()}の役職消す");

            pc.RpcSetCustomRole(
                SuddenDeathMode.NowSuddenDeathMode
                    ? CustomRoles.Impostor
                    : CustomRoles.Crewmate,
                true,
                null);
        }
    }
    public sealed class CharismaStar : AbilityBase
    {
        private HashSet<byte> gatherChoosePlayers;
        private byte charismastarCount;
        private float gatherCooldown;

        public CharismaStar(SurviveKillerActivated role) : base(role)
        {

        }

        public override void Init()
        {
            gatherCooldown = Math.Max(
                GatherCooldown.GetFloat(),
                Main.NormalOptions.KillCooldown);
        }

        public override void Add()
        {
            charismastarCount = 0;
            gatherChoosePlayers = new();
        }

        public override string GetAbilityButtonText()
            => "CharismaStarGatherButtonText".GetString();

        public override bool CheckAction()
            => charismastarCount < GatherMax.GetInt();

        public override bool SingleAction(PlayerControl killer, PlayerControl target)
        {
            if (gatherChoosePlayers.Add(target.PlayerId))
            {
                charismastarCount++;
                UtilsNotifyRoles.NotifyRoles();
            }

            return false;
        }
        public override bool DoubleAction(PlayerControl killer, PlayerControl target)
        {
            Player.RpcResetAbilityCooldown();
            if (Player == PC.LocalPlayer)
            {
                _ = new LateTask(() =>
                {
                    Player.SetKillCooldown(Main.NormalOptions.KillCooldown);
                }, 0.2f, "SK_CharismaStar_HostSetKillCooldown");
            }

            return true;
        }
    }
    public sealed class Tairou : AbilityBase
    {
        public bool IsTairouMode { get; private set; }

        private bool deathReason;
        private bool notify;

        public Tairou(SurviveKillerActivated role) : base(role)
        {

        }

        public override void Init()
        {
            IsTairouMode = true;
            deathReason = TairoDeathReason.GetBool();
            notify = TairoNotify.GetBool();
        }

        public override float Destroy()
        {
            IsTairouMode = false;
            return 0f;
        }

        public override string MeetingAddMessage()
        {
            if (AddOns.Common.Amnesia.CheckAbilityreturn(Player))
                return "";

            if (!Player.IsAlive() || !notify)
                return "";

            string title = $"<size=90%><color=#ff0000>{GetString("Message.TairouTitle")}</color></size>";

            return $"{title}\n<size=70%>{GetString("Message.TairouAlive")}</size>\n";
        }

        public override CustomRoles TellResults(PlayerControl player)
        {
            return IsTairouMode
                ? CustomRoles.Crewmate
                : CustomRoles.SurviveKillerNormal;
        }

        public override bool CheckSheriffKill(PlayerControl target)
        {
            return target == Player && IsTairouMode;
        }
    }
    public sealed class Bomber : AbilityBase
    {
        private Dictionary<byte, float> explosionPlayers;
        private int bomberCount;

        public Bomber(SurviveKillerActivated role) : base(role)
        {

        }

        public override void Init()
        {
            explosionPlayers = new(14);
            bomberCount = BomberExplosion.GetInt();
        }

        public override string GetAbilityButtonText()
            => "BomberAbilitytext".GetString();

        public override void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
        {
            if (bomberCount <= 0)
                return;

            var target = Player.GetKillTarget(true);

            if (target == null)
                return;

            if (explosionPlayers.ContainsKey(target.PlayerId))
            {
                LogInfo($"{target.GetRealName()}:既に爆弾を持っています");
                return;
            }

            AdjustKillCooldown = false;

            if (!explosionPlayers.TryAdd(target.PlayerId, 0f))
            {
                LogWarn($"{target.GetRealName()} : Dict追加失敗");
                return;
            }

            bomberCount--;

            SendRPC(
                SurviveKillerRpcTypes.SyncBomberCount,
                new[] { bomberCount });

            Player.RpcResetAbilityCooldown(true);
            Player.SetKillCooldown(target: target);

            UtilsNotifyRoles.NotifyRoles(SpecifySeer: Player);
        }

        public override void OnFixedUpdate(PlayerControl player)
        {
            if (!AmongUsClient.Instance.AmHost)
                return;

            if (!Player.IsAlive())
                return;

            foreach (var (id, timer) in explosionPlayers.ToArray())
            {
                if (timer >= BomberKillDelay.GetFloat())
                {
                    Explode(id);
                    explosionPlayers.Remove(id);
                }
                else
                {
                    explosionPlayers[id] += Time.fixedDeltaTime;
                }
            }
        }

        private void Explode(byte playerId)
        {
            var target = playerId.GetPlayerControl();

            if (target == null)
            {
                LogInfo($"爆弾対象 playerId={playerId} は切断済みのため爆発をスキップ");
                return;
            }

            LogInfo($"{target.GetRealName()}の爆弾が爆発");

            foreach (var pc in PlayerCatch.AllAlivePlayerControls)
            {
                if (!target.Is(pc))
                {
                    if (target.GetDis(pc) > Blastrange.GetFloat())
                        continue;
                }

                if (CustomRoleManager.OnCheckMurder(Player, pc, pc, pc, true, true, 1))
                {
                    PlayerState.GetByPlayerId(pc.PlayerId).DeathReason =
                        CustomDeathReason.Bombed;

                    RPC.PlaySoundRPC(
                        Player.PlayerId,
                        Sounds.KillSound);
                }
            }
        }

        public override void OnReportDeadBody(PlayerControl pc, NetworkedPlayerInfo info)
        {
            explosionPlayers.Clear();
        }

        public override string GetLowerText(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
        {
            return "SurviveKiller_BomberLower".GetString();
        }

        public override void ReceiveRPC(MessageReader reader)
        {
            bomberCount = reader.ReadInt32();
        }
    }

    public class SerialKiller : AbilityBase
    {
        bool enabledTimer;
        float suicideTimer;

        public SerialKiller(SurviveKillerActivated role) : base(role)
        {

        }

        public override void Init()
        {
            enabledTimer = StartsWithTimeLimit.GetBool();
            suicideTimer = enabledTimer
                ? SerialTimeLimit.GetFloat()
                : float.MaxValue;
        }

        public override bool OnCheckMurderAsKiller(ref MurderInfo info)
        {
            enabledTimer = true;
            suicideTimer = 0f;
            return true;
        }

        public override void OnFixedUpdate(PlayerControl player)
        {
            if (!AmongUsClient.Instance.AmHost) return;
            if (!enabledTimer) return;

            suicideTimer += Time.fixedDeltaTime;

            if (suicideTimer >= SerialTimeLimit.GetFloat())
            {
                player.Suicide(player, CustomDeathReason.Suicide);
                LogInfo($"{player.GetRealName()}がTimeLimitで自爆");
            }
        }

        public override void ApplyGameOptions(IGameOptions opt)
        {
            AURoleOptions.PhantomCooldown = suicideTimer;
        }
    }

    public class Stealth : AbilityBase
    {
        private float darkenTimer;
        private PlayerControl[] darkenedPlayers;
        private SystemTypes? darkenedRoom = null;
        private readonly List<SystemTypes> adddarkenroom = new();

        public Stealth(SurviveKillerActivated role) : base(role)
        {

        }

        public override void Init()
        {
            darkenTimer = DarkenDuration.GetFloat();
            darkenedPlayers = null;
            adddarkenroom.Clear();
            darkenedRoom = null;
        }

        public override bool OnCheckMurderAsKiller(ref MurderInfo info)
        {
            if (!(info.CanKill && info.DoKill))
                return true;
            if (info.IsSuicide || info.IsAccident || info.IsFakeSuicide)
                return true;

            var player = info.AttemptKiller;
            var target = info.AttemptTarget;

            LogInfo($"{target.GetShipRoomName()}にいるプレイヤーを暗転させます");

            var add = StealthAddDarkRoom(player);
            var darken = StealthFindPlayersInSameRoom(player, target, add);

            if (darken == null)
                return true;

            if (ExcludeImpostors.GetBool())
                darken = darken.Where(x => !x.Is(CustomRoleTypes.Impostor));

            darkenedPlayers = darken.ToArray();

            foreach (var pc in darkenedPlayers)
            {
                PlayerState.GetByPlayerId(pc.PlayerId).IsBlackOut = true;
                pc.MarkDirtySettings();
            }

            return true;
        }

        public override void OnFixedUpdate(PlayerControl player)
        {
            if (!AmongUsClient.Instance.AmHost)
                return;

            if (darkenedPlayers == null)
                return;

            darkenTimer -= Time.fixedDeltaTime;

            if (darkenTimer > 0)
                return;

            foreach (var pc in darkenedPlayers)
            {
                PlayerState.GetByPlayerId(pc.PlayerId).IsBlackOut = false;
                pc.MarkDirtySettings();
            }

            darkenedPlayers = null;
            darkenTimer = DarkenDuration.GetFloat();

            SendRPC(SurviveKillerRpcTypes.SyncStealthDarken, [255]);
            UtilsNotifyRoles.NotifyRoles(SpecifySeer: player);
        }

        public override void OnReportDeadBody(PlayerControl _, NetworkedPlayerInfo __)
        {
            if (darkenedPlayers == null)
                return;

            foreach (var pc in darkenedPlayers)
            {
                PlayerState.GetByPlayerId(pc.PlayerId).IsBlackOut = false;
                pc.MarkDirtySettings();
            }

            darkenedPlayers = null;
            darkenTimer = DarkenDuration.GetFloat();

            SendRPC(SurviveKillerRpcTypes.SyncStealthDarken, [255]);
        }

        public override string GetLowerText(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
            => AddDarkenRoom.GetBool()
                ? "SurviveKiller_StealthLower".GetString()
                : "";

        public override string GetSuffix(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
        {
            if (isForMeeting || !darkenedRoom.HasValue)
                return "";

            var rooms = "";
            adddarkenroom.Do(room =>
                rooms += "," + DestroyableSingleton<TranslationController>.Instance.GetString(room));

            return string.Format(
                GetString("StealthDarkened"),
                DestroyableSingleton<TranslationController>.Instance.GetString(darkenedRoom.Value) + rooms);
        }

        public override void ReceiveRPC(MessageReader reader)
        {
            var system = reader.ReadInt32();
            darkenedRoom = system == 255 ? null : (SystemTypes)system;
        }

        private IEnumerable<byte> StealthAddDarkRoom(PlayerControl player)
        {
            List<byte> result = new();

            foreach (var pc in PlayerCatch.AllAlivePlayerControls)
            {
                var room = pc.GetPlainShipRoom();
                if (room == null) continue;

                if (adddarkenroom.Contains(room.RoomId) && pc.PlayerId != player.PlayerId)
                    result.Add(pc.PlayerId);
            }

            return result;
        }

        private IEnumerable<PlayerControl> StealthFindPlayersInSameRoom(
            PlayerControl player,
            PlayerControl killedPlayer,
            IEnumerable<byte> players)
        {
            var room = killedPlayer.GetPlainShipRoom();

            if (room == null)
            {
                if (AddDarkenRoom.GetBool() && adddarkenroom.Count > 0)
                    return PlayerCatch.AllAlivePlayerControls.Where(x => x != player && players.Contains(x.PlayerId));

                return null;
            }

            SendRPC(SurviveKillerRpcTypes.SyncStealthDarken, [(int)room.RoomId]);

            var area = room.roomArea;

            var result = PlayerCatch.AllAlivePlayerControls
                .Where(x => x != player && x.Collider.IsTouching(area));

            if (AddDarkenRoom.GetBool() && adddarkenroom.Count > 0)
            {
                result = PlayerCatch.AllAlivePlayerControls
                    .Where(x => x != player &&
                                (x.Collider.IsTouching(area) || players.Contains(x.PlayerId)));
            }

            return result;
        }
    }

    public class EvilTeller : AbilityBase
    {
        private Dictionary<byte, CustomRoles> TellerTargets = new();
        private Impostor.EvilTeller.TimerInfo TargetInfo;
        private bool nowuse;
        private bool fall;

        public override void Init()
        {
            TargetInfo = null;
            TellerTargets.Clear();
            nowuse = false;
            fall = false;
        }

        public EvilTeller(SurviveKillerActivated role) : base(role)
        {

        }

        public override void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
        {
            AdjustKillCooldown = true;

            if (EvilTellerMax.GetInt() <= TellerTargets.Count)
                return;

            var target = Player.GetKillTarget(true);
            if (target == null) return;
            if (target.Is(CustomRoleTypes.Impostor)) return;
            if (TellerTargets.ContainsKey(target.PlayerId) || TargetInfo != null) return;

            TargetInfo = new(target.PlayerId, 0f);
            nowuse = true;

            LogInfo($"{target.GetRealName()}を占います");

            _ = new LateTask(() =>
            {
                Player.RpcResetAbilityCooldown(Sync: true);
                UtilsNotifyRoles.NotifyRoles(SpecifySeer: Player);
            }, 0.2f, "", true);
        }

        public override void OnFixedUpdate(PlayerControl player)
        {
            if (!AmongUsClient.Instance.AmHost) return;
            if (TargetInfo == null) return;

            var target = PlayerCatch.GetPlayerById(TargetInfo.TargetId);
            if (target == null)
            {
                TellerReset();
                return;
            }

            if (!target.IsAlive())
            {
                TellerReset();
                return;
            }

            if (TargetInfo.Timer >= EvilTellerTellTime.GetFloat())
            {
                var wasSuccess = !fall;
                TellerReset();

                player.RpcResetAbilityCooldown(Sync: true);

                if (EvilTellerSetKillcooldown.GetBool() && wasSuccess)
                    player.SetKillCooldown();

                TellerTargets[target.PlayerId] = target.GetCustomRole();

                UtilsNotifyRoles.NotifyRoles(
                    SpecifySeer: player,
                    ForceLoop: true);

                LogInfo($"{target.GetRealName()}: 占い完了");
                return;
            }

            if (player.GetDis(target) <= EvilTellerDistance.GetFloat())
            {
                TargetInfo.Timer += Time.fixedDeltaTime;
            }
            else
            {
                TellerReset();
                UtilsNotifyRoles.NotifyRoles(SpecifySeer: player);

                LogInfo($"{target.GetRealName()}: 占い中に離れちゃった...");
            }
        }

        public override void OnReportDeadBody(PlayerControl pc, NetworkedPlayerInfo info)
        {
            TellerReset();
        }

        public override void OverrideDisplayRoleNameAsSeer(
            PlayerControl seen,
            ref bool enabled,
            ref Color roleColor,
            ref string roleText,
            ref bool addon)
        {
            if (!seen) return;
            if (!Player.IsAlive()) return;

            if (!TellerTargets.TryGetValue(seen.PlayerId, out var role))
                return;

            enabled = true;
            addon = false;

            if (EvilTellerTellRole.GetBool())
                role = seen.GetCustomRole();

            if (!EvilTellerTellRoleTeam.GetBool())
            {
                switch (seen.GetCustomRole().GetCustomRoleTypes())
                {
                    case CustomRoleTypes.Crewmate:
                    case CustomRoleTypes.Madmate:
                        roleColor = Palette.CrewmateBlue;
                        roleText = GetString("Crewmate");
                        return;

                    case CustomRoleTypes.Impostor:
                        roleColor = ModColors.ImpostorRed;
                        roleText = GetString("Impostor");
                        return;

                    case CustomRoleTypes.Neutral:
                        roleColor = ModColors.NeutralGray;
                        roleText = GetString("Neutral");
                        return;
                }
            }

            roleText = GetString($"{role}");
            roleColor = UtilsRoleText.GetRoleColor(role);
        }

        public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
        {
            seen ??= seer;

            return !isForMeeting &&
                   seen.IsAlive() &&
                   seen.PlayerId == (TargetInfo?.TargetId ?? byte.MaxValue)
                ? "<color=#ff1919>◆</color>"
                : "";
        }

        public override string GetLowerText(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
        {
            return string.Format(
                "SurviveKiller_EvilTellerLower".GetString(),
                EvilTellerTellTime.GetFloat(),
                EvilTellerTellRoleTeam.GetBool()
                    ? "Team".GetString()
                    : "Role".GetString());
        }

        public override string GetProgressText(bool comms = false, bool GameLog = false)
        {
            int remain = EvilTellerMax.GetInt() - TellerTargets.Count;

            return EvilTellerMax.GetInt() <= TellerTargets.Count
                ? $"<color=#cccccc>({remain})</color>"
                : $"<color=#ff1919>({remain})</color>";
        }

        public override void ApplyGameOptions(IGameOptions opt)
        {
            AURoleOptions.PhantomCooldown =
                EvilTellerMax.GetInt() <= TellerTargets.Count ? 200f :
                fall ? 1f :
                nowuse ? EvilTellerTellTime.GetFloat() :
                EvilTellerCooldown.GetFloat();
        }

        private void TellerReset()
        {
            nowuse = false;
            fall = true;
            TargetInfo = null;

            LogInfo("イビルテラーリセット");
        }
    }

    public class BountyHunter : AbilityBase
    {
        public PlayerControl BountyTarget;
        public float ChangeTimer;

        public BountyHunter(SurviveKillerActivated role) : base(role)
        {

        }

        public override bool OnCheckMurderAsKiller(ref MurderInfo info)
        {
            if (info.IsSuicide) return true;

            var player = info.AttemptKiller;
            var target = info.AttemptTarget;

            var bounty = BountyTarget ?? ResetTarget(player);

            if (target.Is(bounty))
            {
                LogInfo("ターゲットをキルしたのでキルクを縮めます");

                Main.AllPlayerKillCooldown[player.PlayerId] = SuccessKillCooldown.GetFloat();
                player.SyncSettings();

                ResetTarget(player);
            }
            else
            {
                LogInfo("ターゲット以外をキルしました");

                Main.AllPlayerKillCooldown[player.PlayerId] = FailureKillCooldown.GetFloat();
                player.SyncSettings();
            }

            return true;
        }

        public override void OnFixedUpdate(PlayerControl player)
        {
            if (!AmongUsClient.Instance.AmHost || !player.IsAlive())
                return;

            var target = BountyTarget ?? ResetTarget(player);

            if (target == null)
                return;

            if (ChangeTimer >= TargetChangeTime.GetFloat())
            {
                ResetTarget(player);

                UtilsNotifyRoles.NotifyRoles(
                    OnlyMeName: true,
                    SpecifySeer: player);

                LogInfo($"時間制限でタゲリセット(new: {BountyTarget.GetRealName()})");
            }

            if (ChangeTimer >= 0)
                ChangeTimer += Time.fixedDeltaTime;

            if (target.GetState().IsDead)
            {
                ResetTarget(player);

                UtilsNotifyRoles.NotifyRoles(
                    OnlyMeName: true,
                    SpecifySeer: player);

                LogInfo($"タゲ死んだのでタゲリセット(new: {BountyTarget.GetRealName()})");
            }
        }

        public override string GetLowerText(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
        {
            var target = BountyTarget ?? ResetTarget(Player);

            return target != null
                ? $"{(isForHud ? GetString("BountyCurrentTarget") : "Target")}:{UtilsName.GetPlayerColor(target.PlayerId)}"
                : "";
        }

        public override string GetSuffix(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
        {
            if (!ShowTargetArrow.GetBool())
                return "";

            var target = BountyTarget ?? ResetTarget(Player);

            return target == null
                ? ""
                : TargetArrow.GetArrows(Player, target.PlayerId);
        }

        public override void OnSchrodingerCatKill(SchrodingerCat schrodingerCat)
        {
            if (BountyTarget == schrodingerCat.Player)
                ResetTarget(Player);
        }

        public override void OnBakeCatKill(BakeCat bake)
        {
            if (BountyTarget == bake.Player)
                ResetTarget(Player);
        }

        public override void OnKingKill(King king)
        {
            if (BountyTarget == king.Player)
                ResetTarget(Player);
        }

        private PlayerControl ResetTarget(PlayerControl player)
        {
            if (!AmongUsClient.Instance.AmHost)
                return null;

            ChangeTimer = 0f;

            player.RpcResetAbilityCooldown();

            var targets = new List<PlayerControl>(
                PlayerCatch.AllAlivePlayerControls.Where(pc =>
                {
                    if (SuddenDeathMode.NowSuddenDeathTemeMode)
                        return !SuddenDeathMode.IsSameteam(pc.PlayerId, player.PlayerId);

                    return !pc.Is(CountTypes.Impostor);
                }));

            if (targets.Count >= 2)
                targets.RemoveAll(x => x == BountyTarget);

            if (targets.Count == 0)
                return null;

            var target = targets[IRandom.Instance.Next(targets.Count)];

            BountyTarget = target;

            if (ShowTargetArrow.GetBool())
                TargetArrow.Add(player.PlayerId, target.PlayerId);

            SendRPC(
                SurviveKillerRpcTypes.SyncBountyTargetId,
                [target.PlayerId]);

            LogInfo($"ターゲットをリセット: {target.GetRealName()}");

            return target;
        }

        public override void ReceiveRPC(MessageReader reader)
        {
            var targetId = reader.ReadByte();

            BountyTarget = targetId.GetPlayerControl();

            if (ShowTargetArrow.GetBool())
                TargetArrow.Add(Player.PlayerId, targetId);
        }
    }

    public class Scavenger : AbilityBase
    {
        private byte scavengeCount;
        private readonly HashSet<byte> scavengePlayers = new();

        public Scavenger(SurviveKillerActivated role) : base(role)
        {

        }

        public override void Init()
        {
            scavengeCount = (byte)ScavengeKillMaximumCounts.GetInt();
            scavengePlayers.Clear();
        }

        public override void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
        {
            AdjustKillCooldown = true;

            var target = Player.GetKillTarget(true);

            if (target == null)
            {
                ResetCooldown = false;
                AdjustKillCooldown = false;
                return;
            }

            if (scavengeCount == 0)
                return;

            scavengeCount--;
            scavengePlayers.Add(target.PlayerId);

            UtilsGameLog.AddGameLogsub($"\n\t┗ {"GameLog.Scavenge".GetString()}");

            CustomRoleManager.OnCheckMurder(
                Player,
                target,
                Player,
                target,
                false,
                false,
                2,
                CustomDeathReason.Kill);
        }

        public override bool CancelReportDeadBody(
            PC reporter,
            NetInfo target,
            ref DontReportreson reason)
        {
            if (reporter == null || target == null)
                return false;

            if (!scavengePlayers.Contains(target.PlayerId))
                return false;

            reason = DontReportreson.Scavenge;
            return true;
        }
    }

    public class AntiReporter : AbilityBase
    {
        private readonly ByteFloatDict ReportCrashTimers = new(14);
        private byte antireportercount;

        public AntiReporter(SurviveKillerActivated role) : base(role)
        {

        }

        public override void Init()
        {
            ReportCrashTimers.Clear();
            antireportercount = (byte)AntiReporterMax.GetInt();
        }

        public override void OnReportDeadBody(PlayerControl pc, NetworkedPlayerInfo info)
        {
            if (AntiReporterResetMeeting.GetBool())
                ReportCrashTimers.Clear();
        }

        public override void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
        {
            AdjustKillCooldown = true;
            ResetCooldown = false;

            if (antireportercount <= 0) return;

            var target = Player.GetKillTarget(true);

            if (target == null)
                return;

            if (!Role.CanUseAbilityButton())
                return;

            if (ReportCrashTimers.ContainsKey(target.PlayerId))
                return;

            ResetCooldown = true;

            ReportCrashTimers.Add(target.PlayerId, 0f);
            antireportercount--;

            Player.RpcProtectedMurderPlayer(target);

            LogInfo($"{target.name}のメガホンﾄﾞｶｰﾝ");

            SendRPC(
                SurviveKillerRpcTypes.SyncAntiReporterCount,
                new[] { (int)antireportercount });

            UtilsNotifyRoles.NotifyRoles(SpecifySeer: Player);
        }

        public override void OnFixedUpdate(PlayerControl player)
        {
            if (!AmongUsClient.Instance.AmHost)
                return;

            if (AntiReporterResetse.GetInt() == 0)
                return;

            foreach (var (targetId, timer) in ReportCrashTimers.ToArray())
            {
                if (timer >= AntiReporterResetse.GetInt())
                {
                    ReportCrashTimers.Remove(targetId);
                }
                else
                {
                    ReportCrashTimers[targetId] += Time.fixedDeltaTime;
                }
            }
        }

        public override bool CancelReportDeadBody(
            PC reporter,
            NetInfo target,
            ref DontReportreson reason)
        {
            if (reporter == null || target == null)
                return false;

            if (!ReportCrashTimers.ContainsKey(reporter.PlayerId))
                return false;

            reason = DontReportreson.Impostor;
            return true;
        }

        public override void ReceiveRPC(MessageReader reader)
        {
            antireportercount = (byte)reader.ReadInt32();
        }
    }
}


// 能力を解放したサバイブキラー
public sealed class SurviveKillerActivated : RoleBase, IImpostor, IUsePhantomButton, IDoubleTrigger
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(SurviveKillerActivated),
            player => new SurviveKillerActivated(player),
            CustomRoles.SurviveKillerActivated,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            10005300,
            null,
            "ska",
            isTohfRole: true
        );

    public SurviveKillerActivated(PlayerControl player) : base(RoleInfo, player) => Init();

    public AbilityBase currentAbility;
    ReleaseRoles role;

    // 戻す処理
    public override void AfterMeetingTasks()
    {
        Destroy(this);
    }

    public override void CheckWinner(GameOverReason reason)
    {
        Destroy(this, true);
    }



    private static void Destroy(SurviveKillerActivated ska, bool isNotAfterMeeting = false)
    {
        var state = GetState(ska.Player);
        var pc = ska.Player;
        float delay = 0f;
        // AfterMeeting処理はここで
        // 処理後はdeleyを調節してね
        delay += ska.currentAbility?.Destroy() ?? 0f;
        ska.LogInfo($"役職を戻します。deley: {delay}f isNotAfterMeeting: {isNotAfterMeeting}");
        _ = new LateTask(() =>
        {
            pc.RpcSetCustomRole(CustomRoles.SurviveKillerNormal);

        }, delay, $"sk reset role (deley: {delay}f)");
    }

    #region Init
    private void Init()
    {
        role = GetState(Player).role;
        LogInfo($"{role}の能力を解放しました。初期化します。");
        currentAbility = role switch
        {
            ReleaseRoles.Mole => new Abilities.Mole(this),
            ReleaseRoles.Mare => new Abilities.Mare(this),
            ReleaseRoles.Eraser => new Abilities.Eraser(this),
            ReleaseRoles.CharismaStar => new Abilities.CharismaStar(this),
            ReleaseRoles.Tairou => new Abilities.Tairou(this),
            ReleaseRoles.Bomber => new Abilities.Bomber(this),
            ReleaseRoles.SerialKiller => new Abilities.SerialKiller(this),
            ReleaseRoles.Stealth => new Abilities.Stealth(this),
            ReleaseRoles.EvilTeller => new Abilities.EvilTeller(this),
            ReleaseRoles.BountyHunter => new Abilities.BountyHunter(this),
            ReleaseRoles.Scavenger => new Abilities.Scavenger(this),
            ReleaseRoles.AntiReporter => new Abilities.AntiReporter(this),
            _ => null
        };

        currentAbility?.Init();
    }
    public override void Add()
    {
        Player.AddDoubleTrigger(); // 例外投げるので
        currentAbility?.Add();
    }
    #endregion
    #region Button
    public override string GetAbilityButtonText()
    {
        return currentAbility?.GetAbilityButtonText();
    }
    /*
    public override bool OverrideAbilityButton(out string text)
    {
        text = role switch
        {
            ReleaseRoles.Bomber => "Bomber_Ability",
            ReleaseRoles.Stealth => "Stealth_ability",
            ReleaseRoles.EvilTeller => "EvliTeller_Ability",
            ReleaseRoles.BountyHunter => "BountyHunter_Ability",
            _ => default
        };
        return role is ReleaseRoles.Stealth or ReleaseRoles.EvilTeller or ReleaseRoles.Bomber;
    }
    */
    #endregion

    #region Kill
    #region DoubleTrigger
    public bool CheckAction => currentAbility?.CheckAction() ?? false;
    public bool SingleAction(PlayerControl killer, PlayerControl target)
    {
        LogInfo("キルボタンがシングルクリックされました");
        return currentAbility?.SingleAction(killer, target) ?? true;
    }
    public bool DoubleAction(PlayerControl killer, PlayerControl target)
    {
        LogInfo("キルボタンがダブルクリックされました");
        return currentAbility?.DoubleAction(killer, target) ?? true;
    }

    #endregion
    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        var target = info.AttemptTarget;
        LogInfo($"{role}でキルを起こそうとしています");
        currentAbility?.OnCheckMurderAsKiller(ref info);
    }
    public float CalculateKillCooldown()
    {
        var killCd = currentAbility?.CalculateKillCooldown() ?? float.MaxValue;
        if (killCd == float.MaxValue) killCd = RoleSlots[(int)role].Item3.GetFloat();

        LogInfo($"キルクを{killCd}にセットします");
        return killCd;
    }
    #endregion
    #region Vent
    public override bool CanVentMoving(PlayerPhysics physics, int ventId)
    {
        return currentAbility?.CanVentMoving(physics, ventId) ?? true;
    }
    public override bool OnEnterVent(PlayerPhysics physics, int ventId)
    {
        return currentAbility?.OnEnterVent(physics, ventId) ?? true;
    }
    #endregion
    #region Phantom
    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        ResetCooldown = true;
        currentAbility?.OnClick(ref AdjustKillCooldown, ref ResetCooldown);
    }
    #endregion
    #region FixedUpdate
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (GameStates.IsInTask)
        {
            currentAbility?.OnFixedUpdate(player);
        }
    }
    #endregion
    #region Name
    public override string GetLowerText(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
    {
        if (isForMeeting) return "";
        if (GameStates.CalledMeeting) return "";
        seen ??= seer;
        if (!Is(seen)) return "";
        var sb = new StringBuilder(isForHud ? "" : "<size=50%>");
        sb.Append(currentAbility?.GetLowerText(seer, seen, isForMeeting, isForHud) ?? "???");
        sb.AppendLine();
        sb.Append($"<size=60%>{("SurviveKiller_" + role + "Desc").GetString()}</size>");
        sb.Append("</size>");
        return sb.ToString();
    }
    public bool KnowTargetRoleColor(bool isMeeting)
    {
        return currentAbility?.KnowTargetRoleColor(isMeeting) ?? false;
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return currentAbility?.GetMark(seer, seen, isForMeeting) ?? "";
    }
    public override void OverrideTrueRoleName(ref Color roleColor, ref string roleText)
    {
        roleColor = RoleInfo.RoleColor;
        roleText = $"{"SurviveKillerNormal".GetString()}({role.GetStringV2()})";
    }
    public override string GetSuffix(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        if (Is(seen) && !isForMeeting) return currentAbility?.GetSuffix(seer, seen, isForMeeting) ?? "";
        return base.GetSuffix(seer, seen, isForMeeting);
    }
    #endregion
    #region Mtg
    public override string MeetingAddMessage()
    {
        return currentAbility?.MeetingAddMessage() ?? "";
    }
    public override void OnReportDeadBody(PlayerControl pc, NetworkedPlayerInfo info)
    {
        currentAbility?.OnReportDeadBody(pc, info);
    }
    public override bool CancelReportDeadBody(PC reporter, NetInfo target, ref DontReportreson reason)
    {
        if (reporter == null || target == null) return false;
        return currentAbility?.CancelReportDeadBody(reporter, target, ref reason) ?? false;
    }

    public override void OverrideDisplayRoleNameAsSeer(PlayerControl seen, ref bool enabled, ref Color roleColor, ref string roleText, ref bool addon)
    {
        if (!seen) return;
        if (!Player.IsAlive()) return;
        currentAbility?.OverrideDisplayRoleNameAsSeer(seen, ref enabled, ref roleColor, ref roleText, ref addon);
    }
    public override string GetProgressText(bool comms = false, bool GameLog = false)
    {
        return currentAbility?.GetProgressText(comms, GameLog) ?? "";
    }
    #endregion
    #region Other
    public override void ApplyGameOptions(IGameOptions opt)
    {
        currentAbility?.ApplyGameOptions(opt);
    }
    #endregion
    #region OtherRole
    public override CustomRoles TellResults(PlayerControl player) => ((currentAbility as Abilities.Tairou)?.IsTairouMode ?? false) ? CustomRoles.Crewmate : CustomRoles.SurviveKillerNormal;
    public bool CheckSheriffKill(PlayerControl target)
    {
        return currentAbility?.CheckSheriffKill(target) ?? false;
    }
    public void OnSchrodingerCatKill(SchrodingerCat schrodingerCat)
    {
        currentAbility?.OnSchrodingerCatKill(schrodingerCat);
    }
    public void OnBakeCatKill(BakeCat bake)
    {
        currentAbility?.OnBakeCatKill(bake);
    }
    public void OnKingKill(King king)
    {
        currentAbility?.OnKingKill(king);
    }
    #endregion

    #region RPC
    public void SendRPC(SurviveKillerRpcTypes type, int[] ints = null, float[] floats = null)
    {
        Logger.Info($"RPCを送るよ!! type: {type} ints: {(ints != null ? string.Join(", ", ints) : "null")} floats: {(floats != null ? string.Join(", ", floats) : "null")}", "SurviveKillerActivated");
        using var sender = CreateSender();
        sender.Writer.Write(Player.PlayerId);
        sender.Writer.Write((byte)type);
        if (ints != null)
        {
            foreach (var val in ints)
            {
                sender.Writer.Write(val);
            }
        }
        if (floats != null)
        {
            foreach (var val in floats)
            {
                sender.Writer.Write(val);
            }
        }
    }

    public override void ReceiveRPC(MessageReader reader)
    {
        var id = reader.ReadByte();
        // 自分宛じゃなかったらスキップ
        if (id != Player.PlayerId) return;

        var type = reader.ReadByte();

        // 役職の奴以外処理しない
        if (type < (byte)SurviveKillerRpcTypes.SyncBomberCount) return;

        currentAbility?.ReceiveRPC(reader);
    }
    #endregion
}

public abstract class AbilityBase
{
    protected readonly SurviveKillerActivated Role;
    protected readonly PC Player;
    protected AbilityBase(SurviveKillerActivated role)
    {
        Role = role;
        Player = role.Player;
    }

    protected void SendRPC(SurviveKillerRpcTypes type, int[] ints = null, float[] floats = null)
        => Role.SendRPC(type, ints, floats);

    public void LogInfo(string text) => Role.LogInfo(text);
    public void LogWarn(string text) => Role.LogWarn(text);
    public void LogError(string text) => Role.LogError(text);
    public void LogFatal(string text) => Role.LogFatal(text);
    public void LogException(Exception ex) => Role.LogException(ex);
    public void LogMsg(string text) => Role.LogMsg(text);

    // Init/Destory
    public virtual void Init() { }
    public virtual void Add() { }
    public virtual float Destroy() => 0f;
    // Button
    public virtual string GetAbilityButtonText() => default;
    // Kill
    /// Double Trigger
    public virtual bool CheckAction() => false;
    public virtual bool SingleAction(PC killer, PC target) => true;
    public virtual bool DoubleAction(PC killer, PC target) => true;
    public virtual bool OnCheckMurderAsKiller(ref MurderInfo info) => true;
    public virtual float CalculateKillCooldown() => float.MaxValue;
    //Vent
    public virtual bool CanVentMoving(PlayerPhysics physics, int ventId) => true;
    public virtual bool OnEnterVent(PlayerPhysics physics, int ventId) => true;
    // Phantom
    public virtual void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown) { }
    // FixedUpdate
    public virtual void OnFixedUpdate(PlayerControl player) { }
    // Name
    public virtual string GetLowerText(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false) => "";
    public virtual bool KnowTargetRoleColor(bool isMeeting) => false;
    public virtual string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false) => "";
    public virtual void OverrideTrueRoleName(ref Color roleColor, ref string roleText) { }
    public virtual string GetSuffix(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false) => "";
    // Meeting
    public virtual string MeetingAddMessage() => "";
    public virtual void OnReportDeadBody(PlayerControl pc, NetworkedPlayerInfo netinfo) { }
    public virtual bool CancelReportDeadBody(PC reporter, NetInfo target, ref DontReportreson reason) => false;
    public virtual void OverrideDisplayRoleNameAsSeer(PlayerControl seen, ref bool enabled, ref Color roleColor, ref string roleText, ref bool addon) { }
    public virtual string GetProgressText(bool comms = false, bool GameLog = false) => "";
    // Other
    public virtual void ApplyGameOptions(IGameOptions opt) { }
    // OtherRole
    public virtual CustomRoles TellResults(PlayerControl player) => CustomRoles.SurviveKillerNormal;
    public virtual bool CheckSheriffKill(PlayerControl target) => false;
    public virtual void OnSchrodingerCatKill(SchrodingerCat schrodingerCat) { }
    public virtual void OnBakeCatKill(BakeCat bake) { }
    public virtual void OnKingKill(King king) { }
    // RPC
    public virtual void ReceiveRPC(MessageReader reader) { }
}

file class SurviveKillerState
{
    public float point { get; set; }
    public ReleaseRoles role { get; set; }
    static Dictionary<byte, SurviveKillerState> States;
    [Attributes.GameModuleInitializer]
    public static void Init()
    {
        States = new();
    }

    public static SurviveKillerState GetState(byte id)
    {
        var state = States.FirstOrDefault(d => d.Key == id).Value;
        if (state == null)
        {
            Logger.Warn($"GetStateしようとしましたが、stateがnullです", "SurviveKillerState");
        }
        return state;
    }
    public static SurviveKillerState GetState(PlayerControl pc)
    {
        return GetState(pc.PlayerId);
    }
    public static void AddState(PlayerControl pc)
    {
        if (States.ContainsKey(pc.PlayerId))
        {
            Logger.Warn($"{pc.PlayerId}を重複して追加しようとしました", "SurviveKillerState");
            return;
        }
        States.Add(pc.PlayerId, new SurviveKillerState() { point = 0f, role = ReleaseRoles.Mole });
    }
}