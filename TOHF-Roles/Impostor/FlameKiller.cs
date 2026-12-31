// 考案: ぷりんさん
using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using UnityEngine;
using static TownOfHost.UtilsF;

namespace TownOfHost.Roles.Impostor;

public sealed class FlameKiller : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(FlameKiller),
            player => new FlameKiller(player),
            CustomRoles.FlameKiller,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            10004600,
            SetupOptionItem,
            "fk",
            OptionSort: (2, 200),
            isTohfRole: true,
            Desc: () => string.Format("FlameKillerDesc".GetString(), FlameTransferTime.GetInt(), FlameDuration.GetInt(), FlameContactRadius.GetFloat(), FlameContactTime.GetInt())
        );

    public FlameKiller(PlayerControl player)
    : base(
        RoleInfo,
        player,
        () => HasTask.False
    )
    {
        FlameTransferTarget = null;
        TransferTime = -5f;
        count = (byte)MaxFlamesCount.GetInt();
        FlamePlayers = new();
        ContactPlayers = new();
        PlayerOutfits = new();
        FlamePlayersPublic = new();

        CustomRoleManager.OnFixedUpdateOthers.Add(OnFixedUpdateOthers);
        CustomRoleManager.LowerOthers.Add(GetLowerTextOthers);
    }
    public override void OnDestroy()
    {
        CustomRoleManager.OnFixedUpdateOthers.Remove(OnFixedUpdateOthers);
        CustomRoleManager.LowerOthers.Remove(GetLowerTextOthers);
    }

    enum Opts
    {
        FlameCooldown,
        FlameTransferTime,
        FlameContactTime,
        FlameContactRadius,
        FlameDuration
    }

    static OptionItem
        KillCD,
        FlameCooldown,
        FlameTransferTime, // 燃やすのにかかる時間
        FlameContactTime, // 移すのにかかる時間
        FlameContactRadius, // 移せる距離
        FlameDuration,
        MaxFlamesCount,
        CanVent,
        CanUseSabotage
        ;

    PlayerControl FlameTransferTarget; // 燃やそうとしているプレイヤー
                                       // いない場合null

    float TransferTime; // 燃やそうと待っている時間
                        // 誰も燃やしていない場合-5f


    Dictionary<byte, float> FlamePlayers; // 燃やしたプレイヤーDict
                                          // Id, 燃やされてから経過した時間
                                          // 死んだらDictから消す

    Dictionary<byte, float> ContactPlayers; // 燃やしたプレイヤーに接触したプレイヤーのDict
                                            // Id, 接触時間
                                            // 燃えたら消して、FlamePlayersの方に追加する

    Dictionary<byte, (byte, string, string, string, string, string)> PlayerOutfits; // プレイヤーの外観保存用Dict
                                                                                    // 左から、Id, ColorId, HatId, Name, PetId, SkinId, VisorId.

    public static List<byte> FlamePlayersPublic;

    byte count; // アビリティ使用回数

    private static void SetupOptionItem()
    {
        KillCD = KillCdOpt(RoleInfo, 10);

        FlameCooldown = SkillCdOpt(RoleInfo, 11, Opts.FlameCooldown, 35);

        FlameTransferTime = FloatOptionItem.Create(RoleInfo, 12, Opts.FlameTransferTime, new(0f, 10f, 0.1f), 3f, false).SetValueFormat(OptionFormat.Seconds);

        FlameContactTime = FloatOptionItem.Create(RoleInfo, 13, Opts.FlameContactTime, new(0f, 10f, 0.1f), 4.5f, false).SetValueFormat(OptionFormat.Seconds);

        FlameContactRadius = FloatOptionItem.Create(RoleInfo, 14, Opts.FlameContactRadius, new(0f, 2f, 0.1f), 0.8f, false).SetValueFormat(OptionFormat.Multiplier);

        FlameDuration = DurationOpt(RoleInfo, 15, Opts.FlameDuration, 6);

        MaxFlamesCount = SkillMaximumCountsOpt_Game(RoleInfo, 16, 2);

        CanVent = BoolOpt(RoleInfo, 17, GeneralOption.CanVent, true);

        CanUseSabotage = BoolOpt(RoleInfo, 18, GeneralOption.CanUseSabotage, false);
    }

    public float CalculateKillCooldown() => KillCD.GetFloat();
    public bool CanUseSabotageButton() => CanUseSabotage.GetBool();
    public override bool CanClickUseVentButton => CanVent.GetBool();
    public override void ApplyGameOptions(IGameOptions opt)
    {
        if (count <= 0)
            AURoleOptions.PhantomCooldown = 255f;
        else if (FlameTransferTarget == null)
            AURoleOptions.PhantomCooldown = FlameCooldown.GetFloat();
        else
            AURoleOptions.PhantomCooldown = FlameTransferTime.GetFloat();
    }

    // ------------------------------------------------------------ //

    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        AdjustKillCooldown = false;
        ResetCooldown = false;
        var target = Player.GetKillTarget(true);
        if (target == null) return;
        AdjustKillCooldown = true;
        ResetCooldown = true;

        if (count <= 0) return;

        FlameTransferTarget = target;
        TransferTime = FlameTransferTime.GetFloat();
        _ = new LateTask(() =>
        {
            Player.RpcResetAbilityCooldown();
            Player.RpcProtectedMurderPlayer(Player);
        }, 0.2f, "FlameKiller reset ability-cd");
    }

    private void OnFixedUpdateOthers(PlayerControl pc)
    {
        if (!AmongUsClient.Instance.AmHost) return;

        // 燃やそうとしているプレイヤーがいる
        if (pc.Is(Player) && FlameTransferTarget != null)
        {
            var target = Player.GetKillTarget(true);
            if (target == null || !FlameTransferTarget.Is(target))
            {
                FlameTransferTarget = null;
                return;
            }
            TransferTime -= Time.fixedDeltaTime;
            // 燃やせたかチェック
            if (TransferTime <= 0)
            {
                FlamePlayer(FlameTransferTarget);
                FlameTransferTarget = null;
                TransferTime = -5f;
                count--;
                Player.RpcProtectedMurderPlayer(Player);
            }
        }

        // 処理するプレイヤーが燃えている場合
        if (FlamePlayers.ContainsKey(pc.PlayerId))
        {
            // 時間を減らしていく
            FlamePlayers[pc.PlayerId] -= Time.fixedDeltaTime;
            if (FlamePlayers[pc.PlayerId] <= 0)
            {
                KillFlamePlayer(pc);
            }
        }

        // 炎を他プレイヤーに移す処理
        if (pc.Is(Player))
        foreach (var p in PlayerCatch.AllAlivePlayerControls)
        {
            if (FlamePlayers.ContainsKey(p.PlayerId) || p.Is(Player)) continue;
            var dis = p.GetDis(pc);
            if (dis <= FlameContactRadius.GetFloat())
            {
                // 既に登録されていれば加算
                if (!ContactPlayers.ContainsKey(p.PlayerId))
                    ContactPlayers.Add(p.PlayerId, Time.fixedDeltaTime);
                else
                {
                    ContactPlayers[p.PlayerId] += Time.fixedDeltaTime;

                    // 移せたかチェック
                    if (ContactPlayers[p.PlayerId] >= FlameContactTime.GetFloat())
                    {
                        ContactPlayers.Remove(p.PlayerId);
                        FlamePlayer(p);
                    }
                }
            }
            else if (ContactPlayers.ContainsKey(p.PlayerId))
            {
                ContactPlayers.Remove(p.PlayerId);
            }
        }
    }

    private void FlamePlayer(PlayerControl target)
    {
        if (FlamePlayers.ContainsKey(target.PlayerId)) return;
        LogInfo($"{target.GetNetworkedPlayerInfo().GetLogPlayerName()}を燃やします");
        FlamePlayers.Add(target.PlayerId, FlameDuration.GetFloat());
        FlamePlayersPublic.Add(target.PlayerId);
        var outfit = target.GetDefaultOutfit();
        PlayerOutfits.Add(target.PlayerId,
            ((byte)outfit.ColorId, outfit.HatId, outfit.PlayerName, outfit.PetId, outfit.SkinId, outfit.VisorId));
        ChangeSkin(
            target,
            6, CosmeticsLayer.EMPTY_HAT_ID, outfit.PlayerName, CosmeticsLayer.EMPTY_PET_ID, CosmeticsLayer.EMPTY_SKIN_ID, CosmeticsLayer.EMPTY_VISOR_ID
            );
        UtilsNotifyRoles.NotifyRoles(true, true, false, PlayerCatch.AllPlayerControls.ToArray());

        achievements[0].states++;
        if (achievements[0].states >= achievements[0].step) Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[0]);

        if (target.GetCustomRole().IsImpostor()) Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[1]);
    }

    private void KillFlamePlayer(PlayerControl target)
    {
        LogInfo($"{target.GetNetworkedPlayerInfo().GetLogPlayerName()}が焼死");
        FlamePlayers.Remove(target.PlayerId);
        FlamePlayersPublic.Remove(target.PlayerId);
        UtilsNotifyRoles.NotifyRoles(ForceLoop: true);
        ChangeSkin(target,
            PlayerOutfits[target.PlayerId].Item1, PlayerOutfits[target.PlayerId].Item2, PlayerOutfits[target.PlayerId].Item3, PlayerOutfits[target.PlayerId].Item4, PlayerOutfits[target.PlayerId].Item5, PlayerOutfits[target.PlayerId].Item6
            );
        PlayerOutfits.Remove(target.PlayerId);
        target.Suicide(target, CustomDeathReason.Burned); // 死因もつけよう
    }

    private void CancelFlamePlayer(PlayerControl target)
    {
        LogInfo($"{target.GetNetworkedPlayerInfo().GetLogPlayerName()}: 消火");
        FlamePlayers.Remove(target.PlayerId);
        FlamePlayersPublic.Remove(target.PlayerId);
        UtilsNotifyRoles.NotifyRoles(ForceLoop: true);
        ChangeSkin(target,
            PlayerOutfits[target.PlayerId].Item1, PlayerOutfits[target.PlayerId].Item2, PlayerOutfits[target.PlayerId].Item3, PlayerOutfits[target.PlayerId].Item4, PlayerOutfits[target.PlayerId].Item5, PlayerOutfits[target.PlayerId].Item6
            );
        PlayerOutfits.Remove(target.PlayerId);
    }

    public override void OnLeftPlayer(PC player)
    {
        if (FlamePlayers.ContainsKey(player.PlayerId)) CancelFlamePlayer(player);
    }

    private void ChangeSkin(PlayerControl target, byte colorId, string hatId, string name, string petId, string skinId, string visorId)
    {
        var sender = CustomRpcSender.Create(name: $"FlameKiller.RpcSetSkin({target.Data.GetLogPlayerName()})");

        target.SetColor(colorId);
        sender.AutoStartRpc(target.NetId, (byte)RpcCalls.SetColor)
            .Write(target.Data.NetId)
            .Write(colorId)
            .EndRpc();

        target.SetHat(hatId, colorId);

        sender.AutoStartRpc(target.NetId, (byte)RpcCalls.SetHatStr)
            .Write(hatId)
            .Write(target.GetNextRpcSequenceId(RpcCalls.SetHatStr))
            .EndRpc();

        target.SetSkin(skinId, colorId);

        sender.AutoStartRpc(target.NetId, (byte)RpcCalls.SetSkinStr)
            .Write(skinId)
            .Write(target.GetNextRpcSequenceId(RpcCalls.SetSkinStr))
            .EndRpc();

        target.SetVisor(visorId, colorId);

        sender.AutoStartRpc(target.NetId, (byte)RpcCalls.SetVisorStr)
            .Write(visorId)
            .Write(target.GetNextRpcSequenceId(RpcCalls.SetVisorStr))
            .EndRpc();

        target.SetPet(petId, colorId);

        sender.AutoStartRpc(target.NetId, (byte)RpcCalls.SetPetStr)
            .Write(petId)
            .Write(target.GetNextRpcSequenceId(RpcCalls.SetPetStr))
            .EndRpc();

        sender.SendMessage();

        _ = new LateTask(() =>
        UtilsNotifyRoles.NotifyRoles(ForceLoop: true)
        , 0.2f, "FlameKiller NotifyRoles");
    }

    public override bool NotifyRolesCheckOtherName => true;

    public override void OnStartMeeting()
    {
        var targetIds = FlamePlayers.Keys.ToList();

        foreach (var id in targetIds)
        {
            var target = id.GetPlayerControl();
            if (target == null) continue;

            KillFlamePlayer(target);
        }


        FlamePlayers.Clear();
        FlamePlayersPublic.Clear();
        ContactPlayers.Clear();
    }

    private string GetLowerTextOthers(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
    {
        return FlamePlayers?.ContainsKey((seen ?? seer).PlayerId) == true ? "<color=#ff0000>▲</color>" : "";
    }

    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        return (seen ?? seer).Is(Player) ? $" [{count}]" : "";
    }

    public override string GetAbilityButtonText() => "FlameKillerAbilitytext".GetString();
    public override bool OverrideAbilityButton(out string text)
    {
        text = "Shema.FlameKiller_Ability";
        return true;
    }

    public static Dictionary<int, Achievement> achievements = new();
    [Attributes.DelayPluginModuleInitializer]
    public static void Load()
    {
        var a1 = new Achievement(RoleInfo, 0, 10, 0, Difficulty.Bronze);
        var a2 = new Achievement(RoleInfo, 1, 0, 0, Difficulty.Silver);
        achievements.Add(0, a1);
        achievements.Add(1, a2);
    }
}
