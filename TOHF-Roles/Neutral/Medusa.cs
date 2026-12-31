// 考案: 富士の樹海さん
// 私の技術力では無理でした
// 出直してきます
/*
using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Epic.OnlineServices.RTC;
using Hazel;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using UnityEngine;
using static UnityEngine.GraphicsBuffer;

namespace TownOfHost.Roles.Impostor;
public sealed class Medusa : RoleBase, IUsePhantomButton, IKiller
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Medusa),
            player => new Medusa(player),
            CustomRoles.Medusa,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Neutral,
            10004000,
            SetupOptionItem,
            "md",
            ModColors.Gray.ColorCode(),
            (8, 203),
            true,
            Desc: () => string.Format("MedusaDesc".GetString(), PetrifyDuration.GetFloat(), PetrifyCountRequiredToWin.GetInt()),
            countType: CountTypes.Medusa
        );
    public Medusa(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        nowPetrifyMode = false;
        duration = 0f;
        speed = 0f;
        petrifyCount = 0;
        PetrifiedPlayers = new();
    }

    enum Opts
    {
        PetrifyCooldown,
        PetrifyVision,
        PetrifyDuration,
        //PetrifySpeed,
        PetrifyCountRequiredToWin
    }

    static OptionItem PetrifyCooldown;
    static OptionItem PetrifyVision;
    static OptionItem PetrifyDuration;
    //static OptionItem PetrifySpeed;
    static OptionItem PetrifyCountRequiredToWin;

    bool nowPetrifyMode;
    float duration;
    float speed;
    byte petrifyCount;
    List<MedusaPetrifiedPlayer> PetrifiedPlayers;

    private static void SetupOptionItem()
    {
        SoloWinOption.Create(RoleInfo, 9, CustomRoles.Medusa);

        PetrifyCooldown = UtilsF.SkillCdOpt(RoleInfo, 10, Opts.PetrifyCooldown, 35);

        PetrifyVision = FloatOptionItem.Create(RoleInfo, 11, Opts.PetrifyVision, new(0.5f, 3f, 0.1f), 1.2f, false)
                .SetValueFormat(OptionFormat.Multiplier);

        PetrifyDuration = UtilsF.DurationOpt(RoleInfo, 12, Opts.PetrifyDuration, 10);

        //PetrifySpeed = FloatOptionItem.Create(RoleInfo, 13, Opts.PetrifySpeed, new(Main.MinSpeed, 0.3f, 0.02f), Main.MinSpeed, false);

        PetrifyCountRequiredToWin = UtilsF.CountOpt(RoleInfo, 13, Opts.PetrifyCountRequiredToWin, 4, OptionFormat.Players);
    }

    public float CalculateKillCooldown() => 255f;
    public bool CanUseSabotageButton() => false;
    public override bool CanClickUseVentButton => false;

    // ----------------------------------------------------------------------------

    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.PhantomCooldown = PetrifyCooldown.GetFloat();
        opt.SetVision(false);
        if (nowPetrifyMode)
            opt.SetFloat(FloatOptionNames.ImpostorLightMod, PetrifyVision.GetFloat());
    }

    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        SwitchPetrifyMode();
    }

    private void SwitchPetrifyMode()
    {
        if (nowPetrifyMode)
        {
            speed = Player.GetSpeed();
            Player.RpcChangeSpeed(Main.MinSpeed);
            duration = PetrifyDuration.GetFloat();
        }
        else
        {
            duration = 0f;
            Player.RpcChangeSpeed(speed);
        }
        nowPetrifyMode = !nowPetrifyMode;
    }

    private void PetrifyPlayer(PlayerControl tar)
    {
        LogInfo($"{tar.Data?.GetLogPlayerName()}を石化");
        var tarPos = tar.GetPos();

        // キル
        tar.RpcExileV2();
        tar.SetDeathReason(CustomDeathReason.Petrify);
        tar.SetDead();

        tar.SyncSettings();
        tar.MarkDirtySettings();
        RPC.RpcSyncAllNetworkedPlayer();

        // 石化
        MedusaPetrifiedPlayer petrifiedPlayer = new(tarPos);
        PetrifiedPlayers.Add(petrifiedPlayer);

        petrifyCount++;
        
        UtilsGameLog.AddGameLog("Petrify", string.Format("GameLog.Petrify".GetString(), Utils.GetPlayerColor(tar, true)));
        UtilsGameLog.AddGameLogsub($"\n\t⇐ {Utils.GetPlayerColor(Player, true)}");

        // 道連れ
        if (tar.Is(CustomRoles.Taking) || tar.Is(CustomRoles.NekoKabocha))
        {
            Player.RpcExileV2();
            Player.SetDeathReason(CustomDeathReason.Petrify);
            Player.SetDead();

            Player.SyncSettings();
            Player.MarkDirtySettings();
            RPC.RpcSyncAllNetworkedPlayer();

            MedusaPetrifiedPlayer petrifiedPlayerSelf = new(Player.GetPos());
            PetrifiedPlayers.Add(petrifiedPlayerSelf);

            UtilsGameLog.AddGameLog("Petrify", string.Format("GameLog.SelfPetrify".GetString(), Utils.GetPlayerColor(Player, true)));
            UtilsGameLog.AddGameLogsub($"\n\t⇐ {Utils.GetPlayerColor(tar, true)}");
        }

        // 勝利チェック
        if (petrifyCount >= PetrifyCountRequiredToWin.GetInt())
        {
            CustomWinnerHolder.ResetAndSetAndChWinner(CustomWinner.Medusa, Player.PlayerId);
        }
    }

    // ----------------------------------------------------------------------------

    public override void OnFixedUpdate(PlayerControl player)
    {
        if (duration <= 0 || !nowPetrifyMode) return;
        duration -= Time.fixedDeltaTime;
        if (duration <= 0) SwitchPetrifyMode();

        var pos = Player.GetPos();
        // 石化チェックと石化
        foreach (var pc in PlayerCatch.AllAlivePlayerControls)
        {
            var dis = pos.GetDis(pc);
            if (dis > PetrifyVision.GetFloat()) continue;

            PetrifyPlayer(pc);
        }
    }

    public override void OnDestroy()
    {
        PetrifiedPlayers.Clear();
    }
}
*/