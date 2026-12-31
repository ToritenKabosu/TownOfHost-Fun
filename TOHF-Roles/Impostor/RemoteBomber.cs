using System.Collections.Generic;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using UnityEngine;

namespace TownOfHost.Roles.Impostor;

public sealed class RemoteBomber : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(RemoteBomber),
            player => new RemoteBomber(player),
            CustomRoles.RemoteBomber,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            10000400,
            SetupOptionItem,
            "rb",
            OptionSort: (3, 204),
            isTohfRole: true
        );
    public RemoteBomber(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        notification = 0;
        BombMode = false;
        count = 0;
    }

    enum Opts
    {
        PlantCooldown,
        BombRadius,
        BombCooldown,
        NotifyExplodedForEveryone
    }

    static OptionItem PlantCooldown;
    static OptionItem BombRadius;
    static OptionItem BombCooldown;
    static OptionItem OneGameMaximumSkillUsages;
    static OptionItem NotifyExplodedForEveryone;
    static OptionItem CanUseSabotage;

    byte notification; // 通知中か
    bool BombMode; // 爆破モードかどうか
    Vector2 BombPosition; // 爆弾の位置
    byte count;

    private static void SetupOptionItem()
    {
        PlantCooldown = IntegerOptionItem.Create(RoleInfo, 10, Opts.PlantCooldown, new(0, 60, 5), 5, false)
            .SetValueFormat(OptionFormat.Seconds);

        BombCooldown = IntegerOptionItem.Create(RoleInfo, 11, Opts.BombCooldown, new(0, 60, 5), 35, false)
            .SetValueFormat(OptionFormat.Seconds);

        BombRadius = FloatOptionItem.Create(RoleInfo, 12, Opts.BombRadius, new(0.2f, 3f, 0.2f), 1.6f, false)
            .SetValueFormat(OptionFormat.Multiplier);

        OneGameMaximumSkillUsages = UtilsF.SkillMaximumCountsOpt_Game(RoleInfo, 13, 2);

        NotifyExplodedForEveryone = UtilsF.BoolOpt(RoleInfo, 14, Opts.NotifyExplodedForEveryone, false);

        CanUseSabotage = UtilsF.BoolOpt(RoleInfo, 15, GeneralOption.CanUseSabotage, false);
    }

    public override string GetAbilityButtonText() => GetString("RemoteBomberAbilitytext");

    public bool CanUseSabotageButton() => CanUseSabotage.GetBool();
    public override bool OnInvokeSabotage(SystemTypes systemType) => CanUseSabotage.GetBool();

    public override void OnStartMeeting()
    {
        // 会議で不発のまま消えた爆弾は使用回数に含めない
        if (BombMode && count > 0) count--;
        BombMode = false;
        BombPosition = Vector2.zero; // 爆弾の位置を変える
    }

    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.PhantomCooldown = BombMode ? BombCooldown.GetFloat() : PlantCooldown.GetFloat();
    }

    public void OnClick(ref bool resetkillcooldown, ref bool? fall)
    {
        if (count >= OneGameMaximumSkillUsages.GetInt() && BombMode == false) return;
        if (BombMode == false) // 設置モードなら
        {
            count++;
            AURoleOptions.PhantomCooldown = BombCooldown.GetFloat();
            notification = 1;
            UtilsNotifyRoles.NotifyRoles(ForceLoop: false, SpecifySeer: Player);
            // 爆弾設置
            BombMode = true;
            BombPosition = Player.GetPos();
            LogInfo($"{Player.GetRealName()}が{BombPosition}に爆弾を設置");

            UtilsGameLog.AddGameLog("BombPlant", string.Format("GameLog.BombPlant".GetString(), Player.GetShipRoomName()));

            _ = new LateTask(() =>
            {
                notification = 0;
                UtilsNotifyRoles.NotifyRoles(ForceLoop: false, SpecifySeer: Player);

            }, 3f, "RemoteBomberTuutikaizyo");
        }
        else
        {
            AURoleOptions.PhantomCooldown = PlantCooldown.GetFloat();
            notification = 2;
            UtilsNotifyRoles.NotifyRoles(ForceLoop: false, SpecifySeer: Player);
            LogInfo($"{Player.GetRealName()}が爆弾を爆破");

            bool killed = false;

            foreach (PlayerControl target in PlayerCatch.AllAlivePlayerControls)
            {
                if (target.PlayerId == Player.PlayerId) continue; // 除外プレイヤーとキラーはキルしない
                Vector2 targetPos = target.GetPos();
                float dis = Vector2.Distance(BombPosition, targetPos); // 距離を計算
                if (dis > BombRadius.GetFloat()) continue; // 範囲外にいるならスキップ
                if (!target.CheckIfCanKill()) continue;

                Player.Suicide(target, CustomDeathReason.Explosion);

                UtilsGameLog.AddGameLog("Explosion", string.Format("GameLog.RemoteBomberExplosion".GetString(), Utils.GetPlayerColor(target, true)));
                killed = true;

                if (target.GetCustomRole().IsImpostor())
                    Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[2]);

                LogInfo($"{target.GetRealName()}を巻き込んだ");
            }
            if (killed)
            {
                UtilsGameLog.AddGameLogsub($"\n\t⇐ {Utils.GetPlayerColor(Player, true)}");

                Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[1]);
            }
            else Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[0]);

            Player.KillFlash();
            BombMode = false;
            BombPosition = SharedVector.offMap;

            _ = new LateTask(() =>
            {
                notification = 0;
                UtilsNotifyRoles.NotifyRoles(ForceLoop: false, SpecifySeer: Player);

            }, 3f, "RemoteBomberTuutikaizyo");
        }
    }

    public override string GetLowerText(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
    {
        seen ??= seer;
        var prefix = isForHud ? "" : "<size=50%>";
        var sb = new System.Text.StringBuilder(prefix);
        if (Is(seer))
        {
            if (BombMode == false && !isForMeeting) // 設置モードなら
            {
                sb.AppendLine(GetString("BombPlant"));
            }
            if (BombMode == true && !isForMeeting) // 爆破モードなら
            {
                sb.AppendLine(GetString("BombExplosion"));
            }
            else if (!GameStates.CalledMeeting && notification == 1)
            {
                sb.AppendLine(GetString("BombExplosion"));
            }
        }
        if ((Is(seer) || NotifyExplodedForEveryone.GetBool()) && !GameStates.CalledMeeting && notification == 2)
        {
            sb.AppendLine(GetString(Is(seer) ? "BombExploded" : "BombExplodedAsOtherPlayer"));
        }

        return sb.ToString();
    }

    public override bool GetTemporaryName(ref string name, ref bool NoMarker, bool isForMeeting, PlayerControl seer, PlayerControl seen = null)
    {
        seen ??= seer;
        if (seer == Player && Player.IsModClient() || Player.IsLocalPlayer()) return false;

        return false;
    }

    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        if (BombMode && Is(seer) && seen == null)
            return $"{(seer.GetDis(BombPosition) <= 0.5f ? "★" : seer.GetDis(BombPosition) <= BombRadius.GetFloat() ? "☆" : "")} [{OneGameMaximumSkillUsages.GetInt() - count}]";
        return "";
    }

    public override string GetProgressText(bool comms = false, bool GameLog = false)
        => Utils.ColorString(OneGameMaximumSkillUsages.GetInt() - count != 0 ? Color.cyan : Color.gray, $"({OneGameMaximumSkillUsages.GetInt() - count})");

    public override bool OverrideAbilityButton(out string text)
    {
        text = $"Shema.RemoteBomber_Ability{(!BombMode ? '2' : '1')}";
        return true;
    }

    public static Dictionary<int, Achievement> achievements = new();
    [Attributes.DelayPluginModuleInitializer]
    public static void Load()
    {
        var a1 = new Achievement(RoleInfo, 0, 0, 0, Difficulty.Bronze);
        var a2 = new Achievement(RoleInfo, 1, 0, 0, Difficulty.Silver);
        var a3 = new Achievement(RoleInfo, 2, 0, 0, Difficulty.Silver);
        achievements.Add(0, a1);
        achievements.Add(1, a2);
        achievements.Add(2, a3);
    }
}