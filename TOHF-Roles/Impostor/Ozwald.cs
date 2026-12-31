// 考案: ごまさん
using System.Collections.Generic;
using System.Linq;
using System.Text;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using UnityEngine;

namespace TownOfHost.Roles.Impostor;

public sealed class Ozwald : RoleBase, IImpostor, IDoubleTrigger, IUsePhantomButton
    , IResetterAid
{
    public void OnReset(PlayerControl pc)
    {
        if (Crewmate.Resetter.canResets[(int)IResetterAid.ConvertResetRoles(RoleInfo.RoleName)])
        {
            BoundPlayers.Remove(pc.PlayerId);
            if (UnbindDays.Count > 0) UnbindDays.Remove(pc.PlayerId);
            LogInfo("リセッターのリセット");
        }
    }

    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Ozwald),
            player => new Ozwald(player),
            CustomRoles.Ozwald,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            10007500,
            SetupOptionItem,
            "oz",
            isDesyncImpostorDynamic: () => CanBindImpostors.GetBool(),
            OptionSort: (3, 206),
            isTohfRole: true,
            Desc: () => string.Format("OzwaldDesc".GetString(), BindDuration.GetFloat(), MaxLinkDistance.GetFloat(), AnnihilationWidthTwoPlayers.GetFloat(), AutoUnbind.GetBool() ? string.Format("OzwaldUnbindRoot".GetString(), BindsExpireAutomatically.GetInt()) : "", ShowArrowToOzwaldOnDiscovery.GetBool() ? string.Format("OzwaldScarletChainArrow".GetString(), ArrowDisplayDuration.GetFloat()) : ""),
            from: From.RespectSuperNewRoles
            );

    public Ozwald(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        BoundPlayers = new();
        UnbindDays = new();
        annihilationCount = (byte)MaxAnnihilations.GetInt();
        if (annihilationCount == 0) annihilationCount = 255;
        annihilationUsed = false;

        CustomRoleManager.MarkOthers.Add(GetMarkOthers);
        CustomRoleManager.LowerOthers.Add(GetLowerTextOthers);
        arrowDuration = float.MinValue;
        ScarletChains = new();
        lowerDuration = 0f;
    }

    public class TimerInfo
    {
        public byte TargetId;
        public float Timer;
        public TimerInfo(byte targetId, float timer)
        {
            TargetId = targetId;
            Timer = timer;
        }
    }

    List<byte> BoundPlayers;
    Dictionary<byte, byte> UnbindDays;
    TimerInfo TargetInfo;
    byte annihilationCount;
    bool annihilationUsed; // 1ターン一回のみ
    // 紅い鎖
    float arrowDuration;
    HashSet<byte> ScarletChains;
    float lowerDuration;

    static OptionItem BindCooldown,
        BindDuration,
        BindDistance,
        MaxBoundPlayers,
        CanBindImpostors,
        AutoUnbind,
        BindsExpireAutomatically,
        AnnihilateCooldown,
        MaxAnnihilations,
        AnnihilateExcludeOzwald,
        AnnihilateExcludeImpostor,
        AnnihilateExcludeMadmate,
        MaxLinkDistance,
        DistanceBonusPerLink,
        AnnihilationWidthTwoPlayers,
        ShowArrowToOzwaldOnDiscovery,
        ArrowDisplayDuration
        ;

    enum Opts
    {
        BindCooldown,
        BindDuration,
        BindDistance,
        MaxBoundPlayers,
        CanBindImpostors,
        AutoUnbind,
        BindsExpireAutomatically,
        AnnihilateCooldown,
        MaxAnnihilations,
        AnnihilateExcludeOzwald,
        AnnihilateExcludeImpostor,
        AnnihilateExcludeMadmate,
        MaxLinkDistance,
        DistanceBonusPerLink,
        AnnihilationWidthTwoPlayers,
        ShowArrowToOzwaldOnDiscovery,
        ArrowDisplayDuration
    }

    private static void SetupOptionItem()
    {
        BindCooldown = UtilsF.SkillCdOpt(RoleInfo, 11, Opts.BindCooldown, 30);

        BindDuration = FloatOptionItem.Create(RoleInfo, 12, Opts.BindDuration, new(0.5f, 10f, 0.5f), 3f, false).SetValueFormat(OptionFormat.Seconds);

        BindDistance = FloatOptionItem.Create(RoleInfo, 13, Opts.BindDistance, new(1.25f, 5f, 0.25f), 1.75f, false).SetValueFormat(OptionFormat.Multiplier);

        MaxBoundPlayers = IntegerOptionItem.Create(RoleInfo, 14, Opts.MaxBoundPlayers, new(2, 15, 1), 4, false).SetValueFormat(OptionFormat.Players);

        CanBindImpostors = UtilsF.BoolOpt(RoleInfo, 15, Opts.CanBindImpostors, false);

        AutoUnbind = UtilsF.BoolOpt(RoleInfo, 16, Opts.AutoUnbind, true);

        BindsExpireAutomatically = IntegerOptionItem.Create(RoleInfo, 17, Opts.BindsExpireAutomatically, new(1, 8, 1), 2, false, parent: AutoUnbind).SetValueFormat(OptionFormat.day);

        AnnihilateCooldown = UtilsF.SkillCdOpt(RoleInfo, 18, Opts.AnnihilateCooldown, 40);

        MaxAnnihilations = UtilsF.CountOpt(RoleInfo, 19, Opts.MaxAnnihilations, 2).SetZeroNotation(OptionZeroNotation.Infinity);

        AnnihilateExcludeOzwald = UtilsF.BoolOpt(RoleInfo, 20, Opts.AnnihilateExcludeOzwald, true);

        AnnihilateExcludeImpostor = UtilsF.BoolOpt(RoleInfo, 21, Opts.AnnihilateExcludeImpostor, false);

        AnnihilateExcludeMadmate = UtilsF.BoolOpt(RoleInfo, 22, Opts.AnnihilateExcludeMadmate, false);

        MaxLinkDistance = FloatOptionItem.Create(RoleInfo, 23, Opts.MaxLinkDistance, new(0.5f, 10f, 0.5f), 2f, false).SetValueFormat(OptionFormat.Multiplier);

        DistanceBonusPerLink = FloatOptionItem.Create(RoleInfo, 24, Opts.DistanceBonusPerLink, new(0f, 10f, 0.1f), 0.2f, false).SetValueFormat(OptionFormat.Multiplier);

        AnnihilationWidthTwoPlayers = FloatOptionItem.Create(RoleInfo, 25, Opts.AnnihilationWidthTwoPlayers, new(0.1f, 1f, 0.1f), 0.2f, false).SetValueFormat(OptionFormat.Multiplier);

        ShowArrowToOzwaldOnDiscovery = UtilsF.BoolOpt(RoleInfo, 26, Opts.ShowArrowToOzwaldOnDiscovery, true);

        ArrowDisplayDuration = UtilsF.DurationOpt(RoleInfo, 27, Opts.ArrowDisplayDuration, 3, ShowArrowToOzwaldOnDiscovery);
    }

    // 登録
    public override void StartGameTasks()
    {
        DoubleTrigger.AddDoubleTrigger(Player);
        Player.AddDoubleTrigger();
    }

    public override void Add()
    {
        DoubleTrigger.AddDoubleTrigger(Player);
        Player.AddDoubleTrigger();
    }

    // 設定
    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.PhantomCooldown = AnnihilateCooldown.GetFloat();
    }
    public float CalculateKillCooldown() => BindCooldown.GetFloat();

    // 名前変更
    public override string GetProgressText(bool comms = false, bool GameLog = false)
    {
        var maxAnni = MaxAnnihilations.GetInt();
        var anniText = maxAnni == 0
            ? "Anni:∞"
            : $"Anni:{maxAnni - annihilationCount}/{maxAnni}";
        return Utils.ColorString(BoundPlayers.Count >= MaxBoundPlayers.GetInt() ? Color.red : (BoundPlayers.Count <= 1 ? Color.gray : Color.cyan), $"Bind:{BoundPlayers.Count}/{MaxBoundPlayers.GetInt()}")
            + "<color=#ffffff>|</color>" + Utils.ColorString(BoundPlayers.Count <= 0 || (maxAnni > 0 && annihilationCount <= 0) || annihilationUsed ? Color.gray : Color.cyan, anniText);
    }
    public string GetMarkOthers(PC seer, PC seen = null, bool isForMeeting = false)
    {
        if (Is(seer) && seen != null && BoundPlayers.Contains(seen.PlayerId)) return "¤";
        else if (ShowArrowToOzwaldOnDiscovery.GetBool())
        {
            if (arrowDuration <= 0f || seen != null || !seer.Is(CustomRoles.ScarletChain)) return string.Empty;
            else
            {
                var arrow = TargetArrow.GetArrows(seer, Player.PlayerId);
                if (arrow == null) return string.Empty;
                return arrow;
            }
        }
        return string.Empty;
    }
    public string GetLowerTextOthers(PC seer, PC seen = null, bool isForMeeting = false, bool isForHud = false)
    {
        if (seen != null) return "";
        if (Is(seer))
        {
            StringBuilder sb = new(isForHud ? "" : "<size=50%>");
            if (BoundPlayers.Count < MaxBoundPlayers.GetInt()) sb.Append("OzwaldSingleClickToBindPlayer".GetString());
            sb.Append("OzwaldDoubleClickToKillPlayer".GetString());
            if (!annihilationUsed && annihilationCount > 0 && BoundPlayers.Count > 1) sb.Append((BoundPlayers.Count == 2 ? "OzwaldOneClickToAnnihilationTwo" : "OzwaldOneClickToAnnihilation").GetString());
            sb.Append("</size>");
            return sb.ToString();
        }
        else if (lowerDuration > 0f) return isForHud ? "" : "<size=50%>" + "ScarletChainLowerText".GetString() + "</size>";
        return string.Empty;
    }
    // その他
    public override void OnStartMeeting()
    {
        if (ScarletChains.Count > 0)
        {
            foreach (var scarletChainId in ScarletChains)
            {
                Utils.SendMessage(UtilsShowOption.GetAddonsHelp(CustomRoles.ScarletChain), scarletChainId);
            }
        }
    }
    public override void AfterMeetingTasks()
    {
        if (ScarletChains.Count > 0)
        {
            foreach (var scarletChainId in ScarletChains)
            {
                var scarletChain = scarletChainId.GetPlayerControl();
                scarletChain.GetState()?.RemoveSubRole(CustomRoles.ScarletChain);
            }
            UtilsNotifyRoles.NotifyRoles();

            ScarletChains.Clear();
        }
        if (UnbindDays.Count > 0)
        {
            foreach (var key in UnbindDays.Keys.ToList())
            {
                UnbindDays[key] -= 1;
                if (UnbindDays[key] <= 0)
                {
                    BoundPlayers.Remove(key);
                    UnbindDays.Remove(key);
                }
            }
        }
        annihilationUsed = false;
    }
    public bool OverrideKillButtonText(out string text)
    {
        text = "OzwaldKillText".GetString();
        return true;
    }
    public override string GetAbilityButtonText() => "OzwaldAbilityText".GetString();

    // 「繋ぐ」処理
    public bool SingleAction(PC killer, PC target)
    {
        if (BoundPlayers.Count >= MaxBoundPlayers.GetInt()) return false;
        if (!CanBindImpostors.GetBool() && target.GetCustomRole().IsImpostor()) return false;
        if (annihilationCount <= 0) return false;

        killer.SetKillCooldown(BindDuration.GetFloat());
        killer.RpcProtectedMurderPlayer();
        if (!BoundPlayers.Contains(target.PlayerId) && TargetInfo == null)
        {
            LogInfo($"「繋ぐ」開始: {target.GetNetworkedPlayerInfo().GetLogPlayerName()}");
            TargetInfo = new(target.PlayerId, 0f);
            UtilsNotifyRoles.NotifyRoles(SpecifySeer: killer);
        }
        return false;
    }

    public bool DoubleAction(PC killer, PC target) => !target.GetCustomRole().IsImpostor();
    public override void OnFixedUpdate(PC player)
    {
        if (!AmongUsClient.Instance.AmHost) return;
        if (GameStates.IsInTask)
        {
            // 死んだ人は削除
            if (BoundPlayers.Count > 0)
            {
                BoundPlayers.RemoveAll(id => id.GetPlayerControl() == null || !id.GetPlayerControl().IsAlive());
            }
            // 誰かを繋いでいる最中なら
            if (TargetInfo != null)
            {
                if (!Player.IsAlive())
                {
                    TargetInfo = null;
                    UtilsNotifyRoles.NotifyRoles(SpecifySeer: Player);
                }
                else
                {
                    var target = PlayerCatch.GetPlayerById(TargetInfo.TargetId); // 繋げられる人
                    var time = TargetInfo.Timer; // 繋げるのにかかった時間
                    if (target == null || !target.IsAlive())
                    {
                        TargetInfo = null;
                    }
                    else if (annihilationCount <= 0)
                    {
                        LogInfo($"「繋ぐ」キャンセル: {target.GetNetworkedPlayerInfo().GetLogPlayerName()}");
                        TargetInfo = null;
                        UtilsNotifyRoles.NotifyRoles(SpecifySeer: Player);
                        Player.SetKillCooldown(0.1f, force: true);
                    }
                    else if (time >= BindDuration.GetFloat()) // 繋げる完了したとき
                    {
                        LogInfo($"「繋ぐ」完了: {target.GetNetworkedPlayerInfo().GetLogPlayerName()}");
                        Player.SetKillCooldown();
                        Player.RpcProtectedMurderPlayer();
                        Player.RpcProtectedMurderPlayer(Player, target);
                        TargetInfo = null; // Tupleから削除
                        BoundPlayers.Add(target.PlayerId); // Listに追加
                        if (AutoUnbind.GetBool()) UnbindDays.Add(target.PlayerId, (byte)BindsExpireAutomatically.GetInt());
                        UtilsGameLog.AddGameLog("Ozwald", string.Format(GetString("GameLog.OzwaldBoundPlayer"), target.GetNetworkedPlayerInfo().GetLogPlayerName(), target.GetPlayerColor(), Player.GetNetworkedPlayerInfo().GetLogPlayerName(), Player.GetPlayerColor()));
                        UtilsNotifyRoles.NotifyRoles();//名前変更

                        Player.RpcResetAbilityCooldown(Sync: true);
                    }
                    else // 時間をカウント or Tuple削除
                    {
                        float dis;
                        dis = Player.GetDis(target); // 距離を出す
                        if (dis <= BindDistance.GetFloat()) // 一定の距離にターゲットがいるならば時間をカウント
                        {
                            TargetInfo.Timer += Time.fixedDeltaTime;
                        }
                        else // それ以外は削除
                        {
                            LogInfo($"「繋ぐ」キャンセル: {target.GetNetworkedPlayerInfo().GetLogPlayerName()}");
                            TargetInfo = null;
                            UtilsNotifyRoles.NotifyRoles(SpecifySeer: Player);
                            Player.SetKillCooldown(0.1f, force: true);
                        }
                    }
                }
            }
        }
        // 紅い鎖の矢印処理
        if (arrowDuration > 0f)
        {
            if (GameStates.CalledMeeting) arrowDuration = 0f;
            else
            {
                arrowDuration -= Time.fixedDeltaTime;
                if (arrowDuration <= 0f)
                {
                    arrowDuration = 0f;
                    foreach (var scarletChainId in ScarletChains)
                    {
                        TargetArrow.Remove(scarletChainId, Player.PlayerId);
                    }
                }
            }
        }
        // 紅い鎖のLowerText
        if (lowerDuration > 0f)
        {
            if (GameStates.IsInTask) lowerDuration -= Time.fixedDeltaTime;
            else lowerDuration = 0f;
            if (lowerDuration < 0f) lowerDuration = 0f;
        }
    }

    // 「殲滅」
    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        if (annihilationUsed)
        {
            LogInfo("今ターン既に使用済みです");
            return;
        }
        if (annihilationCount <= 0)
        {
            LogInfo("既に殲滅最大数に達しています");
            return;
        }
        if (BoundPlayers.Count <= 1)
        {
            LogInfo($"繋いだ人数が足りない!!: {BoundPlayers.Count}");
            return;
        }

        var linkDis = MaxLinkDistance.GetFloat() + DistanceBonusPerLink.GetFloat() * BoundPlayers.Count;
        // 距離制限に引っかかってないか
        if (GetMaxDistanceAmongLinkedPlayers() <= linkDis)
        {
            // キルの処理
            if (BoundPlayers.Count == 2)
            {
                // 直線の場合
                var p1 = BoundPlayers[0].GetPlayerControl();
                var p2 = BoundPlayers[1].GetPlayerControl();
                var p1pos = p1.GetPos();
                var p2pos = p2.GetPos();

                Vector2 p1p2 = p2pos - p1pos;
                foreach (var targetCandidates in PlayerCatch.AllAlivePlayerControls.Where(p => !BoundPlayers.Contains(p.PlayerId)))
                {
                    if (AnnihilateExcludeOzwald.GetBool() && Is(targetCandidates)) continue;
                    if (AnnihilateExcludeImpostor.GetBool() && targetCandidates.GetCustomRole().IsImpostor()) continue;
                    if (AnnihilateExcludeMadmate.GetBool() && targetCandidates.GetCustomRole().IsMadmate()) continue;

                    var dis = GetDis();
                    if (AnnihilationWidthTwoPlayers.GetFloat() / 2 <= dis) continue;

                    Annihiated(targetCandidates);
                    float GetDis()
                    {
                        var tcPos = targetCandidates.GetPos();
                        Vector2 a1t = tcPos - p1pos;

                        float sqLen12 = p1p2.sqrMagnitude;
                        if (sqLen12 == 0f) return (tcPos - p1pos).magnitude; // 無いとは思うけど、2人が完全に重なっている場合

                        // ターゲットが線分のどこに一番近いかを計算
                        float t = Vector2.Dot(a1t, p1p2) / sqLen12;
                        t = Mathf.Clamp01(t); // はみ出さないように0～1に制限

                        // 線分上の最も近い座標
                        Vector2 closestPoint = p1pos + p1p2 * t;
                        return (tcPos - closestPoint).magnitude;
                    }
                }
            }
            else
            {
                // 多角形の場合
                // 位置一覧を作成(いちいちらん...(?))
                List<Vector2> boundPositions = new();
                foreach (var boundPlayer in BoundPlayers)
                {
                    boundPositions.Add(boundPlayer.GetPlayerControl().GetPos());
                }
                // 多角形が交差することを防ぐため、中心からの角度で並び替える
                Vector2 center = Vector2.zero;
                foreach (var pos in boundPositions)
                {
                    center += pos;
                }
                center /= boundPositions.Count; // 重心

                // 多角形の頂点配列を作成
                Vector2[] polygon = boundPositions.OrderBy(pos => Mathf.Atan2(pos.y - center.y, pos.x - center.x)).ToArray();

                foreach (var targetCandidates in PlayerCatch.AllAlivePlayerControls.Where(p => !BoundPlayers.Contains(p.PlayerId)))
                {
                    if (AnnihilateExcludeOzwald.GetBool() && Is(targetCandidates)) continue;
                    if (AnnihilateExcludeImpostor.GetBool() && targetCandidates.GetCustomRole().IsImpostor()) continue;
                    if (AnnihilateExcludeMadmate.GetBool() && targetCandidates.GetCustomRole().IsMadmate()) continue;

                    if (!IsPointInPolygon(targetCandidates.GetPos())) continue;
                    Annihiated(targetCandidates);
                }

                bool IsPointInPolygon(Vector2 p)
                {
                    bool isInside = false;
                    int j = polygon.Length - 1;

                    for (int i = 0; i < polygon.Length; i++)
                    {
                        // ターゲットから水平に線を伸ばして、多角形の線と何回交差するかを数える
                        if (((polygon[i].y > p.y) != (polygon[j].y > p.y)) &&
                            (p.x < (polygon[j].x - polygon[i].x) * (p.y - polygon[i].y) / (polygon[j].y - polygon[i].y) + polygon[i].x))
                        {
                            isInside = !isInside;
                        }
                        j = i;
                    }
                    return isInside;
                }
            }
            if (Player.IsModClient()) RPC.PlaySound(Player.PlayerId, Sounds.KillSound);
            Player.KillFlash();
            // 「赤い鎖」処理
            foreach (var boundPlayerId in BoundPlayers)
            {
                var boundPlayer = boundPlayerId.GetPlayerControl();
                if (boundPlayer == null) continue;
                boundPlayer.RpcSetCustomRole(CustomRoles.ScarletChain);
                boundPlayer.KillFlash();
                lowerDuration = 8f;

                if (ShowArrowToOzwaldOnDiscovery.GetBool())
                {
                    TargetArrow.Add(boundPlayerId, Player.PlayerId);
                }

                ScarletChains.Add(boundPlayerId);
            }

            arrowDuration = ArrowDisplayDuration.GetFloat();
            UtilsNotifyRoles.NotifyRoles();

            // 後始末
            BoundPlayers.Clear();
            UnbindDays.Clear();
            annihilationCount--;
            annihilationUsed = true;

            void Annihiated(PC target)
            {
                Player.Suicide(target, CustomDeathReason.Annihilated);
            }
        }

        float GetMaxDistanceAmongLinkedPlayers()
        {
            float maxDistanceSq = 0f;
            for (int i = 0; i < BoundPlayers.Count; i++)
            {
                for (int j = i + 1; j < BoundPlayers.Count; j++)
                {
                    // 処理を軽くするため、平方根を計算しないsqrMagnitudeを使用
                    float distSq = (BoundPlayers[i].GetPlayerControl().GetPos() - BoundPlayers[j].GetPlayerControl().GetPos()).sqrMagnitude;
                    if (distSq > maxDistanceSq)
                    {
                        maxDistanceSq = distSq;
                    }
                }
            }
            // 実際の距離に戻してからreturn
            return Mathf.Sqrt(maxDistanceSq);
        }
    }
}

public class ScarletChain : IAddon
{
    public int Id => 10007600;
    public CustomRoles Role => CustomRoles.ScarletChain;
    public AddonType Type => AddonType.Buff;
    public string RoleMark => "¤";
    public string Command => "scc";
    public List<byte> PlayerIdList { get; set; }
}