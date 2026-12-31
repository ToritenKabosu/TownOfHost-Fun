/*using AmongUs.GameOptions;

using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;

namespace TownOfHost.Roles.Vanilla;

public sealed class Phantom : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.CreateForVanilla(
            typeof(Phantom),
            player => new Phantom(player),
            RoleTypes.Phantom,
            SetUpCustomOption
            , from: From.AmongUs
        );
    public Phantom(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        duration = float.MinValue;
    }
    public static OptionItem PhantomCooldown;
    public static OptionItem PhantomDuration;

    float duration;
    public static void SetUpCustomOption()
    {
        PhantomCooldown = FloatOptionItem.Create(RoleInfo, 43, "PhantomCooldown", new(0f, 180f, 2.5f), 15f, false)
            .SetValueFormat(OptionFormat.Seconds);
        PhantomDuration = FloatOptionItem.Create(RoleInfo, 44, "PhantomDuration", new(0f, 180f, 2.5f), 5f, false)
            .SetValueFormat(OptionFormat.Seconds).SetZeroNotation(OptionZeroNotation.Infinity);
    }
    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.PhantomCooldown = PhantomCooldown.GetFloat();
    }

    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        Player.RpcShowVanishSmoke();

        duration = PhantomDuration.GetFloat();
        foreach (var pc in PlayerCatch.AllPlayerControls)
        {
            byte ventId = 0;
            Player.RpcEnterVentDesync(pc, ventId);
            if (Is(pc)) Player.MyPhysics.RpcBootFromVentDesync(ventId);
        }
    }
}*/