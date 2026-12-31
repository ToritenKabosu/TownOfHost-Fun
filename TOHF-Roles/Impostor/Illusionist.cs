#if DEBUG
/*
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;

namespace TownOfHost.Roles.Impostor;
public sealed class illusionist : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(illusionist),
            player => new illusionist(player),
            CustomRoles.Illusionist,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            10001300,
            SetupOptionItem,
            "il"
        );
    public illusionist(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {

    }

    enum Opts
    {
        IllusionCooldown
    }

    static OptionItem IllusionCooldown;
    
    private static void SetupOptionItem()
    {
        IllusionCooldown = IntegerOptionItem.Create(RoleInfo, 10, Opts.IllusionCooldown, new(5, 180, 5), 40, false)
            .SetValueFormat(OptionFormat.Seconds);
    }
    
    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.PhantomCooldown = IllusionCooldown.GetFloat();
    }

    public override string GetAbilityButtonText() => "IllusionistAbilityButtonText".GetString();

    public void OnClick(ref bool resetkillcooldown, ref bool? fall)
    {
        resetkillcooldown = true;

        _ = Illusion(Player);
    }

    private async Task Illusion(PlayerControl player)
    {
        await Task.Delay(0);
        PlayerControl target = UtilsF.RandomAlivePlayer();
        LogInfo($"ランダムなプレイヤーを取得 ターゲット: {target.GetRealName()}");
        //player.RpcChangeOutfit(target.GetNetworkedPlayerInfo().Outfits[PlayerOutfitType.Default]);
        player.RpcSpecificRejectShapeshift(target, true);
        LogInfo($"シェイプした");

        _ = new LateTask(() =>
        {
            player.Suicide(player);
            LogInfo($"自殺ー");

            _ = new LateTask(() =>
            {
                player.RpcReviveK();
                LogInfo($"復活ー");
            }, 2.5f, "IllusionistRevive");

        }, 0.2f, "IllusionistIllusion");

        //player.RpcShapeshift(player, true);
        LogInfo($"イリュージョン完了");
    }
    public override void StartGameTasks()
    {
        base.StartGameTasks();
    }
}
*/
#endif