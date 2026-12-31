using System;
using System.Collections.Generic;
using System.Linq;
using AmongUs.Data;
using AmongUs.GameOptions;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using HarmonyLib;
using InnerNet;
using Rewired.Utils;
using TMPro;
using TownOfHost.Modules;
using TownOfHost.Modules.ClientOptions;
using TownOfHost.Modules.Extensions;
using TownOfHost.Roles;
using UnityEngine;
using static TownOfHost.Translator;
using Object = UnityEngine.Object;

namespace TownOfHost
{
    public class GameStartManagerPatch
    {
        public static float GetTimer() => timer;
        public static void SetTimer(float time) => timer = time;
        public static float Timer2 = 0; //毎秒タイマー送るのはあれだから
        private static float timer = 600f;
        private static TextMeshPro warningText;
        public static TextMeshPro HideName;
        private static TextMeshPro GameMaster;

        public static string GetTimerString()
        {
            int minutes = (int)timer / 60;
            int seconds = (int)timer % 60;
            string countDown = $"{minutes:00}:{seconds:00}";
            if (timer <= 60) countDown = Utils.ColorString(Color.red, countDown);
            return countDown;
        }

        [HarmonyPatch(typeof(GameStartManager), nameof(GameStartManager.Start))]
        public class GameStartManagerStartPatch
        {
            public static void Postfix(GameStartManager __instance)
            {
                __instance.MinPlayers = 1;
                __instance.GameRoomNameCode.text = GameCode.IntToGameName(AmongUsClient.Instance.GameId);
                // Reset lobby countdown timer
                timer = 600f;
                Timer2 = 0f;
                //ゲームマスターONのテキスト HideNameの後に作るとおかしくなるので先にInstantiateしておく
                GameMaster = Object.Instantiate(__instance.GameRoomNameCode, __instance.StartButton.transform.parent);
                GameMaster.gameObject.SetActive(false);
                GameMaster.name = "GMText";
                GameMaster.text = Utils.ColorString(UtilsRoleText.GetRoleColor(CustomRoles.GM), GetString("GameMasterON"));
                GameMaster.SetOutlineColor(Color.black);
                GameMaster.SetOutlineThickness(0.2f);

                HideName = Object.Instantiate(__instance.GameRoomNameCode, __instance.GameRoomNameCode.transform);
                HideName.gameObject.SetActive(true);
                HideName.name = "HideName";
                HideName.color =
                    ColorUtility.TryParseHtmlString(Main.HideColor.Value, out var color) ? color :
                    ColorUtility.TryParseHtmlString(Main.ModColor, out var modColor) ? modColor : HideName.color;
                HideName.text = Main.HideName.Value;

                warningText = Object.Instantiate(__instance.GameStartText, __instance.transform);
                warningText.name = "WarningText";
                warningText.transform.localPosition = new(0f, 0f - __instance.transform.localPosition.y, -1f);
                warningText.gameObject.SetActive(false);

                var cancelButton = __instance.GameStartText.transform.parent.gameObject.AddComponent<PassiveButton>();
                cancelButton.gameObject.AddComponent<BoxCollider2D>().autoTiling = true;
                cancelButton.OnMouseOut = new();
                cancelButton.OnMouseOver = new();
                cancelButton.OnMouseOut.AddListener((Action)(() =>
                {
                    cancelButton.GetComponent<SpriteRenderer>().color = new(1f, 1f, 1f, 1f);
                }));
                cancelButton.OnMouseOver.AddListener((Action)(() =>
                {
                    cancelButton.GetComponent<SpriteRenderer>().color = new(1f, 0f, 0f, 1f);
                }));
                cancelButton.OnClick = new();
                cancelButton.OnClick.AddListener((Action)(() =>
                {
                    __instance.StartCoroutine(Cancel().SafeWrap().WrapToIl2Cpp());
                    System.Collections.IEnumerator Cancel()
                    {
                        if (AmongUsClient.Instance.AmHost && !TaskBattle.IsAllMapMode)
                            GameStartManager.Instance.ResetStartState();
                        yield return null;

                        // 参考: https://github.com/Gurge44/EndlessHostRoles/blob/main/Patches/GameStartManagerPatch.cs#L616
                        SoundManager.Instance.StopSound(__instance.gameStartSound);
                        yield break;
                    }
                }));

                if (GameStates.IsOnlineGame && ModFeatures.CustomizeLobbyInfoPanel.IsEnabled())
                {
                    __instance.GameRoomNameCode.gameObject.AddComponent<BoxCollider2D>().size = new(2, 1);
                    var codePassive = __instance.GameRoomNameCode.gameObject.AddComponent<PassiveButton>();
                    codePassive.OnClick = new();
                    codePassive.OnMouseOut = new();
                    codePassive.OnMouseOver = new();
                    codePassive.OnClick.AddListener((Action)(() => LobbyInfoPane.Instance.CopyGameCode()));
                }

                if (!AmongUsClient.Instance.AmHost) return;

                // Make Public Button
                /*if (!Main.IsPublicRoomAllowed())
                {
                    __instance.HostPrivateButton.activeTextColor = Palette.DisabledGrey;
                    __instance.HostPrivateButton.selectedTextColor = Palette.DisabledGrey;
                    __instance.HostPrivateButton.ClickSound = null;
                }*/

                if (Main.NormalOptions.KillCooldown == 0f)
                    Main.NormalOptions.KillCooldown = Main.LastKillCooldown.Value;

                AURoleOptions.SetOpt(Main.NormalOptions.Cast<IGameOptions>());
                if (AURoleOptions.ShapeshifterCooldown == 0f)
                    AURoleOptions.ShapeshifterCooldown = Main.LastShapeshifterCooldown.Value;

                // プライバシーボタン
                __instance.HostPrivacyButtons.SetActive(false);
            }
        }

        [HarmonyPatch(typeof(GameStartManager), nameof(GameStartManager.Update))]
        public class GameStartManagerUpdatePatch
        {
            private static float exitTimer = 0f;
            public static Transform CurrentTimeTransform;
            public static TextMeshPro CurrentTimeText;
            public static TextMeshPro CurrentTimeText_StgMenu;
            //private static float ext = 0f;

            // FindとGetComponentのキャッシュ
            private static TextMeshPro modeLabelText;
            private static TextMeshPro privacyLabelText;
            private static SpriteRenderer privacyInactive;
            private static SpriteRenderer privacyHighlight;
            private static string suffixModeTimerText;
            private static SupportedLangs suffixModeTimerLang = (SupportedLangs)(-1);
            private static string currentTimeString;
            private static int currentTimeStamp = -1;
            private static string clickToCancelSuffix;
            private static SupportedLangs clickToCancelLang = (SupportedLangs)(-1);
            private static bool clickToCancelForceJa;
            private static Color? subModColor;

            /// <summary>
            /// 開始ボタンをブロックするかどうかのチェック。<br/>
            /// GameStartManagerUpdatePatch側でClearしたりすることはないので、追加する側で重複対策をすること。
            /// </summary>
            public static Dictionary<string, Func<string>> blockCheckers = new();

            private static SupportedLangs CurrentLangId()
                => TranslationController.InstanceExists && TranslationController.Instance.currentLanguage != null
                    ? TranslationController.Instance.currentLanguage.languageID : SupportedLangs.English;

            private static string GetClickToCancelSuffix()
            {
                var lang = CurrentLangId();
                var forceJa = Main.ForceJapanese?.Value ?? false;
                if (clickToCancelSuffix == null || clickToCancelLang != lang || clickToCancelForceJa != forceJa)
                {
                    clickToCancelSuffix = $"\n<size=2.5><#ff1919>({GetString("ClicktoCancel")})</size>";
                    clickToCancelLang = lang;
                    clickToCancelForceJa = forceJa;
                }
                return clickToCancelSuffix;
            }

            private static string GetSuffixModeTimerText()
            {
                var lang = CurrentLangId();
                if (suffixModeTimerText == null || suffixModeTimerLang != lang)
                {
                    suffixModeTimerText = GetString("SuffixMode.Timer").RemoveDeltext("ルーム");
                    suffixModeTimerLang = lang;
                }
                return suffixModeTimerText;
            }

            // SubModColorは固定なので一度だけ
            private static Color GetSubModColor() => subModColor ??= StringHelper.CodeColor($"{Main.SubModColor}");

            // ラベルのキャッシュ
            private static TextMeshPro ResolveLabelText(ref TextMeshPro cache, string objectName)
            {
                if (cache != null && !cache.IsDestroyedOrNull()) return cache;
                cache = GameObject.Find(objectName)?.transform?.FindChild("Text_TMP")?.GetComponent<TextMeshPro>();
                if (cache != null) cache.DestroyTranslator();
                return cache;
            }

            private static void SetPosIfChanged(Transform t, Vector3 pos)
            {
                if (t == null) return;
                var cur = t.localPosition;
                if (cur.x != pos.x || cur.y != pos.y || cur.z != pos.z) t.localPosition = pos;
            }
            public static void Prefix(GameStartManager __instance)
            {
                // Lobby code
                if (ModFeatures.CustomizeLobbyInfoPanel.IsEnabled())
                {
                    var co = GetSubModColor();
                    var streamerHide = DataManager.Settings.Gameplay.StreamerMode
                        && AmongUsClient.Instance.NetworkMode == NetworkModes.OnlineGame;
                    var codeColor = new Color(co.r, co.g, co.b, streamerHide ? 0f : 255f);
                    if (__instance.GameRoomNameCode.color != codeColor) __instance.GameRoomNameCode.color = codeColor;
                    if (HideName.enabled != streamerHide) HideName.enabled = streamerHide;
                }
                else
                {
                    HideName.enabled = DataManager.Settings.Gameplay.StreamerMode && AmongUsClient.Instance.NetworkMode == NetworkModes.OnlineGame;
                }
                // GameMaster Text
                // GameMaster.gameObject.SetActive(Options.EnableGM.GetBool());
                var gameMasterPos = GameMaster.transform.localPosition;
                if (gameMasterPos.x != -0.2f || gameMasterPos.y != -0.28f || gameMasterPos.z != 0f)
                    GameMaster.transform.localPosition = new Vector3(-0.2f, -0.28f);
            }
            public static void Postfix(GameStartManager __instance)
            {
                if (!AmongUsClient.Instance) return;
                if (__instance == null) return;
                string warningMessage = "";
                if (AmongUsClient.Instance.AmHost)
                {
                    bool canStartGame = true;
                    var shown = new HashSet<string>(); // 表示済みメッセージ入れ場
                    foreach (var checker in blockCheckers)
                    {
                        var result = checker.Value.Invoke();
                        if (string.IsNullOrEmpty(result) || shown.Contains(result)) continue;

                        canStartGame = false;
                        warningMessage += Utils.ColorString(Color.red, ("Warning." + result).GetString()) + "\n";
                        shown.Add(result);
                    }

                    if (canStartGame)
                    {
                        List<string> mismatchedPlayerNameList = null;
                        // ToArray()は重いのでインデックスで回す
                        var allClients = AmongUsClient.Instance.allClients;
                        for (int clientIndex = 0; clientIndex < allClients.Count; clientIndex++)
                        {
                            var client = allClients[clientIndex];
                            if (client.Character == null || client == null) continue;
                            var dummyComponent = client.Character.GetComponent<DummyBehaviour>();
                            if (dummyComponent != null && dummyComponent.enabled)
                                continue;

                            if (!MatchVersions(client.Character.PlayerId, true))
                            {
                                canStartGame = false;
                                (mismatchedPlayerNameList ??= new()).Add(Utils.ColorString(Palette.PlayerColors[client.ColorId], client.Character.Data.PlayerName));
                            }
                        }

                        if (!canStartGame)
                        {
                            __instance.StartButton.gameObject.SetActive(false);
                            warningMessage = Utils.ColorString(Color.red, string.Format(GetString("Warning.MismatchedVersion"), String.Join(" ", mismatchedPlayerNameList), $"<{Main.ModColor}>{Main.ModName}</color>"));
                        }
                        else if (!__instance.StartButton.gameObject.activeSelf && __instance.countDownTimer <= 0)
                        {
                            __instance.StartButton.gameObject.SetActive(true);
                        }
                    }
                    else
                    {
                        __instance.StartButton.gameObject.SetActive(false);
                    }

                    __instance.GameStartText.text += GetClickToCancelSuffix();
                }
                else
                {
                    if (MatchVersions(0))
                        exitTimer = 0;
                    else
                    {
                        exitTimer += Time.deltaTime;
                        if (exitTimer > 10)
                        {
                            exitTimer = 0;
                            var ver = Main.playerVersion.TryGetValue(0, out var version_class);
                            if (!ver || version_class.tag == $"{ThisAssembly.Git.Commit}({ThisAssembly.Git.Branch})")
                            {
                                new CustomDisconnect(
                                    CustomDisconnect.CustomDisconnectReasons.MismatchedVersion,
                                    new string[]
                                    {
                                    Main.PluginVersion,
                                    ver ? version_class.version.ToString() : "\bUnable to fetch version"
                                    });
                            }
                            else
                            {
                                new CustomDisconnect(
                                    CustomDisconnect.CustomDisconnectReasons.MismatchedCommitNumberOrBranch,
                                    new string[]
                                    {
                                    $"{ThisAssembly.Git.Commit}({ThisAssembly.Git.Branch})",
                                    version_class.tag
                                    });
                            }
                        }

                        warningMessage = Utils.ColorString(Color.red, string.Format(GetString("Warning.AutoExitAtMismatchedVersion"), $"<{Main.ModColor}>{Main.ModName}</color>", Math.Round(10 - exitTimer).ToString()));
                    }
                }
                if (warningMessage == "")
                {
                    warningText.gameObject.SetActive(false);
                }
                else
                {
                    if (warningText != null)
                    {
                        warningText.text = warningMessage;
                        warningText.gameObject.SetActive(true);
                    }
                }

                // Lobby timer
                if (!GameData.Instance || AmongUsClient.Instance.NetworkMode != NetworkModes.OnlineGame) return;
                if (ModFeatures.CustomizeLobbyInfoPanel.IsEnabled())
                {
                    timer = Mathf.Max(0f, timer -= Time.deltaTime);

                    var timerLabel = ResolveLabelText(ref modeLabelText, "ModeLabel");

                    if (__instance.RulesPresetText != null && timerLabel != null)
                    {
                        var timerLabelText = GetSuffixModeTimerText();
                        if (timerLabel.text != timerLabelText) timerLabel.text = timerLabelText;

                        var rulesText = GetTimerString();
                        // バニラが書き換えるので実際のtextと比較
                        if (__instance.RulesPresetText.text != rulesText)
                        {
                            __instance.RulesPresetText.DestroyTranslator();
                            __instance.RulesPresetText.text = rulesText;
                        }
                    }

                    // プライバシーボタン
                    if (!__instance.HostPrivacyButtons.IsDestroyedOrNull() && __instance.HostPrivacyButtons.active) __instance.HostPrivacyButtons.SetActive(false);

                    // 現在時刻
                    if (CurrentTimeTransform.IsNullOrDestroyed() || CurrentTimeText.IsDestroyedOrNull())
                    {
                        // コピー
                        var ctBase = __instance.RulesPresetText.transform.parent;
                        var ct = GameObject.Instantiate(ctBase, __instance.EditButton.transform);
                        ct.transform.localPosition = new(0f, 0f);
                        ct.gameObject.SetActive(true);

                        CurrentTimeTransform = ct;
                        CurrentTimeText = ct.transform.GetComponentInChildren<TMPro.TextMeshPro>();
                    }
                    if (!CurrentTimeTransform.gameObject.active) CurrentTimeTransform.gameObject.SetActive(true);

                    var currentTimeLabel = ResolveLabelText(ref privacyLabelText, "PrivacyLabel");
                    if (currentTimeLabel != null)
                    {
                        // ラベル
                        var labelText = "CurrentTime".GetString();
                        if (currentTimeLabel.text != labelText) currentTimeLabel.text = labelText;
                    }
                    if (CurrentTimeTransform != null && CurrentTimeText != null)
                    {
                        // 1分は変わらないのでToStringしない
                        var now = DateTime.Now;
                        var stamp = now.Day * 1440 + now.Hour * 60 + now.Minute;
                        if (currentTimeString == null || currentTimeStamp != stamp)
                        {
                            currentTimeStamp = stamp;
                            currentTimeString = now.ToString("MM/dd HH:mm");
                        }
                        if (CurrentTimeText.text != currentTimeString)
                        {
                            CurrentTimeText.DestroyTranslator();
                            CurrentTimeText.text = currentTimeString;
                        }

                        SetPosIfChanged(CurrentTimeTransform.transform, new(4.0f, 4.68f));
                        SetPosIfChanged(CurrentTimeText.transform, new(-1.23f, -3.42f, -1f)); // 位置の調整が大変だった
                        var ctScale = CurrentTimeText.transform.localScale;
                        if (ctScale.x != 1f || ctScale.y != 1f) CurrentTimeText.transform.localScale = new(1f, 1f, ctScale.z);
                    }
                }
                else
                {
                    if (!__instance.HostPrivacyButtons.IsDestroyedOrNull())
                    {
                        var currentTimeLabel = ResolveLabelText(ref privacyLabelText, "PrivacyLabel");
                        if (currentTimeLabel != null)
                        {
                            // ラベル
                            var labelText = GetString(StringNames.PrivacyLabel);
                            if (currentTimeLabel.text != labelText) currentTimeLabel.text = labelText;
                        }

                        if (CurrentTimeTransform?.gameObject != null && CurrentTimeTransform.gameObject.active)
                            CurrentTimeTransform.gameObject.SetActive(false);

                        if (!__instance.HostPrivacyButtons.gameObject.active) __instance.HostPrivacyButtons.gameObject.SetActive(true);
                        var privacyRoot = __instance.HostPrivacyButtons.transform;
                        if (privacyInactive.gameObject.IsDestroyedOrNull())
                            privacyInactive = privacyRoot.FindChild("PRIVATE BUTTON/Inactive")?.GetComponent<SpriteRenderer>();
                        if (privacyHighlight.gameObject.IsDestroyedOrNull())
                            privacyHighlight = privacyRoot.FindChild("PRIVATE BUTTON/Highlight")?.GetComponent<SpriteRenderer>();
                        if (privacyInactive != null)
                        {
                            var inactiveColor = new Color(1f, 1f, 1f, 0.5f);
                            if (privacyInactive.color != inactiveColor) privacyInactive.color = inactiveColor;
                            if (privacyHighlight != null)
                            {
                                if (privacyHighlight.sprite != privacyInactive.sprite) privacyHighlight.sprite = privacyInactive.sprite;
                                var highlightColor = new Color(1f, 1f, 1f, 0.7f);
                                if (privacyHighlight.color != highlightColor) privacyHighlight.color = highlightColor;
                            }
                        }
                    }
                }
            }
            private static readonly string ThisTag = $"{ThisAssembly.Git.Commit}({ThisAssembly.Git.Branch})";
            public static bool MatchVersions(byte playerId, bool acceptVanilla = false)
            {
                if (!Main.playerVersion.TryGetValue(playerId, out var version)) return acceptVanilla;
                return Main.ForkId == version.forkId
                    && Main.version.CompareTo(version.version) == 0
                    && version.tag == ThisTag;
            }
            private static bool Client(byte playerId)
                => Main.playerVersion.TryGetValue(playerId, out var version);
        }

        [HarmonyPatch(typeof(GameStartManager), nameof(GameStartManager.BeginGame))]
        public static class GameStartManagerBeginGamePatch
        {
            public static bool Prefix(GameStartManager __instance)
            {
                __instance.ReallyBegin(false);
                __instance.StartCoroutine(Begin().SafeWrap().WrapToIl2Cpp());
                return false;

                System.Collections.IEnumerator Begin()
                {
                    // どうしてもRpcSyncSettingsが重いので、最初に持ってきてしまう
                    RoleAssignManager.CheckRoleCount();
                    yield return null;

                    Options.DefaultKillCooldown = Main.NormalOptions.KillCooldown;
                    Main.LastKillCooldown.Value = Main.NormalOptions.KillCooldown;
                    //Main.NormalOptions.KillCooldown = 0f;

                    var opt = Main.NormalOptions.Cast<IGameOptions>();
                    yield return null;

                    AURoleOptions.SetOpt(opt);
                    Main.LastShapeshifterCooldown.Value = AURoleOptions.ShapeshifterCooldown;
                    AURoleOptions.ShapeshifterCooldown = 0f;
                    yield return null;

                    var options = GameOptionsManager.Instance.gameOptionsFactory.ToBytes(opt, AprilFoolsMode.IsAprilFoolsModeToggledOn);
                    yield return null;

                    PlayerControl.LocalPlayer.RpcSyncSettings(options);
                    yield return null;

                    if (TaskBattle.IsAllMapMode is false)
                    {
                        if (TaskBattle.AllMapMode.GetBool())
                        {
                            Main.NormalOptions.MapId = 0;
                        }
                        else
                        {
                            SelectRandomPreset();

                            SelectRandomMap();
                        }
                    }
                    else
                    {
                        byte nextmapid = 0;
                        switch (Main.NormalOptions.MapId)
                        {
                            case 0: nextmapid = 1; break;
                            case 1: nextmapid = 2; break;
                            case 2: nextmapid = 4; break;
                            case 4: nextmapid = 5; break;
                            default:; break;
                        }
                        Main.NormalOptions.MapId = nextmapid;
                    }
                    yield return null;

                    var allPlayers = PlayerCatch.AllPlayerControls;
                    int totalPlayerCount = 0;
                    int dummyCount = 0;
                    int nonDummyCount = 0;
                    List<PlayerControl> invalidColors = new List<PlayerControl>();

                    foreach (var p in allPlayers)
                    {
                        totalPlayerCount++;
                        if (p.isDummy) dummyCount++;
                        else nonDummyCount++;

                        if (p.Data?.DefaultOutfit == null) continue;
                        var colorId = p.Data.DefaultOutfit.ColorId;
                        if (colorId < 0 || Palette.PlayerColors.Length <= colorId)
                        {
                            invalidColors.Add(p);
                        }
                    }
                    yield return null;

                    if (invalidColors.Count > 0)
                    {
                        var msg = GetString("Error.InvalidColor");
                        Logger.seeingame(msg);
                        msg += "\n" + string.Join(",", invalidColors.Select(p => $"{p.name}({p.Data.DefaultOutfit.ColorId})"));
                        Utils.SendMessage(msg);
                        yield break;
                    }
                    yield return null;

                    if (Options.CurrentGameMode == CustomGameMode.TaskBattle && TaskBattle.TaskBattleTeamMode.GetBool())
                    {
                        //チェック
                        var teamc = Math.Min(TaskBattle.TaskBattleTeamCount.GetFloat(), totalPlayerCount);
                        var playerc = totalPlayerCount / teamc;

                        //チーム数でプレイヤーが足りない場合
                        if (TaskBattle.TaskBattleTeamCount.GetFloat() > totalPlayerCount)
                        {
                            var msg = GetString("Warning.MoreTeamsThanPlayers");
                            Logger.seeingame(msg);
                            Logger.Warn(msg, "BeginGame");
                        }
                        //合計タスク数が足りない場合
                        if (TaskBattle.TaskBattleTeamWinType.GetBool() && Main.NormalOptions.TotalTaskCount * playerc < TaskBattle.TaskBattleTeamWinTaskc.GetFloat())
                        {
                            var msg = GetString("Warning.TBTask");
                            Logger.seeingame(msg);
                            Logger.Warn(msg, "BeginGame");
                        }
                        yield return null;
                    }
                    if (DebugModeManager.Spawndummy.GetBool() && DebugModeManager.EnableTOHfDebugMode.GetBool() && GameStates.IsLocalGame
                        && nonDummyCount == 1 && DebugModeManager.AmDebugger)
                    {
                        byte id = (byte)PlayerControl.AllPlayerControls.Count;
                        int targetDummyCount = DebugModeManager.Spawndummy.GetInt();

                        for (int i = dummyCount; i < targetDummyCount; i++)
                        {
                            if (id > 14) break;
                            var dummy = Object.Instantiate(AmongUsClient.Instance.PlayerPrefab);
                            dummy.isDummy = true;
                            dummy.PlayerId = id;
                            var playerinfo = GameData.Instance.AddDummy(dummy);
                            var colorid = (byte)((PlayerControl.LocalPlayer.Data.DefaultOutfit.ColorId + id) % 18);

                            dummy.NetTransform.enabled = true;
                            dummy.RpcSetColor(colorid);
                            dummy.RpcSetName($"<color={StringHelper.ColorCode(Palette.PlayerColors[colorid])}>{GetString(StringNames.Dummy)}</color>\n<size=65%>Id: {id}</size>");
                            dummy.GetComponent<DummyBehaviour>().enabled = true;

                            dummy.SetHat("", colorid);
                            dummy.SetVisor("", colorid);
                            dummy.SetSkin("", colorid);
                            dummy.SetPet("pet_HolidayHamPet");

                            id++;
                            AmongUsClient.Instance.Spawn(dummy);
                            playerinfo.RpcSetTasks(Array.Empty<byte>());

                            yield return null;
                        }
                    }

                    SystemMessageManager.TemplateManager.SendTemplate("Start", noErr: true);
                    yield return null;

                    foreach (var pc in allPlayers)
                    {
                        Utils.ApplySuffix(pc, false, true);
                        yield return null;
                    }

                    var check = Statistics.CheckAdd(true);
                    yield return null;

                    if (check is not "") Logger.seeingame(check);
                }
            }
            private static void SelectRandomMap()
            {
                if (Options.RandomMapsMode.GetBool() && !TaskBattle.AllMapMode.GetBool())
                {
                    var rand = IRandom.Instance;
                    List<byte> randomMaps = new();
                    /*TheSkeld   = 0
                    MIRAHQ     = 1
                    Polus      = 2
                    Dleks      = 3
                    TheAirShip = 4
                    TheFungle  = 5*/
                    if (Options.AddedTheSkeld.GetBool()) randomMaps.Add(0);
                    if (Options.AddedMiraHQ.GetBool()) randomMaps.Add(1);
                    if (Options.AddedPolus.GetBool()) randomMaps.Add(2);
                    // if (Options.AddedDleks.GetBool()) RandomMaps.Add(3);
                    if (Options.AddedTheAirShip.GetBool()) randomMaps.Add(4);
                    if (Options.AddedTheFungle.GetBool()) randomMaps.Add(5);

                    if (randomMaps.Count <= 0) return;
                    var mapsId = randomMaps[rand.Next(randomMaps.Count)];
                    Main.NormalOptions.MapId = mapsId;
                }
            }
            static void SelectRandomPreset()
            {
                if (Options.RandomPreset.GetBool())
                {
                    var rand = IRandom.Instance;
                    List<byte> randompresets = new();
                    if (Options.AddedPreset1.GetBool()) randompresets.Add(0);
                    if (Options.AddedPreset2.GetBool()) randompresets.Add(1);
                    if (Options.AddedPreset3.GetBool()) randompresets.Add(2);
                    if (Options.AddedPreset4.GetBool()) randompresets.Add(3);
                    if (Options.AddedPreset5.GetBool()) randompresets.Add(4);
                    if (Options.AddedPreset6.GetBool()) randompresets.Add(5);
                    if (Options.AddedPreset7.GetBool()) randompresets.Add(6);

                    if (randompresets.Count <= 0) return;
                    var presetId = randompresets[rand.Next(randompresets.Count)];
                    PresetOptionItem.Preset.SetValue(presetId);
                }
            }
        }

        [HarmonyPatch(typeof(GameStartManager), nameof(GameStartManager.ResetStartState))]
        class ResetStartStatePatch
        {
            public static bool Prefix(GameStartManager __instance)
            {
                __instance.StartCoroutine(Reset().SafeWrap().WrapToIl2Cpp());
                return !(TaskBattle.IsAllMapMode && Options.CurrentGameMode is CustomGameMode.TaskBattle);

                System.Collections.IEnumerator Reset()
                {
                    if (GameStates.IsCountDown)
                    {
                        Main.NormalOptions.KillCooldown = Options.DefaultKillCooldown;
                        var options = GameOptionsManager.Instance.gameOptionsFactory.ToBytes(GameOptionsManager.Instance.CurrentGameOptions, AprilFoolsMode.IsAprilFoolsModeToggledOn);
                        yield return null;
                        PlayerControl.LocalPlayer.RpcSyncSettings(options);
                    }
                    else
                    {
                        Utils.ApplySuffix(null, true);
                    }
                    yield break;
                }
            }
        }
        [HarmonyPatch(typeof(HostInfoPanel), nameof(HostInfoPanel.Update))]
        class HostInfoPanelUpdatePatch
        {
            static float time;
            public static bool Prefix(HostInfoPanel __instance)
            {
                if (!__instance) return false;
                var host = AmongUsClient.Instance?.GetHost();

                if (host?.PlayerName == null || host?.ColorId == null || Palette.PlayerColors.Length <= host.ColorId)
                {
                    __instance.playerName.text = "???";
                    return false;
                }
                return true;
            }
            public static void Postfix(HostInfoPanel __instance)
            {
                try
                {
                    if (!__instance) return;
                    var host = AmongUsClient.Instance?.GetHost();
                    var mark = "";

                    if (!AmongUsClient.Instance) return;

                    if (AmongUsClient.Instance.AmHost)
                    {
                        var nowname = __instance.playerName.text;
                        if (nowname.Contains(DataManager.player.Customization.Name) || (Main.nickName != "" && nowname.Contains(Main.nickName)))
                        { time = 0; }
                        else
                        {
                            time += Time.fixedDeltaTime;
                            if (3 <= time && Main.MessagesToSend.Count is 0)
                            {
                                Logger.Error("HostNameError", "HostNameError");
                                time = 0;
                                host.Character.RpcSetName(Main.nickName == "" ? DataManager.player.Customization.Name : Main.nickName);
                            }
                        }
                    }

                    if (SuddenDeathMode.SuddenTeamOption.GetBool())
                    {
                        var color = "#ffffff";
                        if (SuddenDeathMode.TeamRed.Contains(host.Character.PlayerId)) color = ModColors.codered;
                        if (SuddenDeathMode.TeamBlue.Contains(host.Character.PlayerId)) color = ModColors.codeblue;
                        if (SuddenDeathMode.TeamYellow.Contains(host.Character.PlayerId)) color = ModColors.codeyellow;
                        if (SuddenDeathMode.TeamGreen.Contains(host.Character.PlayerId)) color = ModColors.codegreen;
                        if (SuddenDeathMode.TeamPurple.Contains(host.Character.PlayerId)) color = ModColors.codepurple;
                        mark = $"  <{color}>★</color>";
                    }
                    var colorid = host?.ColorId ?? 0;
                    var colorr = Palette.PlayerColors.Length > colorid ? Palette.PlayerColors[colorid] : ModColors.White;
                    __instance.playerName.text = host == null ? "???" : $"<b>{host.PlayerName.Color(colorr)}{mark}</b>";
                }
                catch
                {
                    if (!__instance) return;
                    __instance.playerName.text = "???";
                }
            }
        }
    }

    [HarmonyPatch(typeof(TextBoxTMP), nameof(TextBoxTMP.SetText))]
    public static class HiddenTextPatch
    {
        private static void Postfix(TextBoxTMP __instance)
        {
            if (__instance.name == "GameIdText") __instance.outputText.text = new string('*', __instance.text.Length);
        }
    }

    [HarmonyPatch(typeof(IGameOptionsExtensions), nameof(IGameOptionsExtensions.GetAdjustedNumImpostors))]
    class UnrestrictedNumImpostorsPatch
    {
        public static bool Prefix(ref int __result)
        {
            __result = Main.NormalOptions.NumImpostors;
            return false;
        }
    }

    [HarmonyPatch(typeof(LobbyTimerExtensionUI), nameof(LobbyTimerExtensionUI.ShowLobbyTimer))]
    class ShowLobbyTimerPatch //呼ばれてるか不明
    {
        public static void Postfix(LobbyTimerExtensionUI __instance, [HarmonyArgument(0)] int timeRemainingSeconds)
        {
            //タイマー関連だからここに置かせて！
            GameStartManagerPatch.SetTimer(timeRemainingSeconds + 1);
        }
    }
}
