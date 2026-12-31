using System.Collections.Generic;
using AmongUs.GameOptions;
using TownOfHost.Attributes;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using TownOfHost.Roles.Crewmate;
using UnityEngine;

namespace TownOfHost.Roles.Neutral;

internal class Jellyfish : RoleBase, ILNKiller, IUsePhantomButton, IPet, ISchrodingerCatOwner
{
    public static readonly SimpleRoleInfo RoleInfo =
    SimpleRoleInfo.Create(
        typeof(Jellyfish),
        player => new Jellyfish(player),
        CustomRoles.Jellyfish, // CustomRoles
        () => RoleTypes.Impostor, // これがベース役だぞ!!
        CustomRoleTypes.Neutral, // 陣営らしい
        10002200, // これがIdだっ!!
        SetupOptionItem,
        "jf", // 略称
        "#89c7fc",
        (8, 200),
        true,
        assignInfo: new RoleAssignInfo(CustomRoles.Jellyfish, CustomRoleTypes.Neutral),
        countType: CountTypes.Jellyfish,
        Desc: () => string.Format("JellyfishDesc".GetString(), PredationDuration.GetInt(), RequiredDevourCountForWin.GetInt()),
        introSound: () => GetIntroSound(RoleTypes.Impostor),
        isTohfRole: true
    );
    public Jellyfish(PlayerControl player)
    : base(
        RoleInfo,
        player,
        () => HasTask.False
    )
    {
        jellyfishPlayer = Player;
        predationCount = 0;
        target = null;

        CustomRoleManager.MarkOthers.Add(GetMarkOthers);
    }
    [GameModuleInitializer]
    public static void Init() => predationPlayers = new();
    public override void OnDestroy() => CustomRoleManager.MarkOthers.Remove(GetMarkOthers);
    static OptionItem PredationCooldown;
    static OptionItem PredationDuration;
    static OptionItem RequiredDevourCountForWin;
    static OptionItem CanVent;
    static OptionItem CanUseSabotage;
    static OptionItem ActiveBaitAbility;

    PlayerControl jellyfishPlayer; // staticなPlayer
    byte predationCount; // 捕食回数
    PlayerControl target;
    float[] speeds;
    static HashSet<byte> predationPlayers; // 捕食済みプレイヤー(毎ゲームInit()で再生成)

    enum Opts
    {
        PredationCooldown,
        PredationDuration,
        RequiredDevourCountForWin,
        CanVent,
        CanUseSabotage,
        ActiveBaitAbility
    }

    // TOH-K側でIUsePhantomButton.OnClickがDIM(既定実装)からabstractに変更されたため、
    // マージ前と同じ既定動作(追加処理なし)を明示実装する
    void IUsePhantomButton.OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown) { }

    private static void SetupOptionItem()
    {
        SoloWinOption.Create(RoleInfo, 9, defo: 2);

        PredationCooldown = FloatOptionItem.Create(RoleInfo, 10, Opts.PredationCooldown, new(5f, 180f, 1f), 35f, false)
            .SetValueFormat(OptionFormat.Seconds);

        PredationDuration = FloatOptionItem.Create(RoleInfo, 11, Opts.PredationDuration, new(1f, 60f, 1f), 10f, false)
            .SetValueFormat(OptionFormat.Seconds);

        RequiredDevourCountForWin = IntegerOptionItem.Create(RoleInfo, 12, Opts.RequiredDevourCountForWin, new(1, 15, 1), 4, false)
            .SetValueFormat(OptionFormat.Players);

        CanVent = BooleanOptionItem.Create(RoleInfo, 13, Opts.CanVent, true, false);

        CanUseSabotage = BooleanOptionItem.Create(RoleInfo, 14, Opts.CanUseSabotage, false, false);

        ActiveBaitAbility = UtilsF.BoolOpt(RoleInfo, 15, Opts.ActiveBaitAbility, true);

        RoleAddAddons.Create(RoleInfo, 16, CustomRoles.Jellyfish, NeutralKiller: true);
    }

    public bool CanUseSabotageButton() => CanUseSabotage.GetBool();
    public override bool OnInvokeSabotage(SystemTypes systemType) => CanUseSabotage.GetBool();
    public override bool CanClickUseVentButton => CanVent.GetBool() && target != null;
    public override bool OnEnterVent(PlayerPhysics physics, int ventId) => CanVent.GetBool() && target != null;
    public override bool CanVentMoving(PlayerPhysics physics, int ventId) => CanVent.GetBool();

    public float CalculateKillCooldown() => PredationCooldown.GetFloat(); // キルクをセット

    ISchrodingerCatOwner.TeamType ISchrodingerCatOwner.SchrodingerCatChangeTo => ISchrodingerCatOwner.TeamType.Jellyfish;
    private void Predation(PlayerControl target)
    {
        this.target = target;
        // Dellyfish...()
        LogInfo($"{target.Data?.GetLogPlayerName()}を捕食します");

        // スピード変える
        speeds = [Main.AllPlayerSpeed[target.PlayerId], Main.AllPlayerSpeed[jellyfishPlayer.PlayerId]];
        jellyfishPlayer.RpcChangeSpeed(Main.MinSpeed);
        target.RpcChangeSpeed(Main.MinSpeed);

        RPC.RpcSyncAllNetworkedPlayer();

        // ターゲットの場所にテレポート
        jellyfishPlayer.RpcSnapToForced(target.GetPos());
        // さよならペット
        var playerPet = Player.GetDefaultOutfit().PetId;
        Player.RpcSetPet(CosmeticsLayer.EMPTY_PET_ID);
        target.RpcSetPet(CosmeticsLayer.EMPTY_PET_ID);
        // 離れちゃうことがあったので
        // 遅延してから離れてたらくっ付ける
        _ = new LateTask(() =>
        {
            if (GameStates.IsMeeting || !GameStates.IsInGame || jellyfishPlayer == null || target == null || !jellyfishPlayer.IsAlive() || !target.IsAlive()) return;
            if (Player.GetPos() != target.GetPos())
                target.RpcSnapToForced(jellyfishPlayer.GetPos());
        }, 0.5f, "Jellyfish deley");

        // アビリティクールリセット
        AURoleOptions.PhantomCooldown = PredationDuration.GetFloat() + 0.999f;
        jellyfishPlayer.MarkDirtySettings();
        jellyfishPlayer.SyncSettings();
        RPC.RpcSyncAllNetworkedPlayer();
        jellyfishPlayer.RpcResetAbilityCooldown();
        jellyfishPlayer.RpcProtectedMurderPlayer(jellyfishPlayer);

        // 捕食の遅延
        _ = new LateTask(() =>
        {
            if (jellyfishPlayer == null || target == null || !jellyfishPlayer.IsAlive() || !target.IsAlive())
            {
                target?.RpcChangeSpeed(speeds[0]);
                jellyfishPlayer?.RpcChangeSpeed(speeds[1]);
                if (jellyfishPlayer != null && jellyfishPlayer.IsAlive())
                    jellyfishPlayer.SetKillCooldown(PredationCooldown.GetFloat());

                return;
            }

            if (GameStates.IsMeeting || !GameStates.IsInGame)
            {
                target.RpcChangeSpeed(speeds[0]);
                jellyfishPlayer.RpcChangeSpeed(speeds[1]);
                if (jellyfishPlayer.IsAlive())
                    jellyfishPlayer.SetKillCooldown(PredationCooldown.GetFloat());

                return;
            }

            // 遥か彼方へ飛ばす

            _ = new LateTask(() =>
            {
                if (jellyfishPlayer == null || target == null || !jellyfishPlayer.IsAlive() || !target.IsAlive())
                {
                    target?.RpcChangeSpeed(speeds[0]);
                    jellyfishPlayer?.RpcChangeSpeed(speeds[1]);
                    if (jellyfishPlayer != null && jellyfishPlayer.IsAlive())
                        jellyfishPlayer.SetKillCooldown(PredationCooldown.GetFloat());

                    return;
                }

                predationPlayers.Add(target.PlayerId);

                // 自殺させる
                target.RpcExileV2(); // これでキルできる...と思ったんだけど出来ないみたい(クラゲ視点はキルできてるのに他プレイヤーからは死んでないみたいな)
                target.SetDeathReason(CustomDeathReason.Predation);
                target.SetDead();

                // これでどうにかならないかなぁ()
                target.SyncSettings();
                target.MarkDirtySettings();
                RPC.RpcSyncAllNetworkedPlayer();

                // ペット戻す
                Player.RpcSetPet(playerPet);

                // ベイトチェック
                if (target.Is(CustomRoles.Bait) && ActiveBaitAbility.GetBool())
                {
                    _ = new LateTask(() => Player.CmdReportDeadBody(target.GetNetworkedPlayerInfo()),
                        (IRandom.Instance.Next(0, (int)Bait.OptMaxDelay.GetFloat() * 10)) * 0.1f + 0.15f + Bait.OptReportDelay.GetFloat()
                        , "Bait Self Report (Jellyfish)");
                }

                // キルフラッシュ見せる
                if (Player.IsLocalPlayer())
                    Player.ColorFlash(StringHelper.CodeColor("#89c7fc"));
                else
                    Player.KillFlash();

                _ = new LateTask(() =>
                {
                    // ここでは捕食対象が既に死亡しているため、対象の生存は見ない
                    if (jellyfishPlayer == null || !jellyfishPlayer.IsAlive())
                    {
                        target?.RpcChangeSpeed(speeds[0]);
                        jellyfishPlayer?.RpcChangeSpeed(speeds[1]);
                        if (jellyfishPlayer != null && jellyfishPlayer.IsAlive())
                            jellyfishPlayer.SetKillCooldown(PredationCooldown.GetFloat());

                        return;
                    }

                    // スピード変える
                    target.RpcChangeSpeed(speeds[0]);
                    jellyfishPlayer.RpcChangeSpeed(speeds[1]);

                    // アビリティクールリセット
                    AURoleOptions.PhantomCooldown = PredationCooldown.GetFloat();
                    jellyfishPlayer.MarkDirtySettings();
                    jellyfishPlayer.SyncSettings();
                    RPC.RpcSyncAllNetworkedPlayer();
                    jellyfishPlayer.SetKillCooldown(PredationCooldown.GetFloat());
                    jellyfishPlayer.RpcProtectedMurderPlayer(jellyfishPlayer);

                    predationCount++;
                    // 勝利チェック(捕食回数が設定値に達した)
                    if (predationCount >= RequiredDevourCountForWin.GetInt())
                    {
                        CustomWinnerHolder.ResetAndSetAndChWinner(CustomWinner.Jellyfish, jellyfishPlayer.PlayerId, false);
                    }

                    UtilsGameLog.AddGameLog("Predation", string.Format("GameLog.Predation".GetString(), Utils.GetPlayerColor(target, true)));
                    UtilsGameLog.AddGameLogsub($"\n\t⇐ {Utils.GetPlayerColor(Player, true)}");

                    Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[0]);

                }, 0.2f, "JellyfishPredationTeleport_modosu and check");
            }, 0.2f, "JellyfishPredationTeleport");

        }, PredationDuration.GetFloat(), "JellyfishPredation");
    }
    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        // 通常キルは出来ない
        info.CanKill = false;
        info.DoKill = false;

        jellyfishPlayer.SetKillCooldown(PredationDuration.GetFloat() + 1.2f);
        jellyfishPlayer.RpcProtectedMurderPlayer(jellyfishPlayer);

        Predation(info.AttemptTarget);

        return;
    }
    public string GetMarkOthers(PC seer, PC seen = null, bool isForMeeting = false)
    {
        if (!predationPlayers?.Contains((seen ?? seer).PlayerId) ?? false) return "";
        return $"<color={RoleInfo?.RoleColorCode ?? "ffffff"}>×</color>";
    }

    // アビリティボタンのテキスト変更
    public bool OverrideKillButtonText(out string text)
    {
        text = "JellyfishKillText".GetString();
        return true;
    }

    public bool OverrideKillButton(out string text)
    {
        text = "Kurage.Jellyfish_Ability";
        return true;
    }

    public override void OnMurderPlayerAsTarget(MurderInfo info)
    {
        if (target is null) return;
        target.RpcChangeSpeed(speeds[0]);
        jellyfishPlayer.RpcChangeSpeed(speeds[1]);

        Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[1]);
    }

    public override string GetProgressText(bool comms = false, bool GameLog = false)
    {
        var rest = RequiredDevourCountForWin.GetInt() - predationCount;
        bool canWin = rest == 0;
        return Utils.ColorString(canWin ? Color.yellow : Color.gray, $"({rest}/{RequiredDevourCountForWin.GetInt()})");
    }

    public void OnPetButton(PlayerControl player)
    {
        if (target is null) return;
        player.SetPetPosition(new(player.GetX() + 0.6f, player.GetY() - 0.1f));
        LogInfo("ペットの位置を変更(OnPetButton)");
    }

    public static Dictionary<int, Achievement> achievements = new();
    [Attributes.DelayPluginModuleInitializer]
    public static void Load()
    {
        var a1 = new Achievement(RoleInfo, 0, 0, 0, Difficulty.Bronze);
        var a2 = new Achievement(RoleInfo, 1, 0, 0, Difficulty.Silver);
        achievements.Add(0, a1);
        achievements.Add(1, a2);
    }
}