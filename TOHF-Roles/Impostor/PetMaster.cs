using System.Collections.Generic;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using UnityEngine;
using static TownOfHost.UtilsF;

namespace TownOfHost.Roles.Impostor;

public sealed class PetMaster : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(PetMaster),
            player => new PetMaster(player),
            CustomRoles.PetMaster,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            10003500,
            SetupOptionItem,
            "pm",
            OptionSort: (6, 202),
            isTohfRole: true
        );
    public PetMaster(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        count = 0;
        UseSkill = false;
    }

    enum Opts
    {
        PetCooldown,
        SetRange,
        PetRange
    }

    static OptionItem PetCooldown;
    static OptionItem Max;
    static OptionItem SetRange;
    static OptionItem PetRange;

    byte count;
    public static bool UseSkill; // スキル使用中か

    [Attributes.GameModuleInitializer]
    public static void ResetOnGameStart()
    {
        UseSkill = false;
    }

    private static void SetupOptionItem()
    {
        PetCooldown = SkillCdOpt(RoleInfo, 10, Opts.PetCooldown, 8);

        Max = IntegerOptionItem.Create(RoleInfo, 11, OptsF.OneGameMaximumSkillUsages, new(0, 150, 1), 80, false)
            .SetValueFormat(OptionFormat.Times).SetZeroNotation(OptionZeroNotation.Infinity);

        SetRange = BoolOpt(RoleInfo, 12, Opts.SetRange, true);

        PetRange = FloatOptionItem.Create(RoleInfo, 13, Opts.PetRange, new(0.1f, 10f, 0.1f), 1.75f, false, parent: SetRange).SetValueFormat(OptionFormat.Multiplier);
    }

    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.PhantomCooldown = PetCooldown.GetFloat();
    }

    public void OnClick(ref bool resetkillcooldown, ref bool? fall)
    {
        if (count >= Max.GetInt() || UseSkill) return;
        count++;
        UseSkill = true;
        foreach (var pc in PlayerCatch.AllAlivePlayerControls)
        {
            if (SetRange.GetBool() && pc.GetDis(Player.GetPos()) > PetRange.GetFloat()) continue;

            if (!pc.CanPet() || pc.inVent || pc.MyPhysics.Animations.IsPlayingAnyLadderAnimation() || pc.MyPhysics.Animations.IsPlayingEnterVentAnimation() || ((CustomMapNames)Main.NormalOptions.MapId == CustomMapNames.Airship && pc.GetDis(SharedVector.airshipLiftPosition) <= 1.9f))
            {
                pc.CheckAndSetPet();
                continue;
            }
            pc.SetPetPosition(pc.GetTruePosition());
            pc.TryPet(); // これで撫でる
        }
        _ = new LateTask(() =>
        {
            if (!GameStates.InGame) return;
            UseSkill = false;
            ByteStringDict PetIds = new();
            foreach (var pc in PlayerCatch.AllAlivePlayerControls)
            {
                PetIds.Add(pc.PlayerId, pc.CurrentOutfit.PetId);
                pc.RpcSetPet(CosmeticsLayer.EMPTY_PET_ID);
            }
            _ = new LateTask(() =>
            {
                if (!GameStates.InGame) return;
                foreach (var pc in PlayerCatch.AllAlivePlayerControls)
                {
                    if (PetIds.TryGetValue(pc.PlayerId, out var petId))
                        pc.RpcSetPet(petId);
                }

            }, 1f, "PetMaster Restore pet");

        }, 2f, "PetMaster UseSkill kaizyo");

        foreach (var achievement in achievements.Values)
        {
            achievement.states++;
            if (achievement.states >= achievement.step)
                Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievement);
        }
    }
    public override string GetAbilityButtonText() => "PetMasterAbilitytext".GetString();
    public override bool OverrideAbilityButton(out string text)
    {
        text = "ToritenAndKabosu.PetMaster_Ability";
        return true;
    }

    public override string GetProgressText(bool comms = false, bool GameLog = false)
        => Utils.ColorString(count == Max.GetInt() ? Color.gray : Color.cyan, $"[{(Max.GetInt() - count)}]");

    public static Dictionary<int, Achievement> achievements = new();
    [Attributes.DelayPluginModuleInitializer]
    public static void Load()
    {
        var a1 = new Achievement(RoleInfo, 0, 10, 0, Difficulty.Bronze);
        var a2 = new Achievement(RoleInfo, 1, 50, 0, Difficulty.Silver);
        var a3 = new Achievement(RoleInfo, 2, 100, 0, Difficulty.Gold);
        var a4 = new Achievement(RoleInfo, 3, 200, 0, Difficulty.BlueGreen);
        achievements.Add(0, a1);
        achievements.Add(1, a2);
        achievements.Add(2, a3);
        achievements.Add(3, a4);
    }
}