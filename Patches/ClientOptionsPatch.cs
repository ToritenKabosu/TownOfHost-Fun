using HarmonyLib;
using Rewired.Utils;
using TMPro;
using TownOfHost.Modules.ClientOptions;
using UnityEngine;

namespace TownOfHost
{
    [HarmonyPatch(typeof(OptionsMenuBehaviour), nameof(OptionsMenuBehaviour.Start))]
    public static class OptionsMenuBehaviourStartPatch
    {
        private static ClientActionItem ForceJapanese;
        private static ClientActionItem JapaneseRoleName;
        private static ClientActionItem UnloadMod;
        private static ClientActionItem DumpLog;
        private static ClientActionItem OpenLogFolder;
        private static ClientActionItem ForceEnd;
        private static ClientActionItem ModFeatureSettings;
        private static ClientActionItem UseWebHook;
        private static ClientActionItem Yomiage;
        private static ClientActionItem CustomName;
        private static ClientActionItem CustomSprite;
        private static ClientOptionItem HideSomeFriendCodes;
        public static ToggleButtonBehaviour StreamHopeButton;
        private static ClientActionItem ViewPingDetails;
        private static ClientActionItem DebugChatopen;
        private static ClientActionItem DebugSendAmout;
        private static ClientActionItem DebugTours;
        private static ClientActionItem ShowDistance;
        private static ClientActionItem FpsLimitRemoval;
        private static ClientActionItem AutoSaveScreenShot;
        private static ClientActionItem PreloadMapAssets;
        public static OptionsMenuBehaviour Instance;

        public static void Postfix(OptionsMenuBehaviour __instance)
        {
            Instance = __instance;

            if (__instance.DisableMouseMovement == null)
            {
                return;
            }

            if (ForceJapanese == null || ForceJapanese.ToggleButton == null)
            {
                ForceJapanese = ClientOptionItem.Create("ForceJapanese", Main.ForceJapanese, __instance, showTooltip: true);
            }
            if (JapaneseRoleName == null || JapaneseRoleName.ToggleButton == null)
            {
                JapaneseRoleName = ClientOptionItem.Create("JapaneseRoleName", Main.JapaneseRoleName, __instance, showTooltip: true);
            }
            if (DumpLog == null || DumpLog.ToggleButton == null)
            {
                if (Main.IsAndroid() is false)
                    DumpLog = ClientActionItem.Create("DumpLog", UtilsOutputLog.DumpLog, __instance, showTooltip: true);
            }
            if (OpenLogFolder == null || OpenLogFolder.ToggleButton == null)
            {
                if (Main.IsAndroid() is false)
                    OpenLogFolder = ClientActionItem.Create("OpenLogFolder", UtilsOutputLog.OpenLogFolder, __instance, showTooltip: true);
            }
            if (UnloadMod == null || UnloadMod.ToggleButton == null)
            {
                if (Main.IsAndroid() is false)
                {
                    UnloadMod = ClientActionItem.Create("UnloadMod", () =>
                    {
                        if (ModUnloaderScreen.Popup == null) ModUnloaderScreen.Init(__instance);
                        ModUnloaderScreen.Show();

                    }, __instance, showTooltip: true);
                }
            }
            if (ModFeatureSettings == null || ModFeatureSettings.ToggleButton == null)
            {
                ModFeatureSettings = ClientActionItem.Create("ModFeatureSettings", () =>
                {
                    if (ModFeatureSettingsScreen.SettingsScreen == null) ModFeatureSettingsScreen.Init(__instance);
                    ModFeatureSettingsScreen.Show();

                }, __instance, showTooltip: true);
            }
            if ((ForceEnd == null || ForceEnd.ToggleButton == null) && AmongUsClient.Instance.AmHost && !CustomSpawnEditor.ActiveEditMode)
            {
                ForceEnd = ClientActionItem.Create("ForceEnd", ForceEndProcess, __instance, showTooltip: true);
            }
            if (UseWebHook == null || UseWebHook.ToggleButton == null)
            {
                if (Main.IsAndroid() is false)
                    UseWebHook = ClientOptionItem.Create("UseWebHook", Main.UseWebHook, __instance, showTooltip: true);
            }
            if (Yomiage == null || Yomiage.ToggleButton == null)
            {
                if (Main.IsAndroid() is false)
                    Yomiage = ClientOptionItem.Create("UseYomiage", Main.UseYomiage, __instance, showTooltip: true);
            }
            if (CustomSprite == null || CustomSprite.ToggleButton == null)
            {
                CustomSprite = ClientOptionItem.Create("CustomSprite", Main.CustomSprite, __instance, additionalOnClickAction: () =>
                {
                    if (GameStates.InGame)
                        CustomButtonHud.BottonHud();
                }, showTooltip: true);
            }
            if (HideSomeFriendCodes == null || HideSomeFriendCodes.ToggleButton == null)
            {
                HideSomeFriendCodes = ClientOptionItem.Create("HideSomeFriendCodes", Main.HideSomeFriendCodes, __instance, additionalOnClickAction: null, showTooltip: true);
            }
            if (AutoSaveScreenShot == null || AutoSaveScreenShot.ToggleButton == null)
            {
                if (Main.IsAndroid() is false)
                    AutoSaveScreenShot = ClientOptionItem.Create("AutoSaveScreenShot", Main.AutoSaveScreenShot, __instance);
            }
            if ((PreloadMapAssets == null || PreloadMapAssets.ToggleButton == null) && !Main.IsAndroid())
            {
                PreloadMapAssets = ClientOptionItem.Create("PreloadMapAssets", Main.PreloadMapAssets, __instance, additionalOnClickAction: null);
            }
#if DEBUG
            if (ViewPingDetails == null || ViewPingDetails.ToggleButton == null)
            {
                ViewPingDetails = ClientOptionItem.Create("ViewPingDetails", Main.ViewPingDetails, __instance, debugOnly: true);
            }
            if (DebugChatopen == null || DebugChatopen.ToggleButton == null)
            {
                DebugChatopen = ClientOptionItem.Create("DebugChatopen", Main.DebugChatopen, __instance, debugOnly: true);
            }
            if (DebugSendAmout == null || DebugSendAmout.ToggleButton == null)
            {
                DebugSendAmout = ClientOptionItem.Create("DebugSendAmout", Main.DebugSendAmout, __instance, debugOnly: true);
            }
            if (ShowDistance == null || ShowDistance.ToggleButton == null)
            {
                ShowDistance = ClientOptionItem.Create("ShowDistance", Main.ShowDistance, __instance, debugOnly: true);
            }
            if (DebugTours == null || DebugTours.ToggleButton == null)
            {
                DebugTours = ClientOptionItem.Create("DebugTours", Main.DebugTours, __instance, debugOnly: true);
            }
            if (FpsLimitRemoval == null || FpsLimitRemoval.ToggleButton == null)
            {
                Application.targetFrameRate = Main.FpsLimitRemoval.Value ? -1 : 60;//起動時
                FpsLimitRemoval = ClientOptionItem.Create("FpsLimitRemoval", Main.FpsLimitRemoval, __instance, debugOnly: true, additionalOnClickAction: () =>
                {
                    Application.targetFrameRate = Main.FpsLimitRemoval.Value ? -1 : 60;//クリック時
                });
            }
#endif
            if ((CustomName == null || CustomName.ToggleButton == null) && Event.IsEventDay)
            {
                CustomName = ClientOptionItem.Create("CustomName", Main.CustomName, __instance);
            }
            if (SoundSettingsScreen.Music == null)
            {
                SoundSettingsScreen.Init(__instance);
            }
            if (StreamerHopeMenu.Popup == null)
            {
                StreamerHopeMenu.Init(__instance);
            }
            /*if (SplitSettingsScreen.SplitSettingsBar == null)
            {
                SplitSettingsScreen.Init(__instance);
            }*/

            if (StreamHopeButton.IsNullOrDestroyed())
            {
                StreamHopeButton = UnityEngine.Object.Instantiate(__instance.DisableMouseMovement, __instance.transform.FindChild("GeneralTab/MiscGroup"));
                StreamHopeButton.transform.localPosition = new(0f, 0.9264f, __instance.DisableMouseMovement.transform.localPosition.z);//左側:-1.3127f,1.5588f
                StreamHopeButton.transform.localScale = new(0.7f, 0.7f);
                StreamHopeButton.name = "StreamList";
                StreamHopeButton.Text.text = Translator.GetString("StreamList");
                StreamHopeButton.Background.color = Palette.ImpostorRed;
                StreamHopeButton.gameObject.SetActive(StreamerInfo.StreamURL is not "");
                var soundSettingsPassiveButton = StreamHopeButton.GetComponent<PassiveButton>();
                soundSettingsPassiveButton.OnClick = new();
                soundSettingsPassiveButton.OnClick.AddListener((System.Action)(() =>
                {
                    StreamerHopeMenu.Show(__instance);
                }));
            }

            if ((!AmongUsClient.Instance.AmHost || CustomSpawnEditor.ActiveEditMode) && ForceEnd != null)
                ForceEnd = null;
        }
        private static void ForceEndProcess()
        {
            if (CustomSpawnEditor.ActiveEditMode) return;
            //左シフトが押されているなら強制廃村
            if (Input.GetKey(KeyCode.LeftShift) || ((Main.ForcedGameEndColl != 0) && !GameStates.IsLobby))
            {
                GameManager.Instance.enabled = false;
                CustomWinnerHolder.WinnerTeam = CustomWinner.Draw;
                GameManager.Instance.RpcEndGame(GameOverReason.ImpostorDisconnect, false);
                return;
            }
            if (!GameStates.IsLobby) Main.ForcedGameEndColl++;
            Logger.Info($"廃村コール{Main.ForcedGameEndColl}回目", "fe");
            if (!GameStates.IsInGame) return;
            CustomWinnerHolder.ResetAndSetWinner(CustomWinner.Draw);
            GameManager.Instance.LogicFlow.CheckEndCriteria();
        }
    }

    [HarmonyPatch(typeof(OptionsMenuBehaviour), nameof(OptionsMenuBehaviour.Close))]
    public static class OptionsMenuBehaviourClosePatch
    {
        public static void Postfix()
        {
            if (ClientActionItem.CustomBackground != null)
            {
                ClientActionItem.CustomBackground.gameObject.SetActive(false);
            }
            if (ClientActionItem.VanillaOptionBackground != null)
            {
                ClientActionItem.VanillaOptionBackground.gameObject.SetActive(false);
            }
            ModUnloaderScreen.Hide();
            StreamerHopeMenu.Hide();
        }
    }
    [HarmonyPatch(typeof(OptionsMenuBehaviour), nameof(OptionsMenuBehaviour.Open))]
    public static class OptionsMenuBehaviourOpenPatch
    {
        public static void Prefix(OptionsMenuBehaviour __instance)
        {
            if (OptionsMenuBehaviourStartPatch.StreamHopeButton.IsNullOrDestroyed() is false)
            {
                OptionsMenuBehaviourStartPatch.StreamHopeButton.gameObject.SetActive(StreamerInfo.StreamURL is not "");
            }
            _ = new LateTask(() =>
            {
                if (!__instance || __instance.IsNullOrDestroyed()) return;
                // Musicとか消えるのの対応
                __instance.OpenTabGroup(0);
                // 見た目がおかしいのが気になるので
                if (__instance.Tabs != null && __instance.Tabs.Length > 0 && __instance.Tabs[0] != null)
                    __instance.Tabs[0].GetComponent<PassiveButton>()?.OnMouseOut?.Invoke();

                if (GameStates.IsLobby || GameStates.IsInGame)
                {
                    var returnButton = (__instance.transform.Find("ReturnToGameButton") ?? __instance.transform.Find("GeneralTab/ReturnToGameButton"))?.GetComponent<PassiveButton>();
                    if (returnButton != null)
                        returnButton.transform.parent = __instance.transform;
                }
            }, 0.05f, NoLog: true);
        }
    }

    [HarmonyPatch(typeof(OptionsMenuBehaviour), nameof(OptionsMenuBehaviour.Update))]
    public static class OptionsMenuBehaviourUpdatePatch
    {
        // 毎フレーム探すのでキャッシュ
        private static OptionsMenuBehaviour cachedMenu;
        private static PassiveButton cachedReturnButton;
        private static PassiveButton cachedLeaveButton;
        private static SpriteRenderer cachedReturnBg;
        private static BoxCollider2D cachedReturnCol;
        private static TextMeshPro cachedReturnText;
        private static ButtonRolloverHandler cachedLeaveHandler;
        private static int resolveCountdown;
        private const string ReturnButtonLabel = "<size=500%>x</size><size=20%> </size><size=0%>あ</size>\n<size=70%>\n</size>";

        private static void ResolveButtons(OptionsMenuBehaviour menu)
        {
            cachedReturnButton = (menu.transform.Find("ReturnToGameButton") ?? menu.transform.Find("GeneralTab/ReturnToGameButton"))?.GetComponent<PassiveButton>();
            cachedLeaveButton = menu.DisableMouseMovement.transform.parent.parent.parent.Find("LeaveGameButton")?.GetComponent<PassiveButton>();

            var bgTr = cachedReturnButton ? cachedReturnButton.transform.FindChild("Background") : null;
            cachedReturnBg = bgTr ? bgTr.GetComponent<SpriteRenderer>() : null;
            cachedReturnCol = cachedReturnButton ? cachedReturnButton.GetComponent<BoxCollider2D>() : null;
            var textTr = cachedReturnButton ? cachedReturnButton.transform.FindChild("Text_TMP") : null;
            cachedReturnText = textTr ? textTr.GetComponent<TextMeshPro>() : null;
            cachedLeaveHandler = cachedLeaveButton ? cachedLeaveButton.GetComponent<ButtonRolloverHandler>() : null;
        }

        public static void Prefix(OptionsMenuBehaviour __instance)
        {
            if (!__instance) return;

            if (cachedMenu != __instance)
            {
                cachedMenu = __instance;
                resolveCountdown = 0;
                ResolveButtons(__instance);
            }
            // 見つからない場合は30フレームごとに再探索
            else if (cachedReturnButton == null && --resolveCountdown <= 0)
            {
                resolveCountdown = 30;
                ResolveButtons(__instance);
            }
            var returnButton = cachedReturnButton;
            var leaveButton = cachedLeaveButton;

            var inGame = GameStates.IsLobby || GameStates.IsInGame || GameStates.IsFreePlay;

            bool ev = ClientActionItem.VanillaOptionBackground && ClientActionItem.VanillaOptionBackground.gameObject
                ? ClientActionItem.VanillaOptionBackground.gameObject.activeSelf
                : false;

            // ボタンの表示/非表示
            CheckAndSetAct(__instance.CensorChatButton ? __instance.CensorChatButton.gameObject : null, ev);
            CheckAndSetAct(__instance.EnableFriendInvitesButton ? __instance.EnableFriendInvitesButton.gameObject : null, ev);
            CheckAndSetAct(__instance.ColorBlindButton ? __instance.ColorBlindButton.gameObject : null, ev);
            CheckAndSetAct(__instance.StreamerModeButton ? __instance.StreamerModeButton.gameObject : null, ev);

            // ReturnToGameButton の処理
            if (returnButton)
            {
                CheckAndSetAct(returnButton.gameObject, true);
                returnButton.enabled = true;
                CheckAndSetPos(returnButton.transform, new(2.6f, 2.7f));

                if (cachedReturnBg) cachedReturnBg.size = new(0.5f, 0.5f);
                if (cachedReturnCol) cachedReturnCol.size = new(0.5f, 0.5f);
                // 変わっていなければ触らない
                if (cachedReturnText && cachedReturnText.text != ReturnButtonLabel) cachedReturnText.text = ReturnButtonLabel;

                // LeaveGameButton の処理
                if (leaveButton)
                {
                    var leavePos = leaveButton.transform.localPosition;
                    CheckAndSetPos(leaveButton.transform, new(0f, leavePos.y, leavePos.z));

                    if (cachedLeaveHandler) cachedLeaveHandler.OverColor = Color.red;
                }
            }

            // バニラテキスト
            if (ClientActionItem.VanillaText)
            {
                ClientActionItem.VanillaText.enabled = ev;
                CheckAndSetAct(ClientActionItem.VanillaText.gameObject, ev);
            }

            // BackButton
            if (__instance.BackButton)
            {
                __instance.BackButton.enabled = true;
                CheckAndSetAct(__instance.BackButton.gameObject, true);
            }

            SoundSettingsScreen.SyncFromSliders();

            // 位置調整
            var music = SoundSettingsScreen.Music;
            var sound = SoundSettingsScreen.Sound;
            var ambience = SoundSettingsScreen.Ambience;
            var mapTheme = SoundSettingsScreen.MapTheme;
            var modBtn = ClientActionItem.ModOptionsButton;
            var vanillaBtn = ClientActionItem.VanillaOptionsButton;
            var vanillaText = ClientActionItem.VanillaText;
            var censorBtn = __instance.CensorChatButton;
            var colorBlindBtn = __instance.ColorBlindButton;
            var friendBtn = __instance.EnableFriendInvitesButton;
            var streamerBtn = __instance.StreamerModeButton;
            var backBtn = __instance.BackButton;

            if (inGame)
            {
                if (music) CheckAndSetPos(music.transform, new(music.transform.localPosition.x, -0.1f));
                if (sound) CheckAndSetPos(sound.transform, new(sound.transform.localPosition.x, -0.5f));
                if (ambience) CheckAndSetPos(ambience.transform, new(ambience.transform.localPosition.x, -0.9f));
                if (mapTheme) CheckAndSetPos(mapTheme.transform, new(mapTheme.transform.localPosition.x, -1.3f));

                if (modBtn) CheckAndSetPos(modBtn.transform, new(1.2f, -1.82f, modBtn.transform.localPosition.z));
                if (vanillaBtn) CheckAndSetPos(vanillaBtn.transform, new(-1.2f, -1.82f, vanillaBtn.transform.localPosition.z));
                if (vanillaText) CheckAndSetPos(vanillaText.transform, new(0f, 1.08f, -5f));

                if (censorBtn) CheckAndSetPos(censorBtn.transform, new(-1.3f, 0.4f, -10f));
                if (colorBlindBtn) CheckAndSetPos(colorBlindBtn.transform, new(-1.3f, 0.8f, -10f));
                if (friendBtn) CheckAndSetPos(friendBtn.transform, new(1.3f, 0.4f, -10f));
                if (streamerBtn) CheckAndSetPos(streamerBtn.transform, new(1.3f, 0.8f, -10f));
                if (backBtn) CheckAndSetPos(backBtn.transform, new(2.7f, 2.78f, backBtn.transform.localPosition.z));
            }
            else
            {
                if (music) CheckAndSetPos(music.transform, new(music.transform.localPosition.x, -0.5f));
                if (sound) CheckAndSetPos(sound.transform, new(sound.transform.localPosition.x, -0.9f));
                if (ambience) CheckAndSetPos(ambience.transform, new(ambience.transform.localPosition.x, -1.3f));
                if (mapTheme) CheckAndSetPos(mapTheme.transform, new(mapTheme.transform.localPosition.x, -1.7f));

                if (modBtn) CheckAndSetPos(modBtn.transform, new(1.2f, -2.4f, modBtn.transform.localPosition.z));
                if (vanillaBtn) CheckAndSetPos(vanillaBtn.transform, new(-1.2f, -2.4f, vanillaBtn.transform.localPosition.z));
                if (vanillaText) CheckAndSetPos(vanillaText.transform, new(0f, 1.08f, -5f));

                if (censorBtn) CheckAndSetPos(censorBtn.transform, new(-1.3f, 1f, -10f));
                if (colorBlindBtn) CheckAndSetPos(colorBlindBtn.transform, new(-1.3f, 1.4f, -10f));
                if (friendBtn) CheckAndSetPos(friendBtn.transform, new(1.3f, 1f, -10f));
                if (streamerBtn) CheckAndSetPos(streamerBtn.transform, new(1.3f, 1.4f, -10f));
                if (backBtn && modBtn) CheckAndSetPos(backBtn.transform, new(-2.7f, 2.78f, modBtn.transform.localPosition.z));
            }

            void CheckAndSetAct(GameObject obj, bool active)
            {
                // 差分があるときだけ書く
                if (obj && obj.active != active) obj.SetActive(active);
            }
            void CheckAndSetPos(Transform t, Vector3 pos)
            {
                if (!t) return;
                var cur = t.localPosition;
                if (cur.x != pos.x || cur.y != pos.y || cur.z != pos.z) t.localPosition = pos;
            }
        }
    }
    [HarmonyPatch(typeof(OptionsMenuBehaviour), nameof(OptionsMenuBehaviour.OpenTabGroup))]
    public static class OptionsMenuBehaviourOpenTabGroupPatch
    {
        public static void Postfix(OptionsMenuBehaviour __instance, [HarmonyArgument(0)] int index)
        {
            if (__instance == null || !__instance || __instance.IsNullOrDestroyed()) return;

            if (ClientActionItem.VanillaOptionBackground && ClientActionItem.VanillaOptionBackground.gameObject)
                ClientActionItem.VanillaOptionBackground.gameObject.SetActive(false);

            var e = index == 0;
            if (SoundSettingsScreen.Music && SoundSettingsScreen.Music.gameObject != null) SoundSettingsScreen.Music.gameObject.SetActive(e);
            if (SoundSettingsScreen.Sound && SoundSettingsScreen.Sound.gameObject != null) SoundSettingsScreen.Sound.gameObject.SetActive(e);
            if (SoundSettingsScreen.Ambience && SoundSettingsScreen.Ambience.gameObject != null) SoundSettingsScreen.Ambience.gameObject.SetActive(e);
            if (SoundSettingsScreen.MapTheme && SoundSettingsScreen.MapTheme.gameObject != null) SoundSettingsScreen.MapTheme.gameObject.SetActive(e);

            // SortingOrderを変更
            var renderers = __instance.GetComponentsInChildren<SpriteRenderer>();
            if (renderers != null)
            {
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] != null) renderers[i].sortingOrder = 40;
                }
            }
            var texts = __instance.GetComponentsInChildren<TextMeshPro>();
            if (texts != null)
            {
                for (int i = 0; i < texts.Length; i++)
                {
                    if (texts[i] != null) texts[i].sortingOrder = 40;
                }
            }
        }
    }
    [HarmonyPatch(typeof(OptionsMenuBehaviour), nameof(OptionsMenuBehaviour.ResetText))]
    public static class OptionsMenuBehaviourResetTextPatch
    {
        public static bool Prefix(OptionsMenuBehaviour __instance)
        {
            var controlgroup = __instance.transform.FindChild("GeneralTab/ControlGroup");
            if (controlgroup == null || __instance.Tabs == null || __instance.Tabs.Length < 3) return true;
            // Sizeスライダーを非表示
            controlgroup.transform.FindChild("StickSizeSlider/")?.gameObject.SetActive(false);
            // 開き直す
            __instance.OpenTabGroup(1);
            __instance.OpenTabGroup(2);
            __instance.Tabs[2]?.GetComponent<PassiveButton>()?.OnMouseOut.Invoke();
            // 翻訳の修正
            controlgroup.transform.FindChild("JoystickModeButton/Text_TMP").GetComponent<TextMeshPro>().text = Translator.GetString(StringNames.SettingsMouseMode);
            controlgroup.transform.FindChild("TouchModeButton/Text_TMP").GetComponent<TextMeshPro>().text = Translator.GetString(StringNames.SettingsKeyboardMode);
            return false;
        }
    }
    /*
    [HarmonyPatch(typeof(ControllerManager), nameof(ControllerManager.OpenOverlayMenu))]
    public static class ControllerManagerOpenOverlayMenuPatch
    {
        public static bool Prefix(ControllerManager __instance)
        {
            var alc = GameObject.Find("Main Camera/Hud/Menu/AU_ControlMapper/Canvas/MainPageGroup/MainContent/MainContentInner/InputGridGroup/InputGridContainer/Container/ScrollRect/InputGridInnerGroup/ActionLabelColumn/");
            var labellist = alc.GetComponentsInChildren<Transform>(true)
                .Where(transform => transform.name == "InputGridLabel(Clone)")
                .Select(t => t.gameObject);
            return true;
        }
    }
    */
}
