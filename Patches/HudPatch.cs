using System;
using System.Linq;
using System.Text;
using AmongUs.GameOptions;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using HarmonyLib;
using TownOfHost.Modules.Extensions;
using TownOfHost.Patches;
using TownOfHost.Roles;
using TownOfHost.Roles.AddOns.Common;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using TownOfHost.Roles.Impostor;
using TownOfHost.Roles.Neutral;
using UnityEngine;
using static TownOfHost.Translator;

namespace TownOfHost
{
    public static class CustomButton
    {
        public static Sprite Get(string name) => UtilsSprite.LoadSprite(UtilsSprite.GetButtonPath(name), 115f);
    }

    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    class HudManagerPatch
    {
        public static int NowCallNotifyRolesCount = 0;
        public static int LastSetNameDesyncCount = 0;
        public static float TaskBattleTimer = 0.0f;
        public static TMPro.TextMeshPro LowerInfoText;
        public static TMPro.TextMeshPro GameSettings; public static AspectPosition GameSettingsAspectPos;
        private static readonly int Desat = Shader.PropertyToID("_Desat");
        // Findは重いのでキャッシュ
        private static GameObject taskDisplayC;
        private static Transform hudTaskDisplay;
        private static GameObject shadowQuad;
        private const int FindRetryFrames = 30;
        private static int lastTaskDisplaySearchFrame = -1;
        private static int lastHudTaskDisplaySearchFrame = -1;
        private static int lastShadowQuadSearchFrame = -1;
        private static CircleCollider2D localPlayerCollider;
        public static void Postfix(HudManager __instance)
        {
            if (!GameStates.IsModHost) return;
            var player = PlayerControl.LocalPlayer;
            if (player == null) return;
            // AutoPromoBotの定期更新
            if (RequestSender.Hosting && GameStates.IsOnlineGame)
            {
                RequestSender.updateCountdown -= Time.deltaTime;
                if (RequestSender.updateCountdown <= 0f)
                {
                    if (RequestSender.AllowPromotion && AmongUsClient.Instance != null && AmongUsClient.Instance.AmHost)
                    {
                        var roleCount = UtilsF.GetRoleCounts();
                        __instance.StartCoroutine(
                            RequestSender.SendUpdateRequest(new RequestSender.RequestData
                            {
                                roomCode = UtilsF.GetRoomCode(),
                                hostName = (player.Data?.PlayerName ?? "").RemoveHtmlTags(),
                                status = GameStates.IsLobby ? RequestSender.RequestStatus.InLobby : RequestSender.RequestStatus.InGame,
                                playerCount = PC.AllPlayerControls.Count,
                                maxPlayers = GameOptionsManager.Instance?.CurrentGameOptions?.MaxPlayers ?? 0,
                                role_impcount = roleCount.imp,
                                role_madcount = roleCount.mad,
                                role_crewcount = roleCount.crew,
                                role_neucount = roleCount.neu,
                                role_addoncount = roleCount.addon,
                            }).SafeWrap().WrapToIl2Cpp()
                        );
                    }
                }
            }
            //壁抜け
            if (localPlayerCollider == null) localPlayerCollider = player.GetComponent<CircleCollider2D>();
            var playerCollider = localPlayerCollider;
            if (Input.GetKeyDown(KeyCode.LeftControl))
            {
                if ((!AmongUsClient.Instance.IsGameStarted || !GameStates.IsOnlineGame || !CustomSpawnEditor.ActiveEditMode)
                    && Options.CurrentGameMode != CustomGameMode.TaskBattle
                    && player.CanMove)
                {
                    playerCollider.enabled = false;
                }
            }
            //壁抜け解除
            if (!playerCollider.enabled)
            {
                if (!Input.GetKey(KeyCode.LeftControl) || (AmongUsClient.Instance.IsGameStarted && GameStates.IsOnlineGame) || CustomSpawnEditor.ActiveEditMode)
                {
                    playerCollider.enabled = true;
                }
            }

#if DEBUG
            if (Main.DebugChatopen.Value && DebugModeManager.EnableDebugMode.GetBool())
                if (__instance.Chat)
                {
                    if (!__instance.Chat?.gameObject?.active ?? false)
                    {
                        __instance.Chat?.gameObject?.SetActive(true);
                    }
                }
#endif

            if (GameStates.IsLobby && !GameStates.IsFreePlay && !CustomSpawnEditor.ActiveEditMode && !ModdedTutorialManager.ActiveTutorialMode)
            {
                if (!GameSettings)
                {
                    GameSettings = Templates.TMPTemplate.Create("GameSettings");
                    if (DestroyableSingleton<HudManager>.Instance?.TaskPanel?.taskText?.font != null) GameSettings.font = DestroyableSingleton<HudManager>.Instance?.TaskPanel?.taskText?.font;
                    GameSettings.alignment = TMPro.TextAlignmentOptions.TopLeft;
                    GameSettings.transform.SetParent(__instance.roomTracker.transform.parent);
                    GameSettings.rectTransform.pivot = new(-0.67f, 1.13f);
                    GameSettingsAspectPos = GameSettings.gameObject.AddComponent<AspectPosition>();
                    // GameSettingsAspectPos.OnEnable(); 特に理由がないならエラーがでるので... / もし必要なら代わりにAdjustPosition()叩くと解決すると思う
                    GameSettingsAspectPos.Alignment = AspectPosition.EdgeAlignments.LeftTop;
                    GameSettingsAspectPos.DistanceFromEdge = new(-2.5f, 0, 0);
                }

                GameSettings.text = Main.ShowGameSettingsTMP.Value ? OptionShower.GetText() : "";
                GameSettings.SetOutlineColor(Color.black);
                GameSettings.SetOutlineThickness(0.13f);
                GameSettings.fontSizeMin =
                GameSettings.fontSizeMax = (TranslationController.Instance.currentLanguage.languageID == SupportedLangs.Japanese || Main.ForceJapanese.Value) ? 1.05f : 1.2f;

                var settaskPanel = GameStates.IsLobby && !GameStates.Intro && !GameStates.IsCountDown && !GameStates.InGame && GameSettingMenu.Instance && (GameSettingMenuStartPatch.ModSettingsButton?.selected ?? false);// && GameSettingMenuStartPatch.NowRoleTab is not CustomRoles.NotAssigned;
                if ((taskDisplayC == null || taskDisplayC.IsDestroyedOrNull()) && Time.frameCount - lastTaskDisplaySearchFrame >= FindRetryFrames)
                {
                    lastTaskDisplaySearchFrame = Time.frameCount;
                    taskDisplayC = GameObject.Find("c/TaskDisplay");
                }
                if (taskDisplayC != null && taskDisplayC.active != settaskPanel)
                    taskDisplayC.SetActive(settaskPanel);
                if ((hudTaskDisplay == null || hudTaskDisplay.gameObject.IsDestroyedOrNull()) && Time.frameCount - lastHudTaskDisplaySearchFrame >= FindRetryFrames)
                {
                    lastHudTaskDisplaySearchFrame = Time.frameCount;
                    hudTaskDisplay = GameObject.Find("Main Camera/Hud/TaskDisplay")?.transform;
                }
                if (hudTaskDisplay != null)
                {
                    var taskDisplayZ = settaskPanel ? -500f : 5f;
                    if (hudTaskDisplay.localPosition.z != taskDisplayZ) hudTaskDisplay.SetLocalZ(taskDisplayZ);
                }

                if (settaskPanel)
                {
                    __instance.TaskPanel?.SetTaskText("");
                }
            }
            if (GameSettings)
                GameSettings.gameObject.SetActive(GameStates.IsLobby && Main.ShowGameSettingsTMP.Value);

            //カスタムスポーン位置設定中ならキルボタン等を非表示にする
            if (GameStates.IsFreePlay && CustomSpawnEditor.ActiveEditMode)
            {
                if (shadowQuad == null || shadowQuad.IsDestroyedOrNull())
                {
                    if (Time.frameCount - lastShadowQuadSearchFrame >= FindRetryFrames)
                    {
                        lastShadowQuadSearchFrame = Time.frameCount;
                        shadowQuad = GameObject.Find("Main Camera/ShadowQuad");
                    }
                }
                if (shadowQuad != null && shadowQuad.active) shadowQuad.SetActive(false);
                __instance.ReportButton.Hide();
                __instance.ImpostorVentButton.Hide();
                __instance.KillButton.Hide();
                __instance.SabotageButton.Hide();
                __instance.AbilityButton.Show();
                __instance.AbilityButton.OverrideText(GetString("ED.SetSpawnLabel"));
                return;
            }
            //ゲーム中でなければ以下は実行されない
            if (!AmongUsClient.Instance.IsGameStarted) return;
            PlayerCatch.CountAlivePlayers();

            if (SetHudActivePatch.IsActive)
            {
                //一回けす。
                if (__instance.MatchInfoButton?.gameObject?.active is true)
                {
                    __instance.MatchInfoButton.gameObject.SetActive(false);
                }
                if (player.IsAlive())
                {
                    __instance.AdminButton?.Hide();
                    var roleClass = player.GetRoleClass();
                    if (roleClass is not null)
                    {
                        if (roleClass.HasAbility)
                        {
                            bool Visible = roleClass.CanUseAbilityButton() && GameStates.IsInTask;
                            if ((roleClass as IUsePhantomButton)?.IsPhantomRole is false && player.Data.RoleType is RoleTypes.Phantom) Visible = false;
                            __instance.AbilityButton.ToggleVisible(Visible);
                        }
                    }
                    if (Main.CustomSprite.Value && CustomButtonHud.CantJikakuIsPresent is not true && !player.Is(CustomRoles.Amnesia))
                    {
                        if (roleClass != null)
                        {
                            if (Amnesia.CheckAbility(player))
                            {
                                var killLabel = (roleClass as IKiller)?.OverrideKillButtonText(out string text) == true ? text : GetString(StringNames.KillLabel);
                                __instance.KillButton?.OverrideText(killLabel);

                                if (roleClass.HasAbility)
                                {
                                    __instance.AbilityButton?.OverrideText(roleClass.GetAbilityButtonText());
                                    __instance.ReportButton?.OverrideText(roleClass.GetReportButtonText());
                                    __instance.SabotageButton?.OverrideText(roleClass.GetSabotageButtonText());
                                    __instance.ImpostorVentButton?.OverrideText(roleClass.GetImpostorVentButtonText());
                                    if (roleClass.AllEnabledColor)
                                    {
                                        __instance.AbilityButton?.graphic.color = __instance.AbilityButton.buttonLabelText.color = Palette.EnabledColor;
                                        __instance.AbilityButton?.graphic.material.SetFloat(Desat, 0f);
                                    }
                                }

                                if ((roleClass as IPet)?.GetPetButtonText(out string ipetText) ?? false)
                                    __instance.PetButton?.OverrideText(ipetText);
                            }
                        }
                    }

                    if (player.CanUseKillButton())
                    {
                        __instance.KillButton?.ToggleVisible(/*player.IsAlive() && */GameStates.IsInTask);
                        player.Data?.Role?.CanUseKillButton = true;
                    }
                    else
                    {
                        __instance.KillButton?.SetDisabled();
                        __instance.KillButton?.ToggleVisible(false);
                    }

                    bool CanUseVent = player.CanUseImpostorVentButton();
                    __instance.ImpostorVentButton?.ToggleVisible(CanUseVent);
                    player.Data?.Role?.CanVent = CanUseVent;
                }
                else
                {
                    __instance.ReportButton?.Hide();
                    __instance.ImpostorVentButton?.Hide();
                    __instance.KillButton?.Hide();
                    if (GameStates.IsMeeting)
                    {
                        __instance.AbilityButton?.Hide();
                    }
                    else
                    {
                        __instance.AbilityButton?.Show();
                        __instance.AbilityButton?.OverrideText(GetString(StringNames.HauntAbilityName));
                    }
                }

                //バウンティハンターのターゲットテキスト
                if (LowerInfoText == null)
                {
                    LowerInfoText = UnityEngine.Object.Instantiate(__instance.TaskPanel?.taskText);
                    LowerInfoText.transform.parent = __instance.transform;
                    LowerInfoText.transform.localPosition = new Vector3(0, -2f, 0);
                    LowerInfoText.alignment = TMPro.TextAlignmentOptions.Center;
                    LowerInfoText.overflowMode = TMPro.TextOverflowModes.Overflow;
                    LowerInfoText.enableWordWrapping = false;
                    LowerInfoText.color = Palette.EnabledColor;
                    LowerInfoText.fontSizeMin = 2.0f;
                    LowerInfoText.fontSizeMax = 2.0f;
                }

                LowerInfoText.text = player.GetRoleClass()?.GetLowerText(player, isForMeeting: GameStates.IsMeeting, isForHud: true) ?? "";
                if (player.Is(CustomRoles.Amnesia)) LowerInfoText.text = "";
                if (player.GetMisidentify(out _)) LowerInfoText.text = "";

                if (TaskBattle.IsRTAMode && GameStates.IsInTask)
                {
                    LowerInfoText.enabled = true;
                    LowerInfoText.text = GetTaskBattleTimer();
                }
                if (!GameStates.IsInTask)
                    TaskBattleTimer = 0f;

                if (!AmongUsClient.Instance.IsGameStarted && AmongUsClient.Instance.NetworkMode != NetworkModes.FreePlay)
                {
                    LowerInfoText.enabled = false;
                }

#if DEBUG
                if (Main.ShowDistance.Value)
                {
                    foreach (var pc in PlayerCatch.AllPlayerControls.Where(pc => pc.PlayerId != 0))
                        LowerInfoText.text += Utils.ColorString(Palette.PlayerColors[pc.cosmetics.ColorId], $"{Vector2.Distance(PlayerControl.LocalPlayer.transform.position, pc.transform.position)}");
                }
#endif
                LowerInfoText.enabled = LowerInfoText.text != "";
            }

            if (Input.GetKeyDown(KeyCode.Y) && AmongUsClient.Instance.NetworkMode == NetworkModes.FreePlay)
            {
                __instance.ToggleMapVisible(new MapOptions()
                {
                    Mode = MapOptions.Modes.Sabotage,
                    AllowMovementWhileMapOpen = true
                });
                if (player.AmOwner)
                {
                    player.MyPhysics.inputHandler.enabled = true;
                    ConsoleJoystick.SetMode_Task();
                }
            }

            if (AmongUsClient.Instance.NetworkMode != NetworkModes.OnlineGame && Main.DebugSendAmout.Value)
            {
                if (Input.GetKeyDown(KeyCode.RightShift) && DebugModeManager.IsDebugMode)
                {
                    RepairSender.enabled = !RepairSender.enabled;
                    RepairSender.Reset();
                }
                if (RepairSender.enabled)
                {
                    if (Input.GetKeyDown(KeyCode.Alpha0)) RepairSender.Input(0);
                    if (Input.GetKeyDown(KeyCode.Alpha1)) RepairSender.Input(1);
                    if (Input.GetKeyDown(KeyCode.Alpha2)) RepairSender.Input(2);
                    if (Input.GetKeyDown(KeyCode.Alpha3)) RepairSender.Input(3);
                    if (Input.GetKeyDown(KeyCode.Alpha4)) RepairSender.Input(4);
                    if (Input.GetKeyDown(KeyCode.Alpha5)) RepairSender.Input(5);
                    if (Input.GetKeyDown(KeyCode.Alpha6)) RepairSender.Input(6);
                    if (Input.GetKeyDown(KeyCode.Alpha7)) RepairSender.Input(7);
                    if (Input.GetKeyDown(KeyCode.Alpha8)) RepairSender.Input(8);
                    if (Input.GetKeyDown(KeyCode.Alpha9)) RepairSender.Input(9);
                    if (Input.GetKeyDown(KeyCode.Return)) RepairSender.InputEnter();
                }
            }
            else RepairSender.enabled = false;
        }
        public static string GetTaskBattleTimer()
        {
            int hours = (int)TaskBattleTimer / 3600;
            int minutes = (int)TaskBattleTimer % 3600 / 60;
            int seconds = (int)TaskBattleTimer % 60;
            int milliseconds = (int)(TaskBattleTimer % 1 * 1000);

            var timer = hours > 0
                    ? $"{hours:00} : {minutes:00} : {seconds:00}.{milliseconds:000}"
                    : $"{minutes:00} : {seconds:00}.{milliseconds:000}";
            if (TaskBattle.IsAllMapMode || TaskBattle.allmapmodetimer > 0)
            {
                var x = GameStates.IsInTask ? TaskBattleTimer : 0;
                int allhours = (int)(TaskBattle.allmapmodetimer + x) / 3600;
                int allminutes = (int)(TaskBattle.allmapmodetimer + x) % 3600 / 60;
                int allseconds = (int)(TaskBattle.allmapmodetimer + x) % 60;
                int allmilliseconds = (int)((TaskBattle.allmapmodetimer + x) % 1 * 1000);
                return timer + "　<size=70%>" + (allhours > 0
                        ? $"{allhours:00} : {allminutes:00} : {allseconds:00}.{allmilliseconds:000}"
                        : $"{allminutes:00} : {allseconds:00}.{allmilliseconds:000}") + "</size>";
            }
            return timer;
        }
        public static string GetTaskBattleTimerNonRta()
        {

            var x = GameStates.IsInTask ? TaskBattleTimer : 0;
            int hours = (int)TaskBattle.timer / 3600;
            int minutes = (int)TaskBattle.timer % 3600 / 60;
            int seconds = (int)TaskBattle.timer % 60;
            int milliseconds = (int)(TaskBattle.timer % 1 * 1000);
            return "<size=70%>" + (hours > 0
                    ? $"{hours:00} : {minutes:00} : {seconds:00} : {milliseconds:000}"
                    : $"{minutes:00} : {seconds:00} : {milliseconds:000}") + "</size>";
        }
    }
    class CustomButtonHud
    {
        //カスタムぼたーん。
        public static bool? CantJikakuIsPresent;
        public static Sprite MotoKillButton = null;
        public static Sprite ImpVentButton = null;
        static bool? OldValue = null;
        [Attributes.GameModuleInitializer]
        public static void Init()
        {
            CantJikakuIsPresent = null;
        }
        public static void BottonHud(bool reset = false)
        {
            OldValue ??= Main.CustomSprite.Value;
            if (!AmongUsClient.Instance) return;
            if (!AmongUsClient.Instance.IsGameStarted) return;
            //if (!GameStates.AfterIntro) return;
            try
            {
                if (SetHudActivePatch.IsActive)
                {
                    if (!GameStates.IsModHost) return;
                    var player = PlayerControl.LocalPlayer;
                    if (player == null) return;
                    var roleClass = player.GetRoleClass();
                    var __instance = DestroyableSingleton<HudManager>.Instance;
                    var customrole = player.GetCustomRole();
                    var isalive = player.IsAlive();
                    if (!__instance || roleClass == null) return;
                    if (roleClass.HasAbility) player.Data.Role.InitializeAbilityButton();
                    //定義
                    if (MotoKillButton == null && __instance.KillButton.graphic.sprite && player.Data.RoleType is not RoleTypes.Viper) MotoKillButton = __instance.KillButton.graphic.sprite;
                    if (ImpVentButton == null && __instance.ImpostorVentButton.graphic.sprite) ImpVentButton = __instance.ImpostorVentButton.graphic.sprite;

                    if (!GameStates.IsModHost) return;
                    //リセット
                    if (__instance.KillButton.graphic.sprite && MotoKillButton && player.Data.RoleType is not RoleTypes.Viper) __instance.KillButton.graphic.sprite = MotoKillButton;
                    if (__instance.ImpostorVentButton.graphic.sprite && ImpVentButton) __instance.ImpostorVentButton.graphic.sprite = ImpVentButton;
                    if (roleClass.HasAbility || !player.IsAlive())
                    {
                        if (AbilityButtonPatch.RoleAbilitySprites.TryGetValue(player.Data.Role.Role, out var abilitySprite))
                            player.Data.Role.Ability.Image = abilitySprite;
                        player.Data.Role.InitializeAbilityButton();
                        /*var image = RoleManager.Instance.AllRoles.ToArray().FirstOrDefault(role => role.Role == player.Data.Role.Role)?.Ability?.Image;
                        if (player.Data.Role.Role is RoleTypes.Engineer or RoleTypes.Shapeshifter or RoleTypes.Phantom)
                        {
                            player.Data.Role.Ability.Image = image;
                            player.Data.Role.InitializeAbilityButton();
                        }
                        else if (player.Data.Role.Role is RoleTypes.CrewmateGhost or RoleTypes.ImpostorGhost or RoleTypes.GuardianAngel or RoleTypes.SpiritGuide)
                        {
                            player.Data.Role.Ability.Image = image;
                            player.Data.Role.InitializeAbilityButton();
                            return;
                        }*/
                    }
                    if (CustomRoles.Amnesia.IsPresent() && (customrole.IsVanilla() || player.Is(CustomRoles.Amnesia))) return;
                    var missrole = CustomRoles.NotAssigned;
                    if (CantJikakuIsPresent == null)
                        foreach (var pc in PlayerCatch.AllPlayerControls)
                        {
                            if (pc == null) continue;
                            if (pc.GetMisidentify(out var role))
                            {
                                CantJikakuIsPresent = true;
                                if (pc.PlayerId == player.PlayerId) missrole = role;
                            }
                        }
                    if (CantJikakuIsPresent == true && (customrole.IsVanilla() || missrole.IsVanilla())) return;
                    if (customrole.IsVanilla()) return;
                    if (roleClass == null) return;
                    CantJikakuIsPresent = false;
                    if (Main.CustomSprite.Value)
                    {
                        if (roleClass != null)
                        {
                            if (isalive)
                            {
                                if (player.Data?.Role?.Ability?.Image != null && roleClass.OverrideAbilityButton(out string abname) == true && Main.CustomSprite.Value)
                                {
                                    player.Data.Role.Ability.Image = CustomButton.Get(abname);
                                }
                                else
                                {
                                    if (AbilityButtonPatch.RoleAbilitySprites.TryGetValue(player.Data.Role.Role, out var abilitySprite2))
                                        player.Data.Role.Ability.Image = abilitySprite2;
                                }
                                player.Data.Role.InitializeAbilityButton();
                                if (reset && OldValue == Main.CustomSprite.Value)
                                {
                                    var role = customrole.GetRoleTypes();
                                    if (customrole.GetRoleInfo().IsDesyncImpostor && role is RoleTypes.Impostor) role = RoleTypes.Crewmate;
                                    RoleManager.Instance.SetRole(PlayerControl.LocalPlayer, role);
                                    player.RpcResetAbilityCooldown();
                                }

                                // これでいけるかな？
                                if ((roleClass as IPet)?.OverridePetButton(out string PetText) == true && Main.CustomSprite.Value)
                                {
                                    __instance.PetButton.graphic.sprite = CustomButton.Get(PetText);
                                }
                            }
                            // Memo
                            // キルボタン非表示してから当てれば大丈夫
                            // キルボタンがバグってもなんかスイッチシェリフのキルボだけ大丈夫なことが多い。
                            if ((roleClass as IKiller)?.OverrideKillButton(out string name) == true && Main.CustomSprite.Value)
                            {
                                __instance.KillButton.ChangeGraphic(CustomButton.Get(name));
                                //__instance.KillButton.graphic.sprite = CustomButton.Get(name);
                            }
                            else if (MotoKillButton)
                            {
                                __instance.KillButton.graphic.sprite = MotoKillButton;
                            }

                            if ((roleClass as IKiller)?.OverrideImpVentButton(out string name2) == true && Main.CustomSprite.Value)
                            {
                                __instance.ImpostorVentButton.graphic.sprite = CustomButton.Get(name2);
                            }
                            else if (ImpVentButton)
                            {
                                __instance.ImpostorVentButton.graphic.sprite = ImpVentButton;
                            }
                        }
                    }
                    OldValue = Main.CustomSprite.Value;//アビリティボタンのあれのせいでクールがあれなのでリセット入る時だけしっかり反映させる。
                }
            }
            catch (Exception ex) { Logger.Exception(ex, "ButtonHud"); }
        }
    }
    [HarmonyPatch(typeof(ShapeshifterPanel), nameof(ShapeshifterPanel.SetPlayer))]
    class ShapeShifterNamePatch
    {
        private static StringBuilder Mark = new(20);
        private static StringBuilder Suffix = new(120);
        public static void Postfix(ShapeshifterPanel __instance, [HarmonyArgument(0)] int index, [HarmonyArgument(1)] NetworkedPlayerInfo pl)
        {
            if (CustomSpawnEditor.ActiveEditMode && GameStates.IsFreePlay) return;

            var seer = PlayerControl.LocalPlayer;
            var seerRole = seer.GetRoleClass();
            var target = PlayerCatch.GetPlayerById(pl.PlayerId);

            //変数定義
            string name = "";
            bool nomarker = false;
            string RealName;
            Mark.Clear();
            Suffix.Clear();

            //名前を一時的に上書きするかのチェック
            var TemporaryName = target.GetRoleClass()?.GetTemporaryName(ref name, ref nomarker, false, seer, target) ?? false;

            //名前変更
            RealName = TemporaryName ? name : target.GetRealName();

            //NameColorManager準拠の処理
            RealName = RealName.ApplyNameColorData(seer, target, false);

            //seer役職が対象のMark
            if (Amnesia.CheckAbility(seer))
                Mark.Append(seerRole?.GetMark(seer, target, false));
            //seerに関わらず発動するMark
            Mark.Append(CustomRoleManager.GetMarkOthers(seer, target, false));

            var targetlover = target.GetLoverRole();
            //ハートマークを付ける(会議中MOD視点)
            if ((targetlover == seer.GetLoverRole() && targetlover is not CustomRoles.OneLove and not CustomRoles.NotAssigned
                && (targetlover is not CustomRoles.AkujoKeep || target == seer))
            || (seer.Data.IsDead && target.IsLovers() && targetlover != CustomRoles.OneLove))
            {
                Mark.Append(Utils.ColorString(UtilsRoleText.GetRoleColor(targetlover), "♥"));
            }
            else
                if ((Lovers.OneLovePlayer.BelovedId == target.PlayerId && target.PlayerId != seer.PlayerId && seer.Is(CustomRoles.OneLove))
                || (target.Is(CustomRoles.OneLove) && target.PlayerId != seer.PlayerId && seer.Is(CustomRoles.OneLove))
                || (seer.Data.IsDead && target.Is(CustomRoles.OneLove) && !seer.Is(CustomRoles.OneLove)))
                {
                    Mark.Append(Utils.ColorString(UtilsRoleText.GetRoleColor(CustomRoles.OneLove), "♡"));
                }

            if (target.Is(CustomRoles.Connecting) && PlayerControl.LocalPlayer.Is(CustomRoles.Connecting)
            && !target.Is(CustomRoles.WolfBoy) && !PlayerControl.LocalPlayer.Is(CustomRoles.WolfBoy))
            {
                Mark.Append($"<{UtilsRoleText.GetRoleColorCode(CustomRoles.Connecting)}>Ψ</color>");
            }
            else if (target.Is(CustomRoles.Connecting) && PlayerControl.LocalPlayer.Data.IsDead)
            {
                Mark.Append($"<{UtilsRoleText.GetRoleColorCode(CustomRoles.Connecting)}>Ψ</color>");
            }
            //seerに関わらず発動するLowerText
            Suffix.Append(CustomRoleManager.GetLowerTextOthers(seer, target));
            if (Amnesia.CheckAbility(seer))
            {
                //エーリアン
                if ((seerRole as Alien)?.mode == Alien.AlienMode.ProgressKiller && Alien.ProgressWorkhorseseen)
                    if (target.Is(CustomRoles.Workhorse))
                    {
                        Mark.Append($"<#0000ff>♦</color>");
                    }
                if ((seerRole as JackalAlien)?.mode == Alien.AlienMode.ProgressKiller == true && JackalAlien.ProgressWorkhorseseen)
                    if (target.Is(CustomRoles.Workhorse))
                    {
                        Mark.Append($"<#0000ff>♦</color>");
                    }
                if ((seerRole as AlienHijack)?.mode == Alien.AlienMode.ProgressKiller && Alien.ProgressWorkhorseseen)
                    if (target.Is(CustomRoles.Workhorse))
                    {
                        Mark.Append($"<#0000ff>♦</color>");
                    }
                //seer役職が対象のSuffix
                Suffix.Append(seerRole?.GetSuffix(seer, target));
            }

            //seerに関わらず発動するSuffix
            Suffix.Append(CustomRoleManager.GetSuffixOthers(seer, target));

            if (Utils.IsActive(SystemTypes.Comms) && Options.CommsCamouflage.GetBool())
                RealName = $"<size=0>{RealName}</size> ";

            bool? canseedeathreasoncolor = seer.PlayerId.CanDeathReasonKillerColor() == true ? true : null;
            string DeathReason = seer.Data.IsDead && seer.KnowDeathReason(target) ? $"<size=75%>({Utils.GetVitalText(target.PlayerId, canseedeathreasoncolor)})</size>" : "";//Mark・Suffixの適用
            if (!seer.GetCustomRole().GetRoleInfo()?.IsDesyncImpostor ?? false)
                __instance.NameText.text = $"{RealName}{((TemporaryName && nomarker) ? "" : DeathReason + Mark)}";
            else
                __instance.NameText.text = $"<#ffffff>{RealName}{((TemporaryName && nomarker) ? "" : DeathReason + Mark)}</color>";

            if (Suffix.ToString() != "" && (!TemporaryName || (TemporaryName && !nomarker)))
            {
                __instance.NameText.text += "\r\n" + Suffix.ToString();
            }
        }
    }

    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.ToggleHighlight))]
    class ToggleHighlightPatch
    {
        public static void Postfix(PlayerControl __instance, [HarmonyArgument(0)] bool active, [HarmonyArgument(1)] RoleTeamTypes team)
        {
            var player = PlayerControl.LocalPlayer;
            if (!GameStates.IsInTask) return;

            if (player.CanUseKillButton())
            {
                Color color = PlayerControl.LocalPlayer.GetRoleColor();
                if (PlayerControl.LocalPlayer.Is(CustomRoles.Amnesia)) color = PlayerControl.LocalPlayer.Is(CustomRoleTypes.Crewmate) ? UtilsRoleText.GetRoleColor(CustomRoles.Crewmate) : (PlayerControl.LocalPlayer.Is(CustomRoleTypes.Impostor) ?
                    UtilsRoleText.GetRoleColor(CustomRoles.Impostor) : UtilsRoleText.GetRoleColor(CustomRoles.SchrodingerCat));
                ((Renderer)__instance.cosmetics.currentBodySprite.BodySprite).material.SetColor("_OutlineColor", color);
            }
        }
    }
    [HarmonyPatch(typeof(Vent), nameof(Vent.SetOutline))]
    class SetVentOutlinePatch
    {
        public static void Postfix(Vent __instance, [HarmonyArgument(1)] ref bool mainTarget)
        {
            var player = PlayerControl.LocalPlayer;
            var roleclass = player.GetRoleClass();
            Color color = PlayerControl.LocalPlayer.GetRoleColor();
            if (PlayerControl.LocalPlayer.Is(CustomRoles.Amnesia)) color = PlayerControl.LocalPlayer.Is(CustomRoleTypes.Crewmate) ? UtilsRoleText.GetRoleColor(CustomRoles.Crewmate) : (PlayerControl.LocalPlayer.Is(CustomRoleTypes.Impostor) ?
                UtilsRoleText.GetRoleColor(CustomRoles.Impostor) : UtilsRoleText.GetRoleColor(CustomRoles.SchrodingerCat));
            if (player.GetMisidentify(out var missrole))
            {
                color = UtilsRoleText.GetRoleColor(missrole);
            }
            ((Renderer)__instance.myRend).material.SetColor("_OutlineColor", color);
            ((Renderer)__instance.myRend).material.SetColor("_AddColor", mainTarget ? color : Color.clear);
        }
    }
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.SetHudActive), new Type[] { typeof(PlayerControl), typeof(RoleBehaviour), typeof(bool) })]
    class SetHudActivePatch
    {
        public static bool IsActive = false;

        // 参考: https://github.com/Gurge44/EndlessHostRoles/blob/bb3bd05ee4aa17c4cf423bea335bb09f7983c9b0/Patches/HudPatch.cs#L566-L570
        public static void Prefix(HudManager __instance,
            [HarmonyArgument(0)] PlayerControl localPlayer,
            [HarmonyArgument(1)] RoleBehaviour role,
            [HarmonyArgument(2)] ref bool isActive)
        {
            if ((PlayerControl.LocalPlayer.GetRoleClass() as IMeetingShapeshift)?.showShapeshiftButton == true)
                isActive &= GameStates.IsMeeting || GameStates.CalledMeeting;
        }
        public static void Postfix(HudManager __instance, [HarmonyArgument(2)] bool isActive)
        {
            __instance.ReportButton?.ToggleVisible(!GameStates.IsLobby && isActive);
            if (!GameStates.IsModHost) return;
            IsActive = isActive;
            if (GameStates.IsLobby) return;
            if (!isActive) return;

            var player = PlayerControl.LocalPlayer;
            __instance.KillButton?.ToggleVisible(player.CanUseKillButton());
            __instance.ImpostorVentButton?.ToggleVisible(player.CanUseImpostorVentButton());
            __instance.SabotageButton?.ToggleVisible(player.CanUseSabotageButton());
        }
    }
    [HarmonyPatch(typeof(MapBehaviour), nameof(MapBehaviour.Show))]
    class MapBehaviourShowPatch
    {
        public static bool Prefix(MapBehaviour __instance, ref MapOptions opts)
        {
            if (GameStates.IsMeeting) return true;
            if (GameStates.IsFreePlay && CustomSpawnEditor.ActiveEditMode)
            {
                opts.Mode = MapOptions.Modes.Normal;
                return true;
            }

            if (opts.Mode == MapOptions.Modes.CountOverlay && PlayerControl.LocalPlayer.IsAlive() && MapBehaviour.Instance && __instance)
            {
                if (DisableDevice.optTimeLimitAdmin != 0 && DisableDevice.GameAdminTimer > DisableDevice.optTimeLimitAdmin) return false;
                if (DisableDevice.optTimeLimitAdmin != 0 && DisableDevice.TurnAdminTimer > DisableDevice.optTimeLimitAdmin) return false;
            }

            if (opts.Mode is MapOptions.Modes.Normal or MapOptions.Modes.Sabotage)
            {
                var player = PlayerControl.LocalPlayer;
                if ((player.GetRoleClass() is IKiller killer && killer.CanUseSabotageButton()) || player.GetPlayerState().GhostRole is CustomRoles.DemonicSupporter)
                    opts.Mode = MapOptions.Modes.Sabotage;
                else
                    opts.Mode = MapOptions.Modes.Normal;
            }
            return true;
        }
    }
    [HarmonyPatch(typeof(TaskPanelBehaviour), nameof(TaskPanelBehaviour.SetTaskText))]
    class TaskPanelBehaviourPatch
    {
        // タスク表示の文章が更新・適用された後に実行される
        public static void Postfix(TaskPanelBehaviour __instance)
        {
            if (CustomSpawnEditor.ActiveEditMode && GameStates.IsFreePlay)
            {
                __instance.taskText.text = GetString("CustomSpawnEditInfo");
                return;
            }
            if (GameStates.IsLobby && (GameSettingMenuStartPatch.NowRoleTab is not CustomRoles.NotAssigned || GameSettingMenuStartPatch.Nowinfo is not CustomRoles.NotAssigned))
            {
                if (CustomSpawnEditor.ActiveEditMode && GameStates.IsFreePlay)
                {
                    __instance.taskText.text = GetString("CustomSpawnEditInfo");
                    return;
                }

                // 役職説明の適用
                var inforole = GameSettingMenuStartPatch.NowRoleTab is CustomRoles.NotAssigned
                               || GameSettingMenuStartPatch.NowRoleTab.IsCombinationRole()
                               || (GameSettingMenuStartPatch.NowRoleTab.GetRoleInfo()?.useRoleHelpButton ?? false)
                               || GameSettingMenuStartPatch.Nowinfo.IsAddOn() ? GameSettingMenuStartPatch.Nowinfo : GameSettingMenuStartPatch.NowRoleTab;

                var inforoleinfo = inforole.GetRoleInfo();

                var text = $"<size=150%><{UtilsRoleText.GetRoleColorCode(inforole)}>{UtilsRoleText.GetRoleName(inforole)}\n</size>";
                var desc = "";

                if (inforoleinfo?.Desc is not null)
                {
                    text += $"<size=100%>{GetString($"{inforole}Info")}\n\n</size>";
                    desc += $"<size=70%>{inforoleinfo?.Desc()}";
                }
                else if (inforole.IsVanilla() && inforole is not CustomRoles.GuardianAngel)
                {
                    text += $"<size=100%>{inforoleinfo.Description.Blurb}\n\n</size>";
                    var addDesc = (inforoleinfo.showNoRandomKillNotice != null && inforoleinfo.showNoRandomKillNotice()) ? "ShowNoRandomKillNoticeMsg".GetString() : "";
                    desc += $"<size=70%>{inforoleinfo.Description.Description}{addDesc}";
                }
                else
                {
                    text += $"<size=100%>{GetString($"{inforole}Info")}\n\n</size>";
                    desc += $"<size=70%>{GetString($"{inforole}InfoLong")}";
                }

                desc = desc.RemoveDeltext("、", "、\n")
                           .RemoveDeltext("。", "。\n");

                var alltext = $"{text}</color>{desc}";

                // 初回描画
                __instance.taskText.text = alltext;
                __instance.taskText.ForceMeshUpdate();

                var textInfo = __instance.taskText.textInfo;
                const int maxLines = 24;

                if (textInfo != null && textInfo.lineCount > maxLines)
                {
                    int remainingLines = textInfo.lineCount - maxLines;
                    int targetCharacterIndex = textInfo.lineInfo[maxLines - 1].lastCharacterIndex;

                    int visibleIndex = 0;
                    int sourceIndex = 0;
                    while (sourceIndex < alltext.Length)
                    {
                        if (alltext[sourceIndex] == '<')
                        {
                            int end = alltext.IndexOf('>', sourceIndex);
                            if (end >= 0)
                            {
                                sourceIndex = end + 1;
                                continue;
                            }
                        }

                        if (visibleIndex >= targetCharacterIndex) break;

                        visibleIndex++;
                        sourceIndex++;
                    }

                    alltext = alltext.Substring(0, sourceIndex) + '\n' + string.Format("RemainingLineCounts".GetString(), remainingLines);

                    __instance.taskText.text = alltext;
                    __instance.taskText.ForceMeshUpdate();
                }

                __instance.background.color = new Color32(15, 15, 15, 220);
                return;
            }
            if (GameStates.IsFreePlay && ModdedTutorialManager.ActiveTutorialMode)
            {
                // 役職説明の適用
                var text = "";
                var desc = "";
                var inforole = UtilsF.GetHost().GetCustomRole();
                var inforoleinfo = inforole.GetRoleInfo();

                text = $"<size=150%><{UtilsRoleText.GetRoleColorCode(inforole)}>{UtilsRoleText.GetRoleName(inforole)}\n</size>";

                if (inforoleinfo?.Desc is not null)
                {
                    text += $"<size=100%>{GetString($"{inforole}Info")}" + "\n\n</size>";
                    desc += $"<size=70%>{inforoleinfo?.Desc()}";
                }
                else
                    if (inforole.IsVanilla() && inforole is not CustomRoles.GuardianAngel and not CustomRoles.SpiritGuide)
                    {
                        text += $"<size=100%>{inforoleinfo.Description.Blurb}" + "\n\n</size>";
                        desc += $"<size=70%>{inforoleinfo.Description.Description}";
                    }
                    else
                    {
                        text += "<size=100%>" + GetString($"{inforole}Info") + "\n\n</size>";
                        desc += "<size=70%>" + GetString($"{inforole}InfoLong");
                    }
                desc = desc.RemoveDeltext("、", "、\n");
                desc = desc.RemoveDeltext("。", "。\n");

                __instance.taskText.text = $"{text}</color>{desc}";
                __instance.background.color = new Color32(15, 15, 15, 220);
                return;
            }
            if (!GameStates.IsModHost || GameStates.IsLobby) return;
            __instance.background.color = new Color(0.5188679f, 0.5188679f, 0.5188679f, 0.5176471f);
            PlayerControl player = PlayerControl.LocalPlayer;
            if (player?.Data is null) return;
            var role = player.GetCustomRole();
            var roleClass = player.GetRoleClass();
            if (player.Is(CustomRoles.Amnesia)) role = player.Is(CustomRoleTypes.Crewmate) ? CustomRoles.Crewmate : CustomRoles.Impostor;
            if (player.GetMisidentify(out var missrole)) role = missrole;

            if (role is CustomRoles.Amnesiac)
            {
                if (roleClass is Amnesiac amnesiac && !amnesiac.Realized)
                    role = Amnesiac.IsWolf ? CustomRoles.WolfBoy : CustomRoles.Sheriff;
            }
            // 役職説明表示
            if (!role.IsVanilla() || player.IsGhostRole())
            {
                var RoleWithInfo = $"{UtilsRoleText.GetTrueRoleName(player.PlayerId)}: ";
                RoleWithInfo += player.GetRoleDesc();
                var task = __instance.taskText.text;
                if (role.IsCrewmate())
                {
                    task = task.RemoveDeltext(GetString(StringNames.FakeTasks));
                    task = task.RemoveDeltext(GetString(StringNames.ImpostorTask));
                    task = task.RemoveDeltext("<#FF0000FF>\r\n<#FF1919FF></color></color>\r\n");
                }
                task = task.RemoveDeltext(GetString(StringNames.RoleHint));
                // ゴースト役職などStringNamesに無い役割は消さずに残す(役職情報は下の行で自前表示する)
                var roleType = player.Data.RoleType;
                if (roleType is not RoleTypes.Crewmate && roleType is not RoleTypes.Impostor && roleType is not RoleTypes.CrewmateGhost)
                {
                    if (Enum.TryParse<StringNames>(roleType + "Role", out var roleString))
                        task = task.RemoveDeltext(GetString(roleString));
                    if (Enum.TryParse<StringNames>($"{roleType}BlurbMed", out var blurbString))
                        task = task.RemoveDeltext(GetString(blurbString));
                    // 末尾の改行を詰める。短い文章でも範囲外にしない
                    task = task.Substring(0, Math.Max(0, task.Length - 3));
                }
                string hint = (roleClass as ICustomizeRoleHint)?.GetRoleHint() ?? string.Empty;
                if (hint == string.Empty) hint = (role + "Hint").TryGetString();
                if (hint != string.Empty)
                {
                    hint = "\r\n\r\n" + UtilsRoleText.GetRoleName(role) + " " + GetString(StringNames.RoleHint) + ":" + "\r\n" + hint;
                }
                __instance.taskText.text = Utils.ColorString(player.GetRoleColor(), RoleWithInfo) + "\n" + task + hint;
            }

            // RepairSenderの表示
            if (RepairSender.enabled && AmongUsClient.Instance.NetworkMode != NetworkModes.OnlineGame)
            {
                __instance.taskText.text = RepairSender.GetText();
            }

            if (Main.DebugTours.Value && AmongUsClient.Instance.NetworkMode is not NetworkModes.OnlineGame && GameStates.introDestroyed)
            {
                __instance.taskText.text = "";
                var debugmessage = "";
                foreach (var pl in PlayerCatch.AllPlayerControls)
                {
                    debugmessage += $"{UtilsName.GetPlayerColor(pl)}({(pl.IsAlive() ? "<#3cff63>●</color>" : $"{Utils.GetVitalText(pl.PlayerId, true)}")}) : "
                    + $"{UtilsRoleText.GetTrueRoleName(pl.PlayerId)} (pos:{pl.GetTruePosition()}) ({(pl.inVent ? "Vent" : "Walk")}) ({pl.Data.RoleType})(FlipX: {pl.cosmetics.FlipX})\n";
                }
                __instance.taskText.text = debugmessage + $"{PlayerControl.LocalPlayer.GetShipRoomName()}";
            }
        }
    }

    [HarmonyPatch(typeof(ProgressTracker), nameof(ProgressTracker.FixedUpdate))]
    class ProgressTrackerFixedUpdatePatch
    {
        //タスクバー
        public static void Postfix(ProgressTracker __instance)
        {
            if (__instance.gameObject.active)
                __instance.gameObject.SetActive(false);
        }
    }

    [HarmonyPatch(typeof(FriendsListBar), nameof(FriendsListBar.Update))]
    class FriendsListBarUpdatePatch
    {
        // 非アクティブだとFindが空振りする
        private static GameObject friendCodeText;
        public static void Prefix(FriendsListBar __instance)
        {
            if (!Main.HideSomeFriendCodes.Value) return;
            if (friendCodeText == null || friendCodeText.IsDestroyedOrNull())
            {
                friendCodeText = GameObject.Find("FriendCodeText");
            }
            if (friendCodeText != null && friendCodeText.active) // 再アクティブ化されたら隠しなおす
            {
                friendCodeText.SetActive(false);
            }
        }
    }
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.CoShowIntro))]
    class HudManagerCoShowIntroPatch
    {
        public static bool Cancel = true;
        public static bool Prefix(HudManager __instance)
        {
            if (AmongUsClient.Instance.AmHost && GameModeManager.IsStandardClass() && Cancel)
            {
                Logger.Warn("イントロの表示をキャンセルしました", "CoShowIntro");
                return false;
            }
            if (AmongUsClient.Instance.AmHost is false) GameStates.InGame = true;
            Cancel = true;
            return true;
        }
    }
    class RepairSender
    {
        public static bool enabled = false;
        public static bool TypingAmount = false;

        public static int SystemType;
        public static int amount;

        public static void Input(int num)
        {
            if (!TypingAmount)
            {
                //SystemType入力中
                SystemType *= 10;
                SystemType += num;
            }
            else
            {
                //Amount入力中
                amount *= 10;
                amount += num;
            }
        }
        public static void InputEnter()
        {
            if (!TypingAmount)
            {
                //SystemType入力中
                TypingAmount = true;
            }
            else
            {
                //Amount入力中
                Send();
            }
        }
        public static void Send()
        {
            ShipStatus.Instance.RpcUpdateSystem((SystemTypes)SystemType, (byte)amount);
            Reset();
        }
        public static void Reset()
        {
            TypingAmount = false;
            SystemType = 0;
            amount = 0;
        }
        public static string GetText()
        {
            return SystemType.ToString() + "(" + ((SystemTypes)SystemType).ToString() + ")\r\n" + amount;
        }
    }
}