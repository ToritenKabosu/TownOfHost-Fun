using System.Collections.Generic;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using UnityEngine;
using static TownOfHost.UtilsF;

namespace TownOfHost.Roles.Impostor;

public sealed class NicePetMaster : RoleBase, IPet
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(NicePetMaster),
            player => new NicePetMaster(player),
            CustomRoles.NicePetMaster,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            100003500,
            SetupOptionItem,
            "npm",
            "#ffd48f",
            (1, 201),
            isTohfRole: true
        );
    public NicePetMaster(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        count = 0;
        UseSkill = false;
        cd = 0;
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
    float cd; // ペットのクールダウン

    private static void SetupOptionItem()
    {
        PetCooldown = SkillCdOpt(RoleInfo, 10, Opts.PetCooldown, 8);

        Max = IntegerOptionItem.Create(RoleInfo, 11, OptsF.OneGameMaximumSkillUsages, new(0, 150, 1), 80, false)
            .SetValueFormat(OptionFormat.Times).SetZeroNotation(OptionZeroNotation.Infinity);

        SetRange = BoolOpt(RoleInfo, 12, Opts.SetRange, true);

        PetRange = FloatOptionItem.Create(RoleInfo, 13, Opts.PetRange, new(0.1f, 10f, 0.1f), 1.75f, false, parent: SetRange).SetValueFormat(OptionFormat.Multiplier);
    }

    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!GameStates.IsInGame) return;
        // クール減らす
        if (cd > 0)
        {
            cd -= Time.fixedDeltaTime;
        }
    }

    public override void OnSpawn(bool initialState = true)
    {
        ResetAbilityCooldown();
    }

    public void OnPetButton(PlayerControl player)
    {
        if (!Is(player) || count >= Max.GetInt() || cd! > 0 || UseSkill) return;
        UseAbility();
    }

    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
        // 自身がseenならクール表示する
        => Is(seen ?? seer) ? (cd > 0 ? $"{{{Mathf.Ceil(cd)}}}" : "{0}") : "";

    public override string GetProgressText(bool comms = false, bool GameLog = false)
        => Utils.ColorString(Max.GetInt() - count != 0 ? Color.cyan : Color.gray, $"({Max.GetInt() - count})");

    private void UseAbility()
    {
        count++;
        UseSkill = true;
        foreach (var pc in PlayerCatch.AllAlivePlayerControls)
        {
            if (SetRange.GetBool() && pc.GetDis(Player.GetPos()) > PetRange.GetFloat()) continue;

            pc.CheckAndSetPet();
            if (!pc.CanPet() || pc.inVent || pc.MyPhysics.Animations.IsPlayingAnyLadderAnimation() || pc.MyPhysics.Animations.IsPlayingEnterVentAnimation() || ((CustomMapNames)Main.NormalOptions.MapId == CustomMapNames.Airship && pc.GetDis(SharedVector.airshipLiftPosition) <= 1.9f)) continue;
            pc.SetPetPosition(pc.GetTruePosition());
            pc.TryPet(); // これで撫でる
        }
        ResetAbilityCooldown();
        _ = new LateTask(() =>
        {
            UseSkill = false;
            ByteStringDict PetIds = new();
            foreach (var pc in PlayerCatch.AllAlivePlayerControls)
            {
                PetIds.Add(pc.PlayerId, pc.CurrentOutfit.PetId);
                pc.RpcSetPet(CosmeticsLayer.EMPTY_PET_ID);
            }
            _ = new LateTask(() =>
            {
                foreach (var pc in PlayerCatch.AllAlivePlayerControls)
                {
                    pc.RpcSetPet(PetIds[pc.PlayerId]);
                }

            }, 1f, "NicePetMaster Restore pet");

        }, 2f, "NicePetMaster UseSkill kaizyo");

        foreach (var achievement in achievements.Values)
        {
            achievement.states++;
            if (achievement.states >= achievement.step)
                Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievement);
        }
    }

    private void ResetAbilityCooldown()
    {
        cd = PetCooldown.GetFloat();
    }

    public bool GetPetButtonText(out string text)
    {
        text = "PetMasterAbilitytext".GetString();
        return true;
    }

    public bool OverridePetButton(out string text)
    {
        text = "ToritenAndKabosu.NicePetMaster_Ability";
        return true;
    }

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
