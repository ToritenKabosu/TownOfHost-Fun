using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using AmongUs.Data;
using Assets.InnerNet;
using BepInEx.Unity.IL2CPP.Utils;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using HarmonyLib;
using TMPro;
using TownOfHost.Modules;
using TownOfHost.Modules.Extensions;
using TownOfHost.Patches;
using TownOfHost.Templates;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TownOfHost
{
    [HarmonyPatch(typeof(MainMenuManager))]
    public class MainMenuManagerPatch
    {
        public static MainMenuManager Instance { get; private set; }

        private static GameObject LoadingObj_base;
        public static Transform baseCrewmate;
        private static SpriteButton DiscordButton;
        private static SpriteButton GitHubButton;
        private static SpriteButton YoutubeButton;
        private static SpriteButton AchievementButton;
        private static SpriteButton MenuUpdateButton;
        private static PassiveButton NativeNewsButton;
        private static bool ShowingUnreadTooltip;

        //private static SimpleButton StatisticsButton;
        public static SimpleButton ModUpdateButton { get; private set; }
        public static SimpleButton ModUpdateDetailsButton;
        private static SpriteButton RegisterButton;
        public static GameObject Statistics_ScrollStuff;
        private static SimpleButton RoleInfoButton;
        //private static SimpleButton VersionChangeButton;
        //private static SimpleButton betaversionchange;
        public static TextMeshPro Statistics_TMP;
        public static GameObject VersionMenu;
        public static GameObject betaVersionMenu;
        public static AnnouncementPopUp updatea;
        public static TextMeshPro EscCloseText;
        private static SpriteButton BugReportButton;
        private static GameObject BugReportWindow;
        private static GameObject GameModeButtonsBackbutton;
        public static AnnouncementPopUp UpdateDetailsPopup;
        public static EjectMainMenu EjectButton;
        public static GameObject EjectButtongo;

        // TOHF Tab
        public static GameObject TOHFScreen = null;

        // Reactor
        public static GameObject ReactorVersionShower;
        public static TextMeshPro ReactorVersionShowerText;

        public static bool Initialized = false;
        #region
        [HarmonyPatch(nameof(MainMenuManager.Start)), HarmonyPostfix, HarmonyPriority(Priority.Normal)]
        public static void StartPostfix(MainMenuManager __instance)
        {
            Instance = __instance;
            Initialized = false;
            PrivacyPolicyScreenCore.SetCoroutineRunner(__instance);
            ModConsentMessage.Register();
            RemoteConfig.Start(__instance);
            try
            {
                __instance.StartCoroutine(MainMenuManagerStartPostfix(__instance).SafeWrap().WrapToIl2Cpp());
                EOSManager.Instance.StartCoroutine(Blacklist.FetchBlacklist().SafeWrap().WrapToIl2Cpp());
            }
            catch (Exception ex)
            {
                Logger.Exception(ex, "MainMenuManagerPatch");
            }
        }
        private static IEnumerator MainMenuManagerStartPostfix(MainMenuManager __instance)
        {
            JsonManager.RolesParseJson();
            CreateTOHFTabButton(__instance);

            int errorNumber = 0;
            var templateWaitFrames = 0;
            while (TMPTemplate.baseTMP == null || CredentialsPatch.TohfLogo == null)
            {
                if (++templateWaitFrames > 600) // 60fps想定で約10秒
                {
                    Logger.Error($"TMPTemplate.baseTMP or CredentialsPatch.TohfLogo was not ready (timeout). Skip mod menu UI. (baseTMP={TMPTemplate.baseTMP != null}, TohfLogo={CredentialsPatch.TohfLogo != null})", "MainMenuManagerPatch");
                    yield break;
                }
                yield return null;
            }

            string status = "";
            string nowLoadingText = "NowLoading_MainMenu".GetString();
            #region LoadingObject
            // tintの表示
            var tint = __instance.screenTint;
            /// 設定を一時的に上書き
            var tintColor = tint.color;
            tint.color = Color.black;
            tint.enabled = true;
            // Object作成
            GameObject nowloadingobj = null;
            if (LoadingObj_base != null) nowloadingobj = Object.Instantiate(LoadingObj_base, __instance.transform);
            else yield return CreateLoadingScreen().SafeWrap().WrapToIl2Cpp();
            yield return null;

            errorNumber = 1;

            // Textの位置修正
            var nowloading_text_tmp = nowloadingobj.transform.FindChild("Text_TMP");
            nowloading_text_tmp.gameObject.transform.localPosition = new(1.9455f, -0.6873f, 0f);
            // クルーのtransform修正
            var crewmate = nowloadingobj.transform.FindChild("Crewmate");
            if (crewmate != null)
            {
                crewmate.transform.localPosition = new(5.6109f, -2.0654f, 0f);
                crewmate.transform.localScale = new(0.5f, 0.5f, 0.5f);
            }
            nowloadingobj.gameObject.SetActive(true);

            // コルーチンの実行
            __instance.StartCoroutine(UpdateScreen().SafeWrap().WrapToIl2Cpp());
            IEnumerator UpdateScreen()
            {
                var tmp = nowloading_text_tmp.GetComponent<TextMeshPro>();
                while (!Initialized)
                {
                    // テキスト更新
                    tmp.text = $"{nowLoadingText}\n<size=70%><color=grey>{status}...</color></size>";
                    // クルーを歩かせる
                    if (crewmate != null)
                    {
                        if (crewmate.transform.localPosition.x < -1.40f) crewmate.transform.SetLocalX(5.6109f);
                        else crewmate.transform.SetLocalX(crewmate.transform.localPosition.x - 0.05f);
                    }
                    yield return null;
                }
                yield break;
            }

            IEnumerator CreateLoadingScreen()
            {
                // Objectの作成
                var obj = new GameObject("NowLoadingObj");
                obj.transform.parent = __instance.transform;
                obj.SetActive(false);


                // ロゴ
                var logo_obj = new GameObject("TOHF_Logo");
                logo_obj.transform.localPosition = new(1.9746f, 0.4509f, 0f);
                logo_obj.transform.parent = obj.transform;
                var logo_sr = logo_obj.AddComponent<SpriteRenderer>();
                logo_sr.sprite = UtilsSprite.LoadSprite(Event.April || Event.Special ? AprilManager.GetAprilSpritePath() : "TownOfHost.Resources.TownOfHost-Fun.png", 300f);
                yield return null;

                errorNumber = 2;

                // Textの追加
                var nowloading_text_tmp = TMPTemplate.Create(
                    "Text_TMP",
                    nowLoadingText,
                    Color.white,
                    fontSize: 2.5f,
                    setActive: true,
                    alignment: TextAlignmentOptions.Center,
                    parent: obj.transform
                    );
                nowloading_text_tmp.gameObject.transform.localPosition = new(1.9746f, -0.6873f, 0f);
                yield return null;

                errorNumber = 3;

                // crewの追加
                if (baseCrewmate == null)
                {
                    var lbm = Object.FindObjectsByType<LoadingBarManager>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
                    baseCrewmate = lbm != null ? lbm.transform.FindChild("Loading Bar/Canvas/Bar/Crewmate") : null;
                }
                Transform crewmate = null;
                if (baseCrewmate != null)
                {
                    crewmate = Object.Instantiate(baseCrewmate, obj.transform);
                    crewmate.name = "Crewmate";
                    crewmate.transform.localPosition = new(5.6109f, -2.0654f, 0f);
                    crewmate.transform.localScale = new(0.5f, 0.5f, 0.5f);
                    crewmate.GetComponent<SpriteRenderer>().flipX = true;
                }

                // Objectを保存
                LoadingObj_base = Object.Instantiate(obj);
                // 破棄されないように
                Object.DontDestroyOnLoad(LoadingObj_base);
                LoadingObj_base.name = "TOHF_LoadingScreenBase";
                LoadingObj_base.gameObject.SetActive(false);
                nowloadingobj = obj;

                yield break;
            }
            #endregion
            yield return null;
            errorNumber = 4;
            __instance.onlineButtons.gameObject.SetActive(false);

            try
            {
                status = "Creating base buttons";
                SimpleButton.SetBase(__instance.quitButton);
                SpriteButton.CreateBase();
                ToolTip.SetupC(__instance.transform);
                yield return null;

                errorNumber = 5;

                status = "Creating top buttons";
                var x = 5.4f;
                //Discordボタンを生成
                if (SpriteButton.IsNullOrDestroyed(DiscordButton))
                {
                    yield return CreateSpriteButton(
                        "DiscordButton",
                        new(x, -3.3117f, -6f),
                        UtilsSprite.LoadSprite("TownOfHost.Resources.DiscordButton.png"),
                        UtilsSprite.LoadSprite("TownOfHost.Resources.DiscordButton.png"),
                        () => Application.OpenURL(Main.DiscordInviteUrl),
                        button => DiscordButton = button,
                        isActive: Main.ShowDiscordButton,
                        scale: new(0.5f, 0.5f),
                        transform: CredentialsPatch.TohfLogo.transform.parent.parent.parent,
                        toolTip: "DiscordButtonTooltip"
                        );
                }
                DiscordButton.Button.gameObject.SetActive(false);

                errorNumber = 6;
                x -= 0.45f;
                // GitHubボタンを生成
                if (SpriteButton.IsNullOrDestroyed(GitHubButton))
                {
                    yield return CreateSpriteButton(
                        "GitHubButton",
                        new(x, -3.3117f, -6f),
                        UtilsSprite.LoadSprite("TownOfHost.Resources.GithubButton.png"),
                        UtilsSprite.LoadSprite("TownOfHost.Resources.GithubButton.png"),
                        () => Application.OpenURL("https://github.com/ToritenKabosu/TownOfHost-Fun"),
                        button => GitHubButton = button,
                        scale: new(0.5f, 0.5f),
                        transform: CredentialsPatch.TohfLogo.transform.parent.parent.parent,
                        toolTip: "GitHubButtonTooltip"
                        );
                }
                GitHubButton.Button.gameObject.SetActive(false);

                errorNumber = 8;
                x -= 0.45f;
                // Youtubeボタンを生成
                if (SpriteButton.IsNullOrDestroyed(YoutubeButton))
                {
                    yield return CreateSpriteButton(
                        "YoutubeButton",
                        new(x, -3.3117f, -6f),
                        UtilsSprite.LoadSprite("TownOfHost.Resources.YoutubeButton.png"),
                        UtilsSprite.LoadSprite("TownOfHost.Resources.YoutubeButton.png"),
                        () => Application.OpenURL("https://www.youtube.com/@TownOfHost-Fun"),
                        button => YoutubeButton = button,
                        scale: new(0.5f, 0.5f),
                        transform: CredentialsPatch.TohfLogo.transform.parent.parent.parent,
                        toolTip: "YoutubeButtonTooltip"
                        );
                }
                YoutubeButton.Button.gameObject.SetActive(false);

                errorNumber = 10;
                x -= 0.45f;
                // Role/Achievementボタンを生成
                if (SpriteButton.IsNullOrDestroyed(AchievementButton))
                {
                    yield return CreateSpriteButton(
                        "AchievementButton",
                        new(x, -3.3117f, -6f),
                        UtilsSprite.LoadSprite("TownOfHost.Resources.Role_AchievementsButton.png"),
                        UtilsSprite.LoadSprite("TownOfHost.Resources.Role_AchievementsButton.png"),
                        () => RoleInfoShower.CreateMenu(__instance),
                        button => AchievementButton = button,
                        "",
                        scale: new(0.5f, 0.5f),
                        transform: CredentialsPatch.TohfLogo.transform.parent.parent.parent,
                        toolTip: "AchievementButtonTooltip"
                        );
                }
                AchievementButton.Button.gameObject.SetActive(false);

                errorNumber = 12;
                x -= 0.45f;
                // update textボタンを生成
                if (SpriteButton.IsNullOrDestroyed(MenuUpdateButton))
                {
                    float rotate = 0f;

                    yield return CreateSpriteButton(
                        "MenuUpdateButton",
                        new(x, -3.3117f, -6f),
                        UtilsSprite.LoadSprite("TownOfHost.Resources.UpdateTextButton.png"),
                        UtilsSprite.LoadSprite("TownOfHost.Resources.UpdateTextButton.png"),
                        () =>
                        {
                            var modCompatibilityWarning = ModCompatibilityChecker.GetWarningText();
                            if (!string.IsNullOrEmpty(modCompatibilityWarning))
                            {
                                CredentialsPatch.VersionShowerStartPatch.SpecialEventText.text = modCompatibilityWarning;
                                CredentialsPatch.VersionShowerStartPatch.SpecialEventText.transform.localPosition = new(0f, -1.0f);
                            }
                            else
                            {
                                if (CredentialsPatch.VersionShowerStartPatch.w.Count == 0) CredentialsPatch.VersionShowerStartPatch.InitList();
                                CredentialsPatch.VersionShowerStartPatch.SpecialEventText.text = CredentialsPatch.VersionShowerStartPatch.Convert();
                                CredentialsPatch.VersionShowerStartPatch.SpecialEventText.transform.localPosition =
                                    (CredentialsPatch.VersionShowerStartPatch.SpecialEventText.text == "SpecialText15".GetString() ? new(3.1f, 1.43f) : new(0f, -1.0f));
                            }
                        },
                        button => MenuUpdateButton = button,
                        scale: new(0.5f, 0.5f),
                        transform: CredentialsPatch.TohfLogo.transform.parent.parent.parent,
                        toolTip: "MenuUpdateButtonTooltip"
                        );
                    MenuUpdateButton.Button.OnClick.AddListener((Action)(() =>
                    {
                        rotate = 360f;
                    }));
                    __instance.StartCoroutine(Rotate().SafeWrap().WrapToIl2Cpp());

                    IEnumerator Rotate()
                    {
                        var labelpos = MenuUpdateButton.Label.transform.position;

                        while (true)
                        {
                            if (rotate > 0f)
                            {
                                float amount = Mathf.Min(20f, rotate);

                                MenuUpdateButton.Button.transform.Rotate(0f, 0f, -amount);

                                MenuUpdateButton.Label.transform.rotation = Quaternion.identity;
                                MenuUpdateButton.Label.transform.position = labelpos;

                                rotate -= amount;
                            }

                            yield return null;
                        }
                    }
                }
                MenuUpdateButton.Button.gameObject.SetActive(false);

                errorNumber = 13;
                x -= 0.45f;
                if (SpriteButton.IsNullOrDestroyed(RegisterButton))
                {
                    yield return CreateSpriteButton(
                        "RegisterButton",
                        new(x, -3.3117f, -6f),
                        UtilsSprite.LoadSprite("TownOfHost.Resources.RegisterButton.png"),
                        UtilsSprite.LoadSprite("TownOfHost.Resources.RegisterButton.png"),
                        () =>
                        {
                            CloseOverlaysAndReturnToMain(__instance);
                            try { CredentialsPatch.TohfLogo.gameObject.SetActive(false); } catch { }
                            RegisterWindow.CreateMenu(__instance);
                            __instance.screenTint.enabled = true;
                            RegisterWindow.Show();
                        },
                        button => RegisterButton = button,
                        "",
                        scale: new(0.5f, 0.5f),
                        transform: CredentialsPatch.TohfLogo.transform.parent.parent.parent,
                        toolTip: "RegisterButtonTooltip"
                        );
                }
                RegisterButton.Button.gameObject.SetActive(false);

                x -= 0.45f;
                if (SpriteButton.IsNullOrDestroyed(BugReportButton))
                {
                    yield return CreateSpriteButton(
                        "BugReportButton",
                        new(x, -3.3117f, -6f),
                        UtilsSprite.LoadSprite("TownOfHost.Resources.BugReport.png"),
                        UtilsSprite.LoadSprite("TownOfHost.Resources.BugReport_Hover.png"),
                        () => AnnouncementBoard.OpenFromIcon(__instance),
                        button => BugReportButton = button,
                        scale: new(0.5f, 0.5f),
                        isActive: false,
                        transform: CredentialsPatch.TohfLogo.transform.parent.parent.parent
                        );
                }
                BugReportButton.Button.gameObject.SetActive(false);

                errorNumber = 14;

                status = "Creating bottom buttons";
                errorNumber = 15;

                /*if (SimpleButton.IsNullOrDestroyed(StatisticsButton))
                {
                    yield return CreateSimpleButton(
                        "StatisticsButton",
                        new Vector3(0, -2.6963f, -5f),
                        new(255, 242, 104, byte.MaxValue),
                        new(255, 248, 173, byte.MaxValue),
                        () =>
                        {
                            CloseOverlaysAndReturnToMain(__instance);
                            CredentialsPatch.TohfLogo.gameObject.SetActive(false);
                            __instance.screenTint.enabled = true;
                            Statistics_TMP.enabled = true;
                            Statistics_TMP.gameObject.SetActive(true);
                            Statistics_TMP.text = $"<size=60%>{SaveStatistics.ShowText()}";
                            Statistics_ScrollStuff.gameObject.SetActive(true);
                            var St_Scroller = Statistics_ScrollStuff.transform.GetChild(0);
                            Statistics_TMP.transform.parent = St_Scroller.GetChild(3).transform;
                            St_Scroller.GetChild(1).gameObject.SetActive(false);
                            St_Scroller.GetChild(2).gameObject.SetActive(false);
                            St_Scroller.localPosition = new(3.18f, -5.45f, 0.1473f);
                            St_Scroller.GetChild(0).localPosition = new(2.1f, 2.6f, 2f);
                            St_Scroller.GetChild(0).localScale = new Vector3(0.7f, 1, 0);
                            St_Scroller.GetChild(3).SetLocalY(0);
                            var ages = Statistics_TMP.text.Split("\n").Count();
                            St_Scroller.GetComponentInParent<Scroller>().ContentYBounds.max = ages > 16 ? (ages - 16) * 0.2438f : 0;
                        },
                        Translator.GetString("Statistics"),
                        button => StatisticsButton = button
                        );
                }
                StatisticsButton.Button.gameObject.SetActive(false);*/

                errorNumber = 17;

                //Updateボタンを生成
                if (SimpleButton.IsNullOrDestroyed(ModUpdateButton))
                {
                    yield return CreateSimpleButton(
                        "UpdateButton",
                        new(0f, -2.0f, 1f),
                        new(0, 202, 255, byte.MaxValue),
                        new(60, 255, 255, byte.MaxValue),
                        () =>
                        {
                            ModUpdateButton.Button.gameObject.SetActive(false);
                            ModUpdater.StartUpdate(ModUpdater.downloadUrl);
                        },
                        $"{Translator.GetString("updateButton")}\n{ModUpdater.latestTitle}",
                        button => ModUpdateButton = button,
                        new(2.5f, 1f),
                        isActive: false);
                }

                errorNumber = 18;

                // アップデート(詳細)ボタンを生成
                if (SimpleButton.IsNullOrDestroyed(ModUpdateDetailsButton))
                {
                    yield return CreateSimpleButton(
                        "UpdateDetailsButton",
                        new(1.3f, -1.9f, 1f),
                        new(153, 153, 153, byte.MaxValue),
                        new(209, 209, 209, byte.MaxValue),
                        () =>
                        {
                            if (UpdateDetailsPopup == null)
                            {
                                UpdateDetailsPopup = Object.Instantiate(__instance.announcementPopUp);
                            }
                            UpdateDetailsPopup.name = "Update Detail";
                            UpdateDetailsPopup.gameObject.SetActive(true);
                            UpdateDetailsPopup.AnnouncementListSlider.SetActive(false);
                            UpdateDetailsPopup.Title.text = "TOH-F " + ModUpdater.latestTitle;
                            UpdateDetailsPopup.AnnouncementBodyText.text = RegexHelper.GetRegex(@"\[(.*?)\]\(.*?\)").Replace(ModUpdater.body.Replace("#", "").Replace("**", ""), "$1");
                            UpdateDetailsPopup.DateString.text = "Latest Release";
                            UpdateDetailsPopup.SubTitle.text = "";
                            UpdateDetailsPopup.ListScroller.gameObject.SetActive(false);
                        },
                        "▽",
                        button => ModUpdateDetailsButton = button,
                        new(0.5f, 0.5f),
                        isActive: false);
                }

                errorNumber = 19;

                //同じバージョンの 安定ver,デバッグバージョンの切り替えの奴
                /*if (SimpleButton.IsNullOrDestroyed(betaversionchange))
                {
                    yield return CreateSimpleButton(
                        "betaversionchange",
                        new(-2.3f, -2.6963f, 1f),
                        new(0, 255, 183, byte.MaxValue),
                        new(60, 255, 183, byte.MaxValue),
                        () =>
                        {
                            #region action
                            CloseOverlaysAndReturnToMain(__instance);
                            CredentialsPatch.TohfLogo.gameObject.SetActive(false);
                            __instance.screenTint.enabled = true;
                            if (betaVersionMenu != null)
                            {
                                betaVersionMenu.SetActive(true);
                                return;
                            }
                            __instance.StartCoroutine(CreateVersionMenu().SafeWrap().WrapToIl2Cpp());

                            IEnumerator CreateVersionMenu()
                            {
                                betaVersionMenu = new GameObject("verPanel");
                                betaVersionMenu.transform.parent = __instance.gameModeButtons.transform.parent;
                                betaVersionMenu.transform.localPosition = new(-0.0964f, 0.1378f, 1f);
                                yield return null;

                                betaVersionMenu.SetActive(true);
                                {
                                    _ = ModUpdater.CheckRelease(all: true);

                                    var text = TMPTemplate.Create(
                                        "VersionMenu_ReleaseLoadingText",
                                        "VersionMenu_ReleaseLoadingText".GetString(),
                                        alignment: TextAlignmentOptions.TopLeft,
                                        setActive: true,
                                        parent: __instance.screenTint.transform
                                        );
                                    text.transform.localPosition = new(-0.9745f, -2.2478f, 0f);
                                    yield return null;

                                    int checkWaitFrames = 0;
                                    while (ModUpdater.isChecking && ++checkWaitFrames <= 1200) yield return null;
                                    Object.Destroy(text.gameObject);
                                }
                                if (ModUpdater.snapshots.Count == 0) yield break;

                                yield return CreateButtons().SafeWrap().WrapToIl2Cpp();
                            }
                            IEnumerator CreateButtons()
                            {
                                var text = TMPTemplate.Create(
                                        "VersionMenu_CreateButtonsText",
                                        "VersionMenu_CreateButtonsText".GetString(),
                                        alignment: TextAlignmentOptions.TopLeft,
                                        setActive: true,
                                        parent: __instance.screenTint.transform
                                        );
                                text.transform.localPosition = new(-0.9745f, -2.2478f, 0f);
                                yield return null;

                                int i = 0;
                                int snapshotCounts = ModUpdater.snapshots.Count;
                                foreach (var release in ModUpdater.snapshots)
                                {
                                    int column = i % 4;
                                    int row = i / 4;
                                    // X 座標と Y 座標を計算
                                    float x = -1.6891f + (1.6891f * column);
                                    float y = 0.8709f - (0.3927f * row);
                                    var button2 = SimpleButton.Create(
                                    betaVersionMenu.transform,
                                    release.TagName,
                                    new(x, y, 1f),
                                    release.TagName.Contains("S") ? new(0, 255, 183, byte.MaxValue) : new(0, 202, 255, byte.MaxValue),
                                    release.TagName.Contains("S") ? new(60, 255, 183, byte.MaxValue) : new(60, 255, 255, byte.MaxValue),
                                    () =>
                                    {
                                        if (release.DownloadUrl != null)
                                            ModUpdater.StartUpdate(release.DownloadUrl, release.OpenURL);
                                    },
                                    "v" + release.TagName.TrimStart('v').Trim('S').Trim('s') + (release.DownloadUrl == null ? "(ERROR)" : ""));
                                    i++;
                                    button2.Button.OnMouseOver.AddListener((Action)(() => ToolTip.Show(button2.Button, release.Info, null)));
                                    button2.Button.OnMouseOut.AddListener((Action)ToolTip.Hide);

                                    if (snapshotCounts < 10 || (snapshotCounts >= 10 && i % 2 == 0)) yield return null;
                                }
                                Object.Destroy(text.gameObject);
                                yield break;
                            }
                            #endregion
                        },
                        Translator.GetString("versionchangebutton"),
                        button => betaversionchange = button
                        );
                    betaversionchange.FontSize = 2;
                }
                betaversionchange.Button.gameObject.SetActive(false);*/

                errorNumber = 20;


                status = "Creating text objects";
                Statistics_TMP = TMPTemplate.Create(
                    "Statistisc",
                    "",
                    Color.white,
                    3f,
                    TextAlignmentOptions.TopLeft,
                    false,
                    null
                    );
                {
                    Statistics_TMP.transform.localPosition = new Vector3(0.8f, 1.7f);
                    // アウトライン適用
                    Statistics_TMP.fontMaterial.EnableKeyword("OUTLINE_ON");
                    Statistics_TMP.fontMaterial.SetColor("_OutlineColor", Color.white);
                    Statistics_TMP.fontMaterial.SetFloat("_OutlineWidth", 0.01f);
                }
                yield return null;

                errorNumber = 21;

                if (EscCloseText.IsDestroyedOrNull())
                {
                    EscCloseText = TMPTemplate.Create(
                        "EscCloseText",
                        "EscClose".GetString(),
                        Color.white,
                        alignment: TextAlignmentOptions.Right
                        );
                    EscCloseText.transform.localPosition = new(3.3f, 1.8f);
                }
                yield return null;

                errorNumber = 22;

                status = "Other setup";
                yield return CreateStreameMenu.CreateMenu(__instance).SafeWrap().WrapToIl2Cpp();

                errorNumber = 23;

                // フリープレイの無効化
                //var howToPlayButton = __instance.howToPlayButton;
                var freeplayButton = __instance.howToPlayButton.transform.parent.Find("FreePlayButton");
#if RELEASE
            if (freeplayButton != null)
            {
                var textm = freeplayButton.transform.FindChild("Text_TMP").GetComponent<TextMeshPro>();
                textm.DestroyTranslator();
                textm.text = Translator.GetString("EditCSp");

                freeplayButton.GetComponent<PassiveButton>().OnClick.AddListener((Action)(() => CustomSpawnEditor.ActiveEditMode = true));
            }
            // フリープレイが消えるのでHowToPlayをセンタリング | 消えないのでしません☆
            //howToPlayButton.transform.SetLocalX(0);
#endif
                yield return null;
#if false
                var csbutton = GameObject.Instantiate(freeplayButton, freeplayButton.parent);
                var textm = csbutton.transform.FindChild("Text_TMP").GetComponent<TextMeshPro>();
                textm.DestroyTranslator();
                textm.text = Translator.GetString("EditCSp");
                csbutton.transform.localPosition = new Vector3(2.8704f, -1.9916f);
                csbutton.transform.localScale = new Vector3(0.6f, 0.6f);
                yield return null;

                var pb = csbutton.GetComponent<PassiveButton>();
                pb.inactiveSprites.GetComponent<SpriteRenderer>().color = new(88, 101, 242, byte.MaxValue);
                pb.activeSprites.GetComponent<SpriteRenderer>().color = new(148, 161, byte.MaxValue, byte.MaxValue);
                pb.OnClick.AddListener((Action)(() => CustomSpawnEditor.ActiveEditMode = true));
                freeplayButton.GetComponent<PassiveButton>().OnClick.AddListener((Action)(() => CustomSpawnEditor.ActiveEditMode = false));//ボタンを生成
                yield return null;
#endif
                errorNumber = 24;
                const string ejectButtonPath = "MainUI/AspectScaler/EjectButtonMenu/";
                int ejectWaitFrames = 0;
                while (__instance.transform.FindChild(ejectButtonPath) == null)
                {
                    if (++ejectWaitFrames > 600)
                    {
                        Logger.Error($"EjectButtonMenu was not found (timeout): {ejectButtonPath}", "MainMenuManagerPatch");
                        yield break;
                    }
                    yield return null;
                }
                errorNumber = 25;
                EjectButton = __instance.transform.FindChild(ejectButtonPath).GetComponent<EjectMainMenu>();
                EjectButton.gameObject.SetActive(true);
                var scaler = EjectButton.transform.FindChild("AspectSize/Scaler").gameObject;
                scaler.transform.localPosition = new(3.8138f, -2.1382f);
                scaler.transform.localScale = new(0.4f, 0.4f, 1f);
                EjectButtongo = scaler.transform.FindChild("EjectButton").gameObject;
                EjectButtongo.SetActive(true);
                errorNumber = 26;
                var passivebtn = EjectButtongo.GetComponent<PassiveButton>();
                passivebtn.OnClick.AddListener((Action)(() =>
                {
                    _ = new LateTask(() =>
                    {
                        scaler.transform.FindChild("EjectButtonAnimated").gameObject.SetActive(false);
                        EjectButtongo.SetActive(true);
                        EjectButton.onCooldown = false;
                        if (EjectButton.cooldownCoroutine != null) EjectButton.StopCoroutine(EjectButton.cooldownCoroutine);

                    }, 0.2f, "", true);
                }));
                errorNumber = 100;
            }
            finally
            {
                if (errorNumber != 100)
                {
                    Logger.Error($"Error at {errorNumber} ({status})", "MainMenuManagerPatch");
                }

                Object.Destroy(nowloadingobj);
                tint.color = tintColor;
                tint.enabled = false;

                __instance.gameModeButtons.gameObject.SetActive(false);
                __instance.onlineButtons.gameObject.SetActive(false);
                __instance.enterCodeButtons.gameObject.SetActive(false);
                {
                    var freeplaypopover = __instance.freePlayButton.transform.parent.FindChild("FreeplayPopover");
                    if (freeplaypopover != null)
                    {
                        freeplaypopover.FindChild("Content")?.gameObject.SetActive(false);
                        freeplaypopover.FindChild("Background")?.gameObject.SetActive(false);
                    }
                }
                __instance.accountButtons.gameObject.SetActive(false);
                __instance.creditsScreen.gameObject.SetActive(false);

                try
                {
                    if (CredentialsPatch.TohfLogo != null) CredentialsPatch.TohfLogo.gameObject.SetActive(true);
                    if (CredentialsPatch.VersionShowerStartPatch.SpecialEventText != null) CredentialsPatch.VersionShowerStartPatch.SpecialEventText.gameObject.SetActive(true);
                    if (DiscordButton?.Button != null) DiscordButton.Button.gameObject.SetActive(true);
                    if (GitHubButton?.Button != null) GitHubButton.Button.gameObject.SetActive(true);
                    if (YoutubeButton?.Button != null) YoutubeButton.Button.gameObject.SetActive(true);
                    if (AchievementButton?.Button != null) AchievementButton.Button.gameObject.SetActive(true);
                    if (MenuUpdateButton?.Button != null) MenuUpdateButton.Button.gameObject.SetActive(true);
                    if (RegisterButton?.Button != null) RegisterButton.Button.gameObject.SetActive(true);
                    //StatisticsButton.Button.gameObject.SetActive(true);
                    //betaversionchange.Button.gameObject.SetActive(true);
                    //CreateStreameMenu.OpenMenu.Button.gameObject.SetActive(true);
                    //CreateStreameMenu.OpenMenu.Button.gameObject.SetActive(true);
                }
                catch (Exception ex)
                {
                    Logger.Exception(ex, "MainMenuManagerPatch-Finally");
                }

                Initialized = true;
            }

            // EnterCodeManagerを先に作ってしまう
            var entercodemanager = __instance.transform.FindChild("MainUI/AspectScaler/RightPanel/MaskedBlackScreen/EnterCodeButtons").GetComponent<EnterCodeManager>();
            yield return EnterCodeManagerPatch.OnEnablePrefix(entercodemanager).SafeWrap().WrapToIl2Cpp();

            // ほかのパッチ
            yield return ModUpdater.StartPostfix(__instance).SafeWrap().WrapToIl2Cpp();
            yield return VersionInfoManager.StartPostfix(__instance).SafeWrap().WrapToIl2Cpp();
        }

        private static GameObject TOHFTabButtonGO;


        private static void CreateTOHFTabButton(MainMenuManager instance)
        {
            if (TOHFTabButtonGO != null && TOHFTabButtonGO) return;

            var _settingsBtn = instance.settingsButton;
            var tohfGO = Object.Instantiate(_settingsBtn.gameObject, _settingsBtn.transform.parent);
            tohfGO.name = "TOHFButton";
            TOHFTabButtonGO = tohfGO;
            var container = _settingsBtn.transform.parent;
            var newsBtn = container.Find("NewsButton");
            var acountBtn = container.Find("AcountButton");
            var settingsBtn = container.Find("SettingsButton");
            if (newsBtn != null) NativeNewsButton = newsBtn.GetComponent<PassiveButton>();

            if (newsBtn != null)
            {
                newsBtn.localPosition = new Vector3(-0.8861f, -0.4f, 0f);
                newsBtn.localScale = new Vector3(0.41f, 0.8f, 1f);

                var newsFontPlacer = newsBtn.Find("FontPlacer");
                if (newsFontPlacer != null)
                {
                    newsFontPlacer.localPosition = new Vector3(-1.25f, -0.1f, 0f);
                    newsFontPlacer.localScale = new Vector3(1.5f, 1f, 1f);
                }

                var newsIcon = newsBtn.Find("Inactive/Icon");
                if (newsIcon != null)
                {
                    newsIcon.GetComponent<AspectPosition>().enabled = false;
                    newsIcon.localPosition = new Vector3(-1.45f, 0.02f, -1f);
                    newsIcon.localScale = new Vector3(1.1f, 0.5f, 0.5f);
                }

                var newsIconHighlight = newsBtn.Find("Highlight/Icon");
                if (newsIconHighlight != null)
                {
                    newsIconHighlight.GetComponent<AspectPosition>().enabled = false;
                    newsIconHighlight.localPosition = new Vector3(-1.45f, 0.02f, -1f);
                    newsIconHighlight.localScale = new Vector3(1.1f, 0.5f, 0.5f);
                }

                var newsNewItem = newsBtn.Find("NewItem");
                if (newsNewItem != null)
                {
                    newsNewItem.localPosition = new Vector3(2f, 0.1f, -3f);
                    newsNewItem.localScale = new Vector3(2f, 1f, 0f);

                    var newsNewItemSprite = newsNewItem.Find("Sprite");
                    if (newsNewItemSprite != null)
                    {
                        newsNewItemSprite.localPosition = Vector3.zero;
                        newsNewItemSprite.localScale = new Vector3(1f, 1f, 1.3f);
                    }
                }
            }
            else
            {
                Logger.Info("TOHF: NewsButton が見つかりませんでした", "TOHFTabButton");
            }

            if (acountBtn != null && settingsBtn != null)
            {
                settingsBtn.transform.localPosition = new Vector3(0f, -0.93f, 0f);
                settingsBtn.transform.localScale = new Vector3(0.84f, 0.84f, 1f);

                acountBtn.localPosition = settingsBtn.localPosition;
                acountBtn.localScale = settingsBtn.localScale;

                var acountFontPlacer = settingsBtn.Find("FontPlacer");
                var settingsFontPlacer = settingsBtn.Find("FontPlacer");
                if (acountFontPlacer != null)
                {
                    acountFontPlacer.localPosition = settingsFontPlacer.localPosition;
                    acountFontPlacer.localScale = settingsFontPlacer.localScale;
                }

                var acountIcon = settingsBtn.Find("Inactive/Icon");
                var settingsIcon = settingsBtn.Find("Inactive/Icon");
                if (acountIcon != null)
                {
                    acountIcon.GetComponent<AspectPosition>().enabled = false;
                    acountIcon.localPosition = settingsIcon.localPosition;
                    acountIcon.localScale = settingsIcon.localScale;
                }

                var acountIconHighlight = settingsBtn.Find("Highlight/Icon");
                var settingsIconHighlight = settingsBtn.Find("Highlight/Icon");
                if (acountIconHighlight != null)
                {
                    acountIconHighlight.GetComponent<AspectPosition>().enabled = false;
                    acountIconHighlight.localPosition = settingsIconHighlight.localPosition;
                    acountIconHighlight.localScale = settingsIconHighlight.localScale;
                }

                // Settings
                settingsBtn.localPosition = new Vector3(0.8861f, -0.4f, 0f);
                settingsBtn.localScale = new Vector3(0.41f, 0.8f, 1f);

                if (settingsFontPlacer != null)
                {
                    settingsFontPlacer.localPosition = new Vector3(-0.7f, -0.1f, 0f);
                    settingsFontPlacer.localScale = new Vector3(1.5f, 1f, 1f);
                }

                if (settingsIcon != null)
                {
                    settingsIcon.GetComponent<AspectPosition>().enabled = false;
                    settingsIcon.localPosition = new Vector3(-1.6f, 0.017f, -1f);
                    settingsIcon.localScale = new Vector3(0.8f, 0.4f, 0.4f);
                }

                if (settingsIconHighlight != null)
                {
                    settingsIconHighlight.GetComponent<AspectPosition>().enabled = false;
                    settingsIconHighlight.localPosition = new Vector3(-1.6f, 0.017f, -1f);
                    settingsIconHighlight.localScale = new Vector3(0.8f, 0.4f, 0.4f);
                }
            }
            else
            {
                Logger.Info("TOHF: AcountButtonまたはSettingsButton が見つかりませんでした", "TOHFTabButton");
            }

            tohfGO.transform.localPosition = new Vector3(0f, -1.47f, 0f);
            tohfGO.transform.localScale = new Vector3(0.84f, 0.84f, 1f);

            var tohfIcon = tohfGO.transform.Find("Inactive/Icon");
            if (tohfIcon != null)
            {
                var sr = tohfIcon.GetComponent<SpriteRenderer>();
                if (sr != null) sr.sprite = UtilsSprite.LoadSprite("TownOfHost.Resources.TOHF_TabButton.png", 115f);
            }

            var tohfIconHighlight = tohfGO.transform.Find("Highlight/Icon");
            if (tohfIconHighlight != null)
            {
                var srHighlight = tohfIconHighlight.GetComponent<SpriteRenderer>();
                if (srHighlight != null) srHighlight.sprite = UtilsSprite.LoadSprite("TownOfHost.Resources.TOHF_TabButton.png", 115f);
            }

            var translator = tohfGO.GetComponentInChildren<TextTranslatorTMP>(true);
            if (translator != null) translator.enabled = false;
            var tmp = tohfGO.GetComponentInChildren<TMPro.TextMeshPro>(true);
            if (tmp != null) tmp.text = "TownOfHost-Fun"; //TOHFボタンの名前はここで変える
            var passiveBtn = tohfGO.GetComponent<PassiveButton>();
            if (passiveBtn != null)
            {
                passiveBtn.OnClick = new UnityEngine.UI.Button.ButtonClickedEvent();
                passiveBtn.OnClick.AddListener((Action)(() => OpenTOHFScreen(instance)));
            }

            tohfGO.SetActive(true);
        }
        private static void OpenTOHFScreen(MainMenuManager instance)
        {
            instance.gameModeButtons.gameObject.SetActive(false);
            instance.onlineButtons.gameObject.SetActive(false);
            instance.accountButtons.gameObject.SetActive(false);
            instance.creditsScreen.gameObject.SetActive(false);
            //if (betaVersionMenu != null) betaVersionMenu.SetActive(false);
            if (Statistics_TMP != null) Statistics_TMP.gameObject.SetActive(false);
            if (Statistics_ScrollStuff != null) Statistics_ScrollStuff.SetActive(false);
            CreateStreameMenu.CloseMenu();

            instance.screenTint.enabled = true;


            if (!TOHFScreen)
                CreateTOHFScreen(instance);

            CloseOverlaysAndReturnToMain(instance);
            // 報告画面が開いたままだと重なって表示されるので閉じる
            try
            {
                TownOfHost.BugReportWindow.Hide(instance);
                CredentialsPatch.TohfLogo.gameObject.SetActive(false);
            }
            catch { }
            instance?.screenTint.enabled = true;
            TOHFScreen?.SetActive(true);
        }

        public static bool OpenNativeNews()
        {
            if (NativeNewsButton == null) return false;
            NativeNewsButton.OnClick.Invoke();
            return true;
        }
        private static void CreateTOHFScreen(MainMenuManager instance)
        {
            TOHFScreen = Object.Instantiate(
                instance.accountButtons.gameObject,
                instance.accountButtons.transform.parent);
            TOHFScreen.name = "TOHFScreen";
            TOHFScreen.SetActive(false);
            for (int i = TOHFScreen.transform.childCount - 1; i >= 0; i--)
                Object.Destroy(TOHFScreen.transform.GetChild(i).gameObject);
            var divider = Object.Instantiate(instance.transform.FindChild("MainUI/AspectScaler/RightPanel/MaskedBlackScreen/GameModeButtons/Divider").GetComponent<SpriteRenderer>(), TOHFScreen.transform);
            divider.transform.localPosition = new(0.4845f, 1.9327f);
            var text = TMPTemplate.Create($"{Main.ForkId}-Text",
                $"<b>{Main.ModName}</b>",
                fontSize: 3.6f,
                alignment: TextAlignmentOptions.TopLeft,
                setActive: true,
                parent: TOHFScreen.transform
                );
            text.transform.localPosition = new(-1.1664f, 2.3864f, divider.transform.localPosition.z);

            // ボタンのリスト
            var entries = new (bool active, string label, Action action)[]
            {
                (
                    true,
                    Translator.GetString("Statistics"),
                    () =>
                    {
                        TOHFScreen?.SetActive(false);
                        instance.screenTint.enabled = true;
                        Statistics_TMP.enabled = true;
                        Statistics_TMP.gameObject.SetActive(true);
                        Statistics_TMP.text = $"<size=60%>{SaveStatistics.ShowText()}";
                        Statistics_ScrollStuff.gameObject.SetActive(true);
                        var St_Scroller = Statistics_ScrollStuff.transform.GetChild(0);
                        Statistics_TMP.transform.parent = St_Scroller.GetChild(3).transform;
                        St_Scroller.GetChild(1).gameObject.SetActive(false);
                        St_Scroller.GetChild(2).gameObject.SetActive(false);
                        St_Scroller.localPosition = new(3.18f, -5.45f, 0.1473f);
                        St_Scroller.GetChild(0).localPosition = new(2.1f, 3.6f, 2f);
                        St_Scroller.GetChild(0).localScale = new Vector3(0.7f, 1, 0);
                        St_Scroller.GetChild(3).SetLocalY(0);
                        var ages = Statistics_TMP.text.Split("\n").Count();
                        St_Scroller.GetComponentInParent<Scroller>().ContentYBounds.max =
                            ages > 16 ? (ages - 16) * 0.2438f : 0;
                    }
                ),
                (
                    true,
                    "STREAM",
                    () =>
                    {
                        TOHFScreen?.SetActive(false);
                        instance.screenTint.enabled = true;
                        CreateStreameMenu.OpenMenu?.Button?.gameObject.SetActive(false);
                        CreateStreameMenu.OpenMenu?.Button?.OnClick.Invoke();
                    }
                ),
                (
                    true,
                    Translator.GetString("bugreportbutton"),
                    () =>
                    {
                        TOHFScreen?.SetActive(false);
                        try { CredentialsPatch.TohfLogo.gameObject.SetActive(false); } catch { }
                        TownOfHost.BugReportWindow.CreateMenu(instance);
                        instance.screenTint.enabled = true;
                        TownOfHost.BugReportWindow.Show(instance);
                    }
                ),
                (
                    true,
                    Translator.GetString("versionchangebutton"),
                    () =>
                    {
                        TOHFScreen?.SetActive(false);
                        try { CredentialsPatch.TohfLogo.gameObject.SetActive(false); } catch { }
                        instance.screenTint.enabled = true;
                        if (betaVersionMenu != null)
                        {
                            betaVersionMenu.SetActive(true);
                            return;
                        }
                        instance.StartCoroutine(CreateStreameMenu.CreateMenu(instance).SafeWrap().WrapToIl2Cpp());
                    }
                ),
            };

            const float rowSpacing = 0.78f;
            const float startY = 1.41f;

            for (int i = 0; i < entries.Length; i++)
            {
                int row = i / 2;
                float x = i % 2 == 0 ? -1.52f : 1.52f;
                float y = startY - row * rowSpacing;

                var (active, label, action) = entries[i];
                if (!active) continue;

                var captured = action;

                var btn = Object.Instantiate(instance.playButton, TOHFScreen.transform);
                btn.transform.localPosition = new Vector3(x, y, 0f);
                btn.OnClick = new();
                btn.OnClick.AddListener(captured);
                btn.buttonText.DestroyTranslator();
                btn.buttonText.text = label;
                btn.transform.FindChild("Inactive/Icon").GetComponent<SpriteRenderer>().sprite = null;
                btn.transform.FindChild("Highlight/Icon").GetComponent<SpriteRenderer>().sprite = null;
                btn.gameObject.SetActive(true);
                /*SimpleButton.Create(
                    TOHFScreen.transform,
                    $"TOHFBtn_{i}",
                    new Vector3(x, y, 0f),
                    new Color32(0, 202, 200, 255),
                    new Color32(60, 230, 230, 255),
                    captured,
                    label,
                    true);*/

                if (btn != null)
                {
                    btn.transform.localScale = new Vector3(0.75f, 0.75f, 1f);
                    btn.buttonText.fontSize = label == "STREAM" ? 2.4f : label.Length > 5 ? 1.8f : 2.4f;
                }
            }
        }

        /// <summary>TOHロゴの子としてボタンを生成</summary>
        /// <param name="name">オブジェクト名</param>
        /// <param name="normalColor">普段のボタンの色</param>
        /// <param name="hoverColor">マウスが乗っているときのボタンの色</param>
        /// <param name="action">押したときに発火するアクション</param>
        /// <param name="label">ボタンのテキスト</param>
        /// <param name="scale">ボタンのサイズ 変更しないなら不要</param>
        public static SimpleButton CreateSimpleButton(
            string name,
            Vector3 localPosition,
            Color32 normalColor,
            Color32 hoverColor,
            Action action,
            string label,
            Vector2? scale = null,
            bool isActive = true,
            Transform transform = null)
        {
            SimpleButton button = SimpleButton.Create(
                transform == null ? CredentialsPatch.TohfLogo.transform : transform,
                name,
                localPosition,
                normalColor,
                hoverColor,
                action,
                label,
                isActive);

            if (scale.HasValue) button.Scale = scale.Value;
            return button;
        }

        /// <summary>TOHロゴの子としてボタンを生成</summary>
        /// <param name="name">オブジェクト名</param>
        /// <param name="normalColor">普段のボタンの色</param>
        /// <param name="hoverColor">マウスが乗っているときのボタンの色</param>
        /// <param name="action">押したときに発火するアクション</param>
        /// <param name="label">ボタンのテキスト</param>
        /// <param name="scale">ボタンのサイズ 変更しないなら不要</param>
        public static IEnumerator CreateSimpleButton(
            string name,
            Vector3 localPosition,
            Color32 normalColor,
            Color32 hoverColor,
            Action action,
            string label,
            Action<SimpleButton> callback,
            Vector2? scale = null,
            bool isActive = true,
            Transform transform = null,
            string toolTip = "")
        {
            SimpleButton button = null;
            yield return SimpleButton.Create(
                transform == null ? CredentialsPatch.TohfLogo.transform : transform,
                name,
                localPosition,
                normalColor,
                hoverColor,
                action,
                label,
                b => button = b,
                isActive);

            if (scale.HasValue) button.Scale = scale.Value;
            callback?.Invoke(button);

            if (!string.IsNullOrEmpty(toolTip))
            {
                button.Button.OnMouseOver.AddListener((System.Action)(() => ToolTip.CustomShow(button.Button, toolTip.GetString(), new(button.Button.transform.position.x, button.Button.transform.position.y + 0.2f, button.Button.transform.position.z), Instance.transform)));
                button.Button.OnMouseOut.AddListener((System.Action)(() => ToolTip.HideC()));
            }

            yield return null;
        }

        private static IEnumerator CreateSpriteButton(
            string name,
            Vector3 localPosition,
            Sprite normalSprite,
            Sprite hoverSprite,
            Action action,
            Action<SpriteButton> callback,
            string label = "",
            Vector2? scale = null,
            bool isActive = true,
            Transform transform = null,
            PassiveButton @base = null,
            string toolTip = "")
        {
            SpriteButton button = null;

            yield return SpriteButton.Create(
                transform == null ? CredentialsPatch.TohfLogo.transform : transform,
                name,
                localPosition,
                normalSprite,
                hoverSprite,
                action,
                label,
                b => button = b,
                isActive,
                @base);

            if (scale.HasValue) button.Scale = scale.Value;
            callback?.Invoke(button);

            if (!string.IsNullOrEmpty(toolTip))
            {
                button.Button.OnMouseOver.AddListener((System.Action)(() => ToolTip.CustomShow(button.Button, toolTip.GetString(), new(button.Button.transform.position.x, button.Button.transform.position.y + 0.2f, button.Button.transform.position.z), Instance.transform)));
                button.Button.OnMouseOut.AddListener((System.Action)(() => ToolTip.HideC()));
            }

            yield return null;
        }

        [HarmonyPatch(nameof(MainMenuManager.OpenFindGame))]
        [HarmonyPrefix]
        public static bool ClickFindGame()
        {
            return !(VersionInfoManager.version == null || VersionInfoManager.allversion.DisableMM
            || (VersionInfoManager.allversion != null && VersionInfoManager.allversion.DisableMM));
        }
        [HarmonyPatch(nameof(MainMenuManager.OpenEnterCodeMenu))]
        [HarmonyPrefix]
        public static bool ClickOpenEnterCodeMenu()
        {
            return !(VersionInfoManager.version != null && VersionInfoManager.version.DisableRoomJoin == true
            && VersionInfoManager.allversion != null && VersionInfoManager.allversion.DisableRoomJoin == true);
        }
        [HarmonyPatch(nameof(MainMenuManager.ClickBackOnline))]
        [HarmonyPostfix]
        public static void ClickBackOnline(MainMenuManager __instance)
        {
            __instance.ResetScreen();
        }
        // プレイメニュー，アカウントメニュー，クレジット画面が開かれたらロゴとボタンを消す
        [HarmonyPatch(nameof(MainMenuManager.OpenGameModeMenu))]
        [HarmonyPatch(nameof(MainMenuManager.OpenAccountMenu))]
        [HarmonyPatch(nameof(MainMenuManager.OpenCredits))]
        [HarmonyPatch(nameof(MainMenuManager.OpenOnlineMenu))]
        [HarmonyPatch(nameof(MainMenuManager.GoBackCreateGame))]
        [HarmonyPatch(nameof(MainMenuManager.OpenEnterCodeMenu))]
        [HarmonyPatch(nameof(MainMenuManager.OpenRedeemCodeMenu))]
        [HarmonyPostfix]
        public static void OpenMenuPostfix(MainMenuManager __instance)
        {
            CreateStreameMenu.CloseMenu();
            var Findbuttongo = GameObject.Find("MainMenuManager/MainUI/AspectScaler/RightPanel/MaskedBlackScreen/OnlineButtons/AspectSize/Scaler/Find Game Button");

            var codebuttongo = GameObject.Find("MainMenuManager/MainUI/AspectScaler/RightPanel/MaskedBlackScreen/OnlineButtons/AspectSize/Scaler/Enter Code Button");
            var Codebutton = codebuttongo.transform.GetComponent<PassiveButton>();

            var createbuttongameobject = GameObject.Find("MainMenuManager/MainUI/AspectScaler/RightPanel/MaskedBlackScreen/OnlineButtons/AspectSize/Scaler/Create Lobby Button");
            var createbutton = createbuttongameobject.transform.GetComponent<PassiveButton>();

            var Lineobject = GameObject.Find("MainMenuManager/MainUI/AspectScaler/RightPanel/MaskedBlackScreen/OnlineButtons/AspectSize/Scaler/Line");
            if (Lineobject) Lineobject.SetActive(false);
            if (Findbuttongo) Findbuttongo.SetActive(false);
            if (!Main.AllowModClient && codebuttongo) codebuttongo.SetActive(false);

            if (createbuttongameobject)
            {
                createbuttongameobject.transform.localPosition = new(0f, Main.AllowModClient ? 1.3312f : 0.35f, createbuttongameobject.transform.localPosition.z);

#pragma warning disable CS0162
                if (!Main.AllowModClient)
                    createbuttongameobject.transform.localScale = new(1.1f, 1.1f, createbuttongameobject.transform.localScale.z);
#pragma warning restore CS0162

                var version = VersionInfoManager.version;
                var allVersion = VersionInfoManager.allversion;

                if (codebuttongo)
                    codebuttongo.transform.localPosition = new(0f, -0.662f, codebuttongo.transform.localPosition.z);

                if (Codebutton && VersionInfoManager.version != null && VersionInfoManager.version.DisableRoomJoin == true)
                {
                    var buttonCollider = Codebutton.GetComponent<BoxCollider2D>();
                    buttonCollider.offset = new(100f, 100f);
                }
                if (Main.IsAndroid())
                {
                    //    createbutton.GetComponent<BoxCollider2D>().offset = new(100f, 100);
                }

                if (CredentialsPatch.TohfLogo != null)
                {
                    CredentialsPatch.TohfLogo.gameObject.SetActive(false);
                }
                if (VersionMenu != null)
                    VersionMenu.SetActive(false);
                //if (betaVersionMenu != null)
                //    betaVersionMenu.SetActive(false);
                if (Statistics_TMP.gameObject != null)
                    Statistics_TMP.gameObject.SetActive(false);
                if (Statistics_ScrollStuff?.gameObject != null)
                    Statistics_ScrollStuff?.gameObject.SetActive(false);

                {
                    var warning = GameObject.Find("MainMenuManager/MainUI/AspectScaler/RightPanel/MaskedBlackScreen/OnlineButtons/AspectSize/CrossplayWarning");
                    warning.SetActive(true);
                    var TMPobjct = GameObject.Find("MainMenuManager/MainUI/AspectScaler/RightPanel/MaskedBlackScreen/OnlineButtons/AspectSize/CrossplayWarning/CrossPlayText/Text_TMP");

                    var TMP = TMPobjct.transform.GetComponent<TextMeshPro>();
                    var cantJoin = VersionInfoManager.version != null && VersionInfoManager.version.DisableRoomJoin == true;
                    cantJoin |= VersionInfoManager.allversion != null && VersionInfoManager.allversion.DisableRoomJoin == true;
                    var text = Main.IsAndroid() ? Translator.GetString("CantAndroidCreateGame") : cantJoin ? Translator.GetString("CantPublickAndJoin") : "";
                    TMP.SetText(text);
                    _ = new LateTask(() => TMP.SetText(text), 0.05f, "Set", true);
                    if (text == "") warning.SetActive(false);
                }
            }
        }
        [HarmonyPatch(nameof(MainMenuManager.OpenGameModeMenu)), HarmonyPostfix]
        public static void OpenGameModeMenuPostfix(MainMenuManager __instance)
        {
            if (GameModeButtonsBackbutton == null)
            {
                var basebackbutton = GameObject.Find("MainMenuManager/MainUI/AspectScaler/RightPanel/MaskedBlackScreen/OnlineButtons/Header/BackButton");
                GameModeButtonsBackbutton = Object.Instantiate(basebackbutton, __instance.gameModeButtons.transform.FindChild("Header"));
                GameModeButtonsBackbutton.SetActive(true);
                GameModeButtonsBackbutton.name = "GameModeButtonsBackbutton";
                var basepb = basebackbutton.GetComponent<PassiveButton>();
                basepb.OnClick = new();
                basepb.OnClick.AddListener((Action)(() =>
                {
                    __instance.OpenGameModeMenu();
                }));
                var tmp = GameModeButtonsBackbutton.transform.FindChild("ModeText").GetComponent<TextMeshPro>();
                tmp.DestroyTranslator();
                tmp.text = Translator.GetString("Close");
            }
            OptionsMenuBehaviourStartPatch.Instance = null;
        }
        [HarmonyPatch(nameof(MainMenuManager.ResetScreen)), HarmonyPostfix]
        public static void ResetScreenPostfix(MainMenuManager __instance)
        {
            if (CredentialsPatch.TohfLogo != null)
            {
                CredentialsPatch.TohfLogo?.gameObject?.SetActive(true);
            }
            if (VersionMenu != null)
                VersionMenu.SetActive(false);
            /*if (betaVersionMenu != null)
                betaVersionMenu.SetActive(false);*/
            if (Statistics_TMP != null)
                Statistics_TMP?.gameObject.SetActive(false);
            if (Statistics_ScrollStuff != null)
                Statistics_ScrollStuff?.gameObject.SetActive(false);
            if (TOHFScreen)
                TOHFScreen.SetActive(false);
            CreateStreameMenu.CloseMenu();
            OptionsMenuBehaviourStartPatch.Instance = null;

            EjectMainMenu ejectbutton = null;
            if ((ejectbutton = Object.FindAnyObjectByType<EjectMainMenu>()) != null)
            {
                ejectbutton.gameObject.SetActive(true);
                var ejectbuttongo = ejectbutton.transform.FindChild("AspectSize/Scaler/EjectButton").gameObject;
                ejectbuttongo.SetActive(true);
            }
        }
        public static void DestroyButton()
        {
            VersionMenu = null;
            //betaVersionMenu = null;
            TOHFScreen = null;
            TOHFTabButtonGO = null;
        }

        // ここからESC関連のみ追加/変更

        // 共通クローズ（Esc/キャンセル/送信後などから呼ぶ）
        public static void CloseOverlaysAndReturnToMain(MainMenuManager __instance)
        {
            try
            {
                // 背景解除・ロゴ復帰・Escヒント非表示
                if (__instance?.screenTint != null) __instance.screenTint.enabled = false;
                try { CredentialsPatch.TohfLogo.gameObject.SetActive(true); } catch { }

                if (EscCloseText != null)
                {
                    EscCloseText.enabled = false;
                    EscCloseText.gameObject.SetActive(false);
                }

                // バージョン切り替えUI
                //if (betaVersionMenu != null) betaVersionMenu.SetActive(false);

                // アカウントメニュー
                if (__instance.accountButtons != null) __instance.accountButtons.SetActive(false);

                // TOHFスクリーン
                if (TOHFScreen) TOHFScreen.SetActive(false);

                // 統計
                if (Statistics_TMP?.enabled == true)
                {
                    Statistics_TMP.enabled = false;
                    Statistics_ScrollStuff.SetActive(false);
                }

                // Stream 関連
                if (CreateStreameMenu.JoinWord?.isActiveAndEnabled == true)
                {
                    try
                    {
                        CreateStreameMenu.JoinWord.gameObject.SetActive(false);
                        CreateStreameMenu.JoinWordTitle.gameObject.SetActive(false);
                        CreateStreameMenu.NowURLText.gameObject.SetActive(false);
                        CreateStreameMenu.NowURLTitle.gameObject.SetActive(false);
                        CreateStreameMenu.RemoveWord.gameObject.SetActive(false);
                        CreateStreameMenu.RemoveWordTitle.gameObject.SetActive(false);
                        CreateStreameMenu.SetURL.Button.gameObject.SetActive(false);
                    }
                    catch { }
                }

                // BugReport を閉じる（存在する場合）
                try { TownOfHost.BugReportWindow.Hide(__instance); } catch { }

                // 入力フォーカス解除
                try
                {
                    var es = UnityEngine.EventSystems.EventSystem.current;
                    if (es != null) es.SetSelectedGameObject(null);
                }
                catch { }

                EjectButton?.gameObject.SetActive(true);
                EjectButtongo?.SetActive(true);

            }
            catch (Exception ex)
            {
                try { Logger.Exception(ex, "CloseOverlaysAndReturnToMain"); } catch { }
            }
        }
        #endregion

        public static void ChangeLanguage()
        {
            BugReportButton?.Label.text = Translator.GetString(Translator.GetKeyByValue(BugReportButton?.Label.text));
            SimpleButton[] simpleButtons = new SimpleButton[]
            {
                ModUpdateButton,
                ModUpdateDetailsButton,
                //betaversionchange,
                //StatisticsButton
            };
            foreach (var simplebtn in simpleButtons)
            {
                if (simplebtn?.Label != null)
                {
                    simplebtn.Label.text = Translator.GetString(Translator.GetKeyByValue(simplebtn.Label.text));
                }
            }
            EscCloseText.text = Translator.GetString(Translator.GetKeyByValue(EscCloseText.text));
        }

        [HarmonyPatch(nameof(MainMenuManager.LateUpdate)), HarmonyPostfix, HarmonyPriority(Priority.Low)]
        public static void LateUpdatePostfix(MainMenuManager __instance)
        {
            if (!Initialized) return;

            if (!SpriteButton.IsNullOrDestroyed(BugReportButton))
            {
                var logo = CredentialsPatch.TohfLogo;
                var showButton = AnnouncementBoard.HasAnnouncements
                                 && logo != null
                                 && logo.gameObject.activeInHierarchy;
                BugReportButton.Button.gameObject.SetActive(false);

                if (showButton && AnnouncementBoard.HasUnreadAnnouncements)
                {
                    if (ToolTip.objC != BugReportButton.Button
                        || ToolTip.buttonC?.Button?.gameObject?.activeSelf != true)
                    {
                        ToolTip.CustomShow(
                            BugReportButton.Button,
                            AnnouncementBoard.UnreadTooltipText,
                            new(
                                BugReportButton.Button.transform.position.x,
                                BugReportButton.Button.transform.position.y + 0.2f,
                                BugReportButton.Button.transform.position.z),
                            Instance.transform);
                    }
                    ShowingUnreadTooltip = true;
                }
                else if (ShowingUnreadTooltip)
                {
                    ToolTip.HideC();
                    ShowingUnreadTooltip = false;
                }
            }

            {
                // modでサポートされていない言語が設定されている場合、強制的に英語に
                if (!LanguageSetterPatch.modsupportedlangs.Contains((int)TranslationController.Instance.currentLanguage.languageID)
                    && DisconnectPopup.InstanceExists
                    && !Object.FindObjectOfType<TimeOutableScreen>(true).gameObject.activeSelf)
                {
                    SupportedLangs befonelang = SupportedLangs.English;
                    var optmenu = Object.FindObjectOfType<OptionsMenuBehaviour>(true);
                    optmenu.gameObject.SetActive(true);
                    optmenu.transform.FindChild("DataTab").gameObject.SetActive(true);
                    var langsetter = Object.FindObjectOfType<LanguageSetter>(true);
                    langsetter.gameObject.SetActive(true);
                    befonelang = TranslationController.Instance.currentLanguage.languageID;
                    var engilishbtn = langsetter.transform.FindChild("Slider/Inner").gameObject
                        .GetComponentsInChildren<LanguageButton>()
                        .First();
                    langsetter.SetLanguage(engilishbtn);
                    DisconnectPopup.Instance.ShowCustom($"""
                        The selected language is not currently supported by {Main.ForkId},
                        so the language has been changed to English.
                        You can change the language from Settings -> Data -> Language.
                        """);
                    langsetter.gameObject.SetActive(false);
                    optmenu.transform.FindChild("DataTab").gameObject.SetActive(false);
                    optmenu.gameObject.SetActive(false);
                }
            }
            TownOfHost.BugReportWindow.Update();

            // 破棄済みのUnityオブジェクトは ?. をすり抜けるので、明示的に比較する
            if (EjectButton != null) EjectButton.gameObject.SetActive(true);
            if (EjectButtongo != null) EjectButtongo.SetActive(true);

            // 統計と問い合わせを消す
            if (!__instance.screenTint.enabled
                || __instance.PlayOnlineButton.isActiveAndEnabled
                || __instance.accountStatsButton.isActiveAndEnabled)
            {
                Statistics_TMP.enabled = false;
                Statistics_ScrollStuff?.SetActive(false);

                TownOfHost.BugReportWindow.Hide(__instance);
                TownOfHost.RegisterWindow.Hide();
            }

            if (__instance.PlayOnlineButton.isActiveAndEnabled == false && __instance.accountStatsButton.isActiveAndEnabled == false)
            {
                // BugReportWindowが出ている場合もEscヒントを出す（ESC関連の追加）
                bool bugReportActive =
                    (TownOfHost.BugReportWindow.TitleInput != null &&
                     !TownOfHost.BugReportWindow.TitleInput.IsDestroyedOrNull() &&
                     TownOfHost.BugReportWindow.TitleInput.isActiveAndEnabled)
                    || (TownOfHost.BugReportWindow.ContentInput != null &&
                        !TownOfHost.BugReportWindow.ContentInput.IsDestroyedOrNull() &&
                        TownOfHost.BugReportWindow.ContentInput.isActiveAndEnabled)
                    || TownOfHost.BugReportWindow.CategoryTitleText != null &&
                        !TownOfHost.BugReportWindow.CategoryTitleText.IsDestroyedOrNull() &&
                        TownOfHost.BugReportWindow.CategoryTitleText.isActiveAndEnabled;
                bool registerActive = RegisterWindow.GuideText != null &&
                        !RegisterWindow.GuideText.IsDestroyedOrNull() &&
                        RegisterWindow.GuideText.isActiveAndEnabled;

                if (/*(betaVersionMenu != null &&
                    !betaVersionMenu.IsDestroyedOrNull() &&
                    betaVersionMenu.activeSelf) ||*/
                    (Statistics_TMP != null &&
                    !Statistics_TMP.IsDestroyed() &&
                    Statistics_TMP?.isActiveAndEnabled == true)
                    // 長いけどnullチェック入れないと落ちちゃうので
                    || (CreateStreameMenu.JoinWord != null &&
                    !CreateStreameMenu.JoinWord.IsDestroyedOrNull() &&
                    CreateStreameMenu.JoinWord.isActiveAndEnabled)
                    || bugReportActive || registerActive
                    || TOHFScreen != null && TOHFScreen.gameObject.activeSelf
                    || __instance.accountButtons != null && __instance.accountButtons.gameObject.activeSelf
                    )
                {
                    EscCloseText.enabled = true;
                    EscCloseText.gameObject.SetActive(true);
                }
                else
                {
                    EscCloseText.enabled = false;
                    EscCloseText.gameObject.SetActive(false);
                }
            }
            else
            {
                EscCloseText.enabled = false;
                EscCloseText.gameObject.SetActive(false);
            }

            // escで閉じられるようにした
            if (Input.GetKeyDown(KeyCode.Escape) && __instance.screenTint.enabled)
            {
                // プレイの方ならreturn
                if (__instance.PlayOnlineButton?.isActiveAndEnabled == true) return;

                // 共通クローズ（ESC関連の置き換え）
                CloseOverlaysAndReturnToMain(__instance);
            }

            // サブマージド
            // https://github.com/NuclearPowered/Reactor/blob/9bd370bfc10d666431efdb70f4cd02f0d9eefe91/Reactor/Patches/ReactorVersionShower.cs#L51
            if (SubmergedPatch.IsPluginLoaded)
            {
                if (ReactorVersionShower.IsDestroyedOrNull())
                    ReactorVersionShower = GameObject.Find("ReactorVersion");

                // 見つからない場合のNullRef防止
                if (ReactorVersionShower != null)
                {
                    if (ReactorVersionShowerText.IsDestroyedOrNull())
                        ReactorVersionShowerText = ReactorVersionShower.GetComponent<TextMeshPro>();

                    if (ReactorVersionShowerText != null)
                    {
                        ReactorVersionShowerText.enabled = false;
                        if (ReactorVersionShowerText.gameObject.active) ReactorVersionShowerText.gameObject.SetActive(false);
                    }
                }
            }

            // Enter Code メニュー
            var serverList = EnterCodeManagerPatch.ServerList;
            var serverOnlyCheck = EnterCodeManagerPatch.vServerOnlyCheckBox;
            if (serverList != null)
                serverList.gameObject.SetActive(serverOnlyCheck != null && serverOnlyCheck.IsChecked);
        }
    }

    public class ModNews
    {
        public int Number;
        public int BeforeNumber;
        public string Title;
        public string SubTitle;
        public string ShortTitle;
        public string Text;
        public string Date;

        public Announcement ToAnnouncement()
        {
            var result = new Announcement
            {
                Number = Number,
                Title = Title,
                SubTitle = SubTitle,
                ShortTitle = ShortTitle,
                Text = Text,
                Language = (uint)DataManager.Settings.Language.CurrentLanguage,
                Date = Date,
                Id = "ModNews"
            };

            return result;
        }
    }
    public class JsonModNews
    {
        public JsonModNews(int Number, string Title, string SubTitle, string ShortTitle,
            string Text, string Date)
        {
            var news = new ModNews
            {
                Number = Number,
                Title = Title,
                SubTitle = SubTitle,
                ShortTitle = ShortTitle,
                Text = Text,
                Date = Date
            };
            ModNewsHistory.JsonAndAllModNews.Add(news);
        }
    }
    class EjectMainMenuCache
    {
        public static List<Texture2D> ValidLabels;
        public static List<Texture2D> ValidCustomAbilityButtons;
        public static List<Texture2D> ValidCustomKillButtons;
        public static List<Texture2D> ValidCustomVentButtons;
        public static void Cache()
        {
            var allrole = CustomRolesHelper.AllStandardRoles;
            ValidLabels = allrole
                .Select(r => UtilsTexture.LoadTexture(UtilsSprite.GetLabelPath(r.ToString())))
                .Where(s => s != null)
                .ToList();
            ValidCustomAbilityButtons = allrole
                .Select(r => UtilsTexture.LoadTexture(UtilsSprite.GetButtonPath($"{r}_Ability")))
                .Where(s => s != null)
                .ToList();
            ValidCustomKillButtons = allrole
                .Select(r => UtilsTexture.LoadTexture(UtilsSprite.GetButtonPath($"{r}_Kill")))
                .Where(s => s != null)
                .ToList();
            ValidCustomVentButtons = allrole
                .Select(r => UtilsTexture.LoadTexture(UtilsSprite.GetButtonPath($"{r}_Vent")))
                .Where(s => s != null)
                .ToList();
        }
    }

    [HarmonyPatch(typeof(EjectMainMenu), nameof(EjectMainMenu.EjectCrewmate))]
    class EjectMainMenuEjectCrewmatePatch
    {
        public static int i = 0;
        public static bool Prefix(EjectMainMenu __instance)
        {
            //クールダウン処理を消したver  // pressStateがnullになっていてエラーが発生していたためエラーを発生させないためにっ
            PlayerParticle playerParticle = __instance.pool.Get<PlayerParticle>();
            PlayerMaterial.SetColors(IRandom.Instance.Next(0, 18), (Renderer)(object)playerParticle.myRend); // (0~17)
            __instance.PlacePlayer(playerParticle, initial: false);
            return false;
        }
        public static void Postfix(EjectMainMenu __instance)
        {
            if (i >= 5) return;

            try
            {
                i++;
                __instance.pressState?.SetActive(false);
                __instance.ejectButton?.SetActive(true);
                __instance.onCooldown = false;
                if (10 < i && i < 60)
                {
                    for (int j = 0; j < 5; j++)
                    {
                        __instance.EjectCrewmate();
                    }

                    i = 0;
                }
            }
            catch { }
        }
    }
    [HarmonyPatch(typeof(EjectMainMenu), nameof(EjectMainMenu.PlacePlayer))]
    class EjectMainMenuEjectPlacePlayerPatch
    {
        public static Shader Shader = null;
        public static void Postfix(EjectMainMenu __instance, PlayerParticle part)
        {
            var chance = IRandom.Instance.Next(5);
            float size = 0.01f + (0.0002f * IRandom.Instance.Next(30));
            if (Shader is null) Shader = part.myRend.material.shader;
            part.myRend.material.shader = Shader;
            part.myRend.sharedMaterial.shader = Shader;

            Shader shader = Shader.Find("Sprites/Default");
            if (chance is 1 or 2)
            {
                var sprite = UtilsSprite.LoadSprite(EjectMainMenuCache.ValidLabels[IRandom.Instance.Next(EjectMainMenuCache.ValidLabels.Count)]);
                part.myRend.material.shader = shader;
                part.myRend.sharedMaterial.shader = shader;
                part.myRend.sprite = sprite;
                part.myRend.transform.localScale = new(size, size);
            }
            if (chance is 3 or 4)
            {
                var list = IRandom.Instance.Next(3) switch
                {
                    0 => EjectMainMenuCache.ValidCustomAbilityButtons,
                    1 => EjectMainMenuCache.ValidCustomKillButtons,
                    2 => EjectMainMenuCache.ValidCustomVentButtons,
                    _ => null
                };
                if (list.Count > 0)
                {
                    var sprite = UtilsSprite.LoadSprite(list[IRandom.Instance.Next(list.Count)]);
                    part.myRend.material.shader = shader;
                    part.myRend.sharedMaterial.shader = shader;
                    part.myRend.sprite = sprite;
                    part.myRend.transform.localScale = new(size, size);
                }
            }
            {
                // 縦には飛び過ぎないように
                if (part.velocity.y > 5f) part.velocity = new(part.velocity.x, 5f);
                if (part.velocity.y < -5f) part.velocity = new(part.velocity.x, -5f);
                // 横移動のスピードが速すぎないように
                if (part.velocity.x < -6.5f) part.velocity = new(-6.5f, part.velocity.y);
            }
        }
    }
}