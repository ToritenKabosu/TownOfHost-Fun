using System.Collections.Generic;
using System.Text;
using AmongUs.GameOptions;
using Hazel;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using UnityEngine;

namespace TownOfHost.Roles.Impostor;

public sealed class Chauffeur : RoleBase, IImpostor, IUsePhantomButton, IKiller
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Chauffeur),
            player => new Chauffeur(player),
            CustomRoles.Chauffeur,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            10000100,
            SetupOptionItem,
            "cr",
            OptionSort: (3, 202),
            isTohfRole: true
        );
    public Chauffeur(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        DriveDuration = 0;
        deathreason = ChauffeurChangeDeathReason.GetBool() ? CustomDeathReason.RunOver : CustomDeathReason.Kill;
        KillCount = 0;
        DriveKillCount = 0;
        DriveCount = 0;
        Radius = ChauffeurRadius.GetFloat();
        DriveMode = false;
        dSpeed = Main.AllPlayerSpeed[Player.PlayerId];
        frame = 0;
        RunOverCt = 0f;
    }

    static OptionItem ChauffeurDriveCooldown; // ドライブのクールダウン
    static OptionItem ChauffeurDriveDuration; // ドライブ持続時間
    static OptionItem ChauffeurDriveSpeed; // ドライブ時のスピード
    static OptionItem ChauffeurDriveModeUnconditionalKill; // ドライブモード中、無条件でキル
    static OptionItem ChauffeurChangeDeathReason; // 死因を変更
    static OptionItem ChauffeurDriveKillsRequired; // ドライブに必要なキル数
    static OptionItem ChauffeurMaximumNumberOfDriveTimes; // 最大ドライブ数
    static OptionItem ChauffeurMaximumKillsPerOneDrive; // 1ドライブ当たりの最大キル数
    static OptionItem ChauffeurRadius; // 轢き殺し半径
    static OptionItem ChauffeurSettingRunOverCoolTime; // 轢き殺しクールタイムを設ける
    static OptionItem ChauffeurRunOverCoolTime; // 轢き殺しクールタイム

    enum Opts
    {
        ChauffeurDriveCooldown,
        ChauffeurDriveDuration,
        ChauffeurDriveSpeed,
        ChauffeurDriveModeUnconditionalKill,
        ChauffeurChangeDeathReason,
        ChauffeurDriveKillsRequired,
        ChauffeurMaximumNumberOfDriveTimes,
        ChauffeurMaximumKillsPerOneDrive,
        ChauffeurRadius,
        ChauffeurSettingRunOverCoolTime,
        ChauffeurRunOverCoolTime,
    }

    float DriveDuration; // ドライブモードの残り時間
    CustomDeathReason deathreason; // 死因
    byte KillCount; // キル回数
    byte DriveKillCount; // ドライブモード中のキル回数
    byte DriveCount; // ドライブ回数
    float Radius; // 轢き殺し半径
    bool DriveMode; // ドライブモードかどうか
    float dSpeed; // デフォルトのスピード
    float RunOverCt; // 轢き殺しクールタイム

    byte frame; // 3フレームごとに処理を行う

    private static void SetupOptionItem()
    {
        ChauffeurDriveCooldown = IntegerOptionItem.Create(RoleInfo, 10, Opts.ChauffeurDriveCooldown, new(5, 60, 5), 35, false)
            .SetValueFormat(OptionFormat.Seconds);

        ChauffeurDriveDuration = IntegerOptionItem.Create(RoleInfo, 11, Opts.ChauffeurDriveDuration, new(2, 60, 2), 14, false)
            .SetValueFormat(OptionFormat.Seconds);

        ChauffeurDriveSpeed = FloatOptionItem.Create(RoleInfo, 12, Opts.ChauffeurDriveSpeed, new(1f, 5f, 0.2f), 2.2f, false)
            .SetValueFormat(OptionFormat.Multiplier);

        ChauffeurDriveModeUnconditionalKill = BooleanOptionItem.Create(RoleInfo, 13, Opts.ChauffeurDriveModeUnconditionalKill, false, false);

        ChauffeurChangeDeathReason = BooleanOptionItem.Create(RoleInfo, 14, Opts.ChauffeurChangeDeathReason, true, false);

        ChauffeurDriveKillsRequired = IntegerOptionItem.Create(RoleInfo, 15, Opts.ChauffeurDriveKillsRequired, new(0, 8, 1), 3, false)
            .SetValueFormat(OptionFormat.Times);

        ChauffeurMaximumNumberOfDriveTimes = IntegerOptionItem.Create(RoleInfo, 16, Opts.ChauffeurMaximumNumberOfDriveTimes, new(1, 15, 1), 2, false)
            .SetValueFormat(OptionFormat.Times);

        ChauffeurMaximumKillsPerOneDrive = IntegerOptionItem.Create(RoleInfo, 17, Opts.ChauffeurMaximumKillsPerOneDrive, new(1, 15, 1), 1, false)
            .SetValueFormat(OptionFormat.Times);

        ChauffeurRadius = FloatOptionItem.Create(RoleInfo, 18, Opts.ChauffeurRadius, new(0.2f, 3f, 0.1f), 0.8f, false)
            .SetValueFormat(OptionFormat.Multiplier);

        ChauffeurSettingRunOverCoolTime = UtilsF.BoolOpt(RoleInfo, 19, Opts.ChauffeurSettingRunOverCoolTime, false);
        ChauffeurRunOverCoolTime = UtilsF.DurationOpt(RoleInfo, 20, Opts.ChauffeurRunOverCoolTime, 10f, ChauffeurSettingRunOverCoolTime);
    }

    public void OnCheckMurderAsKiller(MurderInfo info) => KillCount++;

    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.PhantomCooldown = ChauffeurDriveCooldown.GetFloat();
    }

    public override string GetAbilityButtonText() => GetString("ChauffeurAbilitytext");

    public void OnClick(ref bool resetkillcooldown, ref bool? fall)
    {
        if (KillCount < ChauffeurDriveKillsRequired.GetInt()) // キル回数が足りないなら
        {
            fall = true;
            LogInfo($"キル回数が足りなかったよ。必要キル数: {ChauffeurDriveKillsRequired.GetInt()}");
            return;
        }
        if (DriveCount == ChauffeurMaximumNumberOfDriveTimes.GetInt()) return; // 最大ドライブ回数に達しているなら

        resetkillcooldown = true;
        _ = new LateTask(() =>
        {
            if (!GameStates.IsInTask || Player == null) return;
            AURoleOptions.PhantomCooldown = ChauffeurDriveDuration.GetFloat() + 1.5f; // クールダウン変更
            Player.RpcResetAbilityCooldown();
            DriveDuration = ChauffeurDriveDuration.GetFloat(); // 持続時間
            KillCount = 0; // キル回数をリセット
            DriveKillCount = 0; // ドライブモードのキル回数を0に
            DriveCount++; // ドライブ回数増やす

            dSpeed = Main.AllPlayerSpeed[Player.PlayerId];

            Player.RpcEventAttachSpeed(ChauffeurDriveSpeed.GetFloat(), true);

            RunOverCt = ChauffeurSettingRunOverCoolTime.GetBool() ? ChauffeurRunOverCoolTime.GetFloat() : 0f;
            DriveMode = true;
            SyncDriveMode(true);
            Player.RpcProtectedMurderPlayer(Player);

            UtilsGameLog.AddGameLog("DriveStart", string.Format("GameLog.ChauffeurDriveStart".GetString(), Utils.GetPlayerColor(Player, true)));

            LogInfo($"ドライブ開始");
        }, 0.4f, "DriveMode Start");
    }
    public override void OnFixedUpdate(PlayerControl player)
    {
        frame++;
        if (!DriveMode || !Player.IsAlive() || frame % 3 != 0) return;
        if (frame >= 252) frame = 0;

        DriveDuration -= Time.fixedDeltaTime * 3; // 持続時間を減らす
        RunOverCt -= Time.fixedDeltaTime * 3;
        // これは必要なのか。(HOSTONLY)
        if (AmongUsClient.Instance.AmHost)
        {
            if (DriveDuration > 0)
            {
                if (RunOverCt <= 0)
                {
                    var ChauffeurPos = Player.GetPos();
                    foreach (PlayerControl pc in PlayerCatch.AllAlivePlayerControls)
                    {
                        if (pc.PlayerId == Player.PlayerId) continue; // ショーファー自身はキルしない
                        Vector2 pcPos = pc.GetPos();
                        float dis = Vector2.Distance(ChauffeurPos, pcPos); // 距離を計算
                        if (dis > Radius) continue; // 範囲外にいるならスキップ

                        if (DriveKillCount == ChauffeurMaximumKillsPerOneDrive.GetInt()) continue; // 最大キル回数に達しているならスキップ
                        if (!ChauffeurDriveModeUnconditionalKill.GetBool() && !pc.CheckIfCanKill()) continue; // 無条件でキルしないかつpcがキルできないならスキップ
                        DriveKillCount++;
                        Player.Suicide(pc, deathreason);

                        if (ChauffeurSettingRunOverCoolTime.GetBool())
                            RunOverCt = ChauffeurRunOverCoolTime.GetFloat();

                        UtilsGameLog.AddGameLog("RunOver", string.Format("GameLog.ChauffeurRunOver".GetString(), Utils.GetPlayerColor(pc, true)));
                        UtilsGameLog.AddGameLogsub($"\n\t⇐ {Utils.GetPlayerColor(Player, true)}");

                        LogInfo($"{pc.GetRealName()}を轢いた");

                        if (DriveKillCount >= achievements[0].step)
                            Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[0]);
                    }
                }
            }
            else
            {
                if (Player.IsModClient())
                    Player.RpcChangeSpeed(dSpeed);
                else
                    Player.RpcChangeSpeed(dSpeed, true);

                DriveDuration = 0;
                DriveMode = false;
                SyncDriveMode(false);

                UtilsGameLog.AddGameLog("DriveEnd", string.Format("GameLog.ChauffeurDriveEnd".GetString(), Utils.GetPlayerColor(Player, true)));

                _ = new LateTask(() =>
                {
                    AURoleOptions.PhantomCooldown = ChauffeurDriveCooldown.GetFloat();
                    Player.RpcResetAbilityCooldown();
                    Player.RpcProtectedMurderPlayer(Player);
                }, 1f, "ChauffeurCooldownModosu");
            }

        }

    }
    public override void AfterMeetingTasks()
    {
        if (DriveMode)
        {
            if (Player.IsModClient())
                Player.RpcChangeSpeed(dSpeed);
            else
                Player.RpcChangeSpeed(dSpeed, true);

            DriveMode = false;
            SyncDriveMode(false);
        }
    }
    public override string GetLowerText(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
    {
        seen ??= seer;
        if (seen.PlayerId != seer.PlayerId || isForMeeting || !Player.IsAlive()) return "";

        if (!DriveMode) return isForHud ? "" : "<size=50%>" + GetString("PhantomButtonIntoDriveMode") + "</size>";
        return isForHud ? "" : "<size=50%>" + $"<size=50%>{GetString("PhantomButtonIntoCancelDriveMode")}</size>" + "</size>";
    }

    public override string GetProgressText(bool comms = false, bool GameLog = false)
    {
        var sb = new StringBuilder();

        int remainingDrives = ChauffeurMaximumNumberOfDriveTimes.GetInt() - DriveCount;
        string driveColorCode = StringHelper.ColorCode(remainingDrives != 0 ? Color.cyan : Color.gray);
        sb.Append($"<color={driveColorCode}>({remainingDrives})</color>");

        sb.Append(' ');

        if (DriveMode)
        {
            sb.Append($"<color={RoleInfo.RoleColorCode}>{{{Mathf.FloorToInt(DriveDuration)}}}</color>");
            if (RunOverCt > 0f)
            {
                sb.Append(' ');
                sb.Append($"{{{Mathf.FloorToInt(RunOverCt)}}}");
            }
            int remainingKills = ChauffeurMaximumKillsPerOneDrive.GetInt() - DriveKillCount;
            string killColorCode = StringHelper.ColorCode(remainingKills <= 0 ? Color.cyan : Color.gray);
            sb.Append($"<color={killColorCode}>|{remainingKills}|</color>");
        }
        else
        {
            string requiredKills = $"{KillCount}/{ChauffeurDriveKillsRequired.GetInt()}";
            sb.Append(Utils.ColorString(KillCount < ChauffeurDriveKillsRequired.GetInt() ? Color.gray : Color.cyan, requiredKills));
        }

        return sb.ToString();
    }

    private void SyncDriveMode(bool driveMode)
    {
        using var sender = CreateSender();
        sender.Writer.Write(driveMode);
    }

    public override void ReceiveRPC(MessageReader reader)
    {
        DriveMode = reader.ReadBoolean();
    }

    public static Dictionary<int, Achievement> achievements = new();
    [Attributes.DelayPluginModuleInitializer]
    public static void Load()
    {
        var n1 = new Achievement(RoleInfo, 0, 0, 0, Difficulty.Silver);
        achievements.Add(0, n1);
    }
}