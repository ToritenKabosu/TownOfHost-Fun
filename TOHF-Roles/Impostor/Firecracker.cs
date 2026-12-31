// 最初に作った役
// 作りたくなったので...
#if DEBUG
using System.Collections.Generic;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using UnityEngine;

namespace TownOfHost.Roles.Impostor;

public sealed class Firecracker : RoleBase, IImpostor, IUsePhantomButton
{

    public static readonly SimpleRoleInfo RoleInfo =
            SimpleRoleInfo.Create(
                typeof(Firecracker),
                player => new Firecracker(player),
                CustomRoles.Firecracker,
                () => RoleTypes.Phantom,
                CustomRoleTypes.Impostor,
                10003800,
                SetupOptionItem,
                "fc",
                OptionSort: (3, 203),
                Desc: () => !ShowMtg.GetBool() ? string.Format("FirecrackerDesc".GetString(), FirecrackerRadius.GetFloat())
                : string.Format("FirecrackerDesc1".GetString(), FirecrackerRadius.GetFloat()),
                isTohfRole: true
            );
    public Firecracker(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {

    }

    enum Opts
    {
        FirecracCooldown,
        ImpostorsSurviveFirecracs,
        CanFirecrackMad,
        DeadBodyShowMtg,
        FirecrackerRadius,
        UnconditionalFirecrack,
        FirecrackerKillCD
    }

    static OptionItem FirecracCooldown;
    static OptionItem KillCD;
    static OptionItem FirecrackerRadius;
    static OptionItem ImpostorsSurviveFirecracs;
    static OptionItem CanFirecrackMad;
    static OptionItem UnconditionalKill;
    static OptionItem ShowMtg;

    private static void SetupOptionItem()
    {
        FirecracCooldown = UtilsF.SkillCdOpt(RoleInfo, 10, Opts.FirecracCooldown, 40);

        KillCD = UtilsF.SkillCdOpt(RoleInfo, 11, Opts.FirecrackerKillCD, 35);

        FirecrackerRadius = FloatOptionItem.Create(RoleInfo, 16, Opts.FirecrackerRadius, new(0.5f, 5f, 0.1f), 2.5f, false);

        ImpostorsSurviveFirecracs = UtilsF.BoolOpt(RoleInfo, 12, Opts.ImpostorsSurviveFirecracs, true);

        CanFirecrackMad = UtilsF.BoolOpt(RoleInfo, 14, Opts.CanFirecrackMad, true);

        UnconditionalKill = UtilsF.BoolOpt(RoleInfo, 17, Opts.UnconditionalFirecrack, false);

        ShowMtg = UtilsF.BoolOpt(RoleInfo, 15, Opts.DeadBodyShowMtg, false);
    }

    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.PhantomCooldown = FirecracCooldown.GetFloat();
    }

    public float CalculateKillCooldown() => KillCD.GetFloat();

    public void OnClick(ref bool resetkillcooldown, ref bool? fall)
    {
        UseAbility();
    }

    private void UseAbility()
    {
        var pos = Player.GetPos();
        Dictionary<byte, Vector2> poss = ShowMtg.GetBool() ? new() : null;
        foreach (var pc in PlayerCatch.AllAlivePlayerControls)
        {
            //if (pc.Is(Player)) continue;

            var role = pc.GetCustomRole();
            if (role.IsImpostor() && !ImpostorsSurviveFirecracs.GetBool() && !pc.Is(Player)) continue;
            if (role.IsMadmate() && !CanFirecrackMad.GetBool()) continue;
            if (!pc.CheckIfCanKill() && !UnconditionalKill.GetBool()) continue;

            var pcPos = pc.GetPos();
            var dis = pos.GetDis(pcPos);
            if (dis > FirecrackerRadius.GetFloat()) continue;

            if (ShowMtg.GetBool())
            {
                poss.Add(pc.PlayerId, pcPos);
                pc.RpcSnapToForced(SharedVector.offMap);
                _ = new LateTask(() =>
                {
                    Player.Suicide(pc, CustomDeathReason.Firecrac);
                }, 0.6f, $"{pc.Data?.GetLogPlayerName()} firecrack");
            }
            else
            {
                pc.SetRealKiller(Player);
                pc.SetDeathReason(CustomDeathReason.Firecrac);
                pc.SetDead();
                pc.RpcExileV2();
            }
            pc.KillFlash();
            LogInfo($"{pc.Data?.GetLogPlayerName()}をファイアクラック");
        }
        if (poss != null)
        {
            _ = new LateTask(() =>
            {
                foreach (var pc in PlayerCatch.AllAlivePlayerControls)
                {
                    if (poss.TryGetValue(pc.PlayerId, out Vector2 pos_))
                        pc.RpcSnapToForced(pos_);
                }

            }, 10.5f + Main.LagTime, $"firecrack modosu");
        }
    }

    public override string GetAbilityButtonText()
    {
        return "FirecrackerShapeshiftText".GetString();
    }

    public override bool OverrideAbilityButton(out string text)
    {
        text = "ToritenAndKabosu.Firecracker_Ability_new";
        return true;
    }
}
#endif