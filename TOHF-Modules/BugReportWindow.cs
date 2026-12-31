using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using BepInEx.Unity.IL2CPP.Utils;
using HarmonyLib;
using TMPro;
using TownOfHost.Templates;
using UnityEngine;
using UnityEngine.Networking;
using static TownOfHost.Translator;
using Object = UnityEngine.Object;

namespace TownOfHost
{
    internal static class BugReportWindow
    {
        public static TextBoxTMP TitleInput;
        public static TextBoxTMP ContentInput;
        public static TextMeshPro TitleText;
        public static SimpleButton SendButton;
        public static TextMeshPro CategoryTitleText;
        public static TextMeshPro BugReportCategoryText;
        public static TextMeshPro OtherCategoryText;
        public static SpriteRenderer Divider1;
        //public static SpriteRenderer Divider2;
        public static SimpleButton CategoryBtnInGame;
        public static SimpleButton CategoryBtnOther;
        public static SimpleButton CategoryBtnQuestion;
        public static SimpleButton CategoryBtnSuggestion;
        public static SimpleButton CategoryBackButton;
        public static SimpleButton OpenConfigButton;
        private static SimpleButton ConfirmYesButton;
        private static SimpleButton ConfirmNoButton;
        private static SimpleButton ResultCloseButton;
        private static SimpleButton ResultBackButton;
        private static SimpleButton OpenWebsiteButton;
        private static GameObject LoadingEffectGO;
        private static readonly string BaseDivider = "MainUI/AspectScaler/RightPanel/MaskedBlackScreen/GameModeButtons/Divider";

        private static bool LoadingPrevActive;
        private static bool HasPrevActive;
        private static bool IsSending;
        private static string PendingTitle;
        private static string PendingContent;
        private static string SelectedCategoryKey = null;
        private static readonly string KeyTitle = "bugreport_input_title";
        private static readonly string KeyContent = "bugreport_input_content";
        private static readonly string KeySend = "bugreport_send";
        private static readonly string KeyCancel = "bugreport_cancel";
        private static readonly string KeyWindowTitle = "bugreport_title";
        private static readonly string KeySelectCategoryTitle = "bugreport_select_category_title";
        private static readonly string KeyBugReportCategoryTitle = "bugreport_bugreport_category_title";
        private static readonly string KeyOtherCategoryTitle = "bugreport_other_category_title";
        private static readonly string KeyCatInGame = "bugreport_cat_ingame";
        private static readonly string KeyCatOther = "bugreport_cat_other";
        private static readonly string KeyCatQuestion = "bugreport_cat_question";
        private static readonly string KeyCatSuggestion = "bugreport_cat_suggestion";
        private static readonly string KeyBack = "bugreport_back";
        private static readonly string KeyConfirmQuestion = "bugreport_confirm_question";
        private static readonly string KeyYes = "bugreport_yes";
        private static readonly string KeyNo = "bugreport_no";
        private static readonly string KeySending = "bugreport_sending";
        private static readonly string KeyAuthenticating = "bugreport_authenticating";
        private static readonly string KeyOpenConfig = "bugreport_open_config";
        private static readonly string KeyResultClose = "bugreport_result_close";
        private static readonly string KeyResultBack = "bugreport_result_back";
        private static readonly string KeyOpenWebsite = "bugreport_open_website";
        private const string ReportUrlBase = "https://townofhost-fun-bot.onrender.com";
        private const string WebsiteUrlBase = "https://town-of-host-fun.web.app";
        private const string FirestoreLogsUrl =
            "https://firestore.googleapis.com/v1/projects/town-of-host-fun/databases/(default)/documents/logs";
        private const string FirebaseApiKey = "AIzaSyDKgR6WBaqx3p4xoMFdGZiZPqoPA5DE7JY";
        private const string SignUpUrl = "https://identitytoolkit.googleapis.com/v1/accounts:signUp";
        private const string RefreshTokenUrl = "https://securetoken.googleapis.com/v1/token";
        private const int MaxLogBytes = 4 * 1024 * 1024;
        private const int MaxTotalSendBytes = 3 * 1000 * 1000;
      
        private const int MaxSendBytes = 800 * 1000;
        private const int MaxSendParts = 5;
        private static string LastReportVersion;
        private static string LastReportUrl;
        #region Create / Show / Hide

        public static void CreateMenu(MainMenuManager mainmenumanager)
        {
            var textbox = GameObject.Find("AccountManager/AccountTab/AccountWindow/SubWindows/EditName/NameText");

            if (TitleInput == null && textbox != null)
            {
                TitleInput = Object.Instantiate(textbox, mainmenumanager.screenTint.transform).GetComponent<TextBoxTMP>();
                DestroyNameMono(TitleInput.gameObject);
                TitleInput.name = "BugReport_TitleInput";
                TitleInput.gameObject.SetActive(false);
                TitleInput.allowAllCharacters = true;
                TitleInput.AllowSymbols = true;
                TitleInput.AllowPaste = true;
                TitleInput.characterLimit = 120;
                TitleInput.SetText(GetString(KeyTitle));
            }

            if (ContentInput == null && textbox != null)
            {
                ContentInput = Object.Instantiate(textbox, mainmenumanager.screenTint.transform).GetComponent<TextBoxTMP>();
                DestroyNameMono(ContentInput.gameObject);
                ContentInput.name = "BugReport_ContentInput";
                ContentInput.gameObject.SetActive(false);
                ContentInput.allowAllCharacters = true;
                ContentInput.AllowSymbols = true;
                ContentInput.AllowPaste = true;
                ContentInput.characterLimit = 2000;
                ContentInput.SetText(GetString(KeyContent));
            }

            if (TitleText == null)
            {
                TitleText = TMPTemplate.Create(
                    "BugReport_Title",
                    GetString(KeyWindowTitle),
                    Color.white,
                    2.5f,
                    TMPro.TextAlignmentOptions.Center,
                    false,
                    mainmenumanager.screenTint.transform
                );
                TitleText.gameObject.SetActive(false);
            }

            if (SimpleButton.IsNullOrDestroyed(SendButton))
            {
                SendButton = MainMenuManagerPatch.CreateSimpleButton(
                    "BugReport_SendButton",
                    new Vector3(2f, -2f, -5f),
                    new Color32(0, 202, 255, byte.MaxValue),
                    new Color32(60, 255, 255, byte.MaxValue),
                    () => OnSendClicked(mainmenumanager),
                    GetString(KeySend),
                    transform: mainmenumanager.screenTint.transform
                );
                SendButton.Button.gameObject.SetActive(false);
            }

            if (CategoryTitleText == null)
            {
                CategoryTitleText = TMPTemplate.Create(
                    "BugReport_SelectCategoryTitle",
                    GetString(KeySelectCategoryTitle),
                    Color.white,
                    3.3f,
                    TMPro.TextAlignmentOptions.Left,
                    false,
                    mainmenumanager.screenTint.transform
                );
                CategoryTitleText.fontStyle = TMPro.FontStyles.Bold;
                CategoryTitleText.gameObject.SetActive(false);
            }

            if (BugReportCategoryText == null)
            {
                BugReportCategoryText = TMPTemplate.Create(
                    "BugReport_BugReportCategoryText",
                    GetString(KeyBugReportCategoryTitle),
                    Color.white,
                    3.0f,
                    TMPro.TextAlignmentOptions.Left,
                    false,
                    mainmenumanager.screenTint.transform
                );
                BugReportCategoryText.gameObject.SetActive(false);
            }

            if (OtherCategoryText == null)
            {
                OtherCategoryText = TMPTemplate.Create(
                    "BugReport_OtherCategoryText",
                    GetString(KeyOtherCategoryTitle),
                    Color.white,
                    3.0f,
                    TMPro.TextAlignmentOptions.Left,
                    false,
                    mainmenumanager.screenTint.transform
                );
                OtherCategoryText.gameObject.SetActive(false);
            }

            if (Divider1 == null)
            {
                Divider1 = Object.Instantiate(mainmenumanager.transform.FindChild(BaseDivider).GetComponent<SpriteRenderer>(), mainmenumanager.screenTint.transform);
            }

            /*if (Divider2 == null)
            {
                Divider2 = Object.Instantiate(mainmenumanager.transform.FindChild(BaseDivider).GetComponent<SpriteRenderer>(), mainmenumanager.screenTint.transform);
            }*/

            if (SimpleButton.IsNullOrDestroyed(CategoryBtnInGame))
            {
                CategoryBtnInGame = MainMenuManagerPatch.CreateSimpleButton(
                    "BugReport_Category_InGame",
                    new Vector3(-2.0f, 0.5f, -5f),
                    new Color32(0, 202, 255, byte.MaxValue),
                    new Color32(60, 255, 255, byte.MaxValue),
                    () => SelectCategoryAndOpenSite(KeyCatInGame, mainmenumanager),
                    GetString(KeyCatInGame),
                    transform: mainmenumanager.screenTint.transform
                );
                CategoryBtnInGame.Button.transform.localScale *= 1.15f;
                CategoryBtnInGame.Button.gameObject.SetActive(false);
            }

            if (SimpleButton.IsNullOrDestroyed(CategoryBtnOther))
            {
                CategoryBtnOther = MainMenuManagerPatch.CreateSimpleButton(
                    "BugReport_Category_Other",
                    new Vector3(1.5f, 0.5f, -5f),
                    new Color32(0, 202, 255, byte.MaxValue),
                    new Color32(60, 255, 255, byte.MaxValue),
                    () => SelectCategoryAndOpenSite(KeyCatOther, mainmenumanager),
                    GetString(KeyCatOther),
                    transform: mainmenumanager.screenTint.transform
                );
                CategoryBtnOther.Button.transform.localScale *= 1.15f;
                CategoryBtnOther.Button.gameObject.SetActive(false);
            }

            if (SimpleButton.IsNullOrDestroyed(CategoryBtnQuestion))
            {
                CategoryBtnQuestion = MainMenuManagerPatch.CreateSimpleButton(
                    "BugReport_Category_Question",
                    new Vector3(-2.0f, -0.5f, -5f),
                    new Color32(0, 202, 255, byte.MaxValue),
                    new Color32(60, 255, 255, byte.MaxValue),
                    () => SelectCategoryAndOpenSite(KeyCatQuestion, mainmenumanager),
                    GetString(KeyCatQuestion),
                    transform: mainmenumanager.screenTint.transform
                );
                CategoryBtnQuestion.Button.transform.localScale *= 1.15f;
                CategoryBtnQuestion.Button.gameObject.SetActive(false);
            }

            if (SimpleButton.IsNullOrDestroyed(CategoryBtnSuggestion))
            {
                CategoryBtnSuggestion = MainMenuManagerPatch.CreateSimpleButton(
                    "BugReport_Category_Suggestion",
                    new Vector3(1.5f, -0.5f, -5f),
                    new Color32(0, 202, 255, byte.MaxValue),
                    new Color32(60, 255, 255, byte.MaxValue),
                    () => SelectCategoryAndOpenSite(KeyCatSuggestion, mainmenumanager),
                    GetString(KeyCatSuggestion),
                    transform: mainmenumanager.screenTint.transform
                );
                CategoryBtnSuggestion.Button.transform.localScale *= 1.15f;
                CategoryBtnSuggestion.Button.gameObject.SetActive(false);
            }

            if (SimpleButton.IsNullOrDestroyed(CategoryBackButton))
            {
                CategoryBackButton = MainMenuManagerPatch.CreateSimpleButton(
                    "BugReport_Category_Back",
                    new Vector3(-3.2f, -2.0f, -5f),
                    new Color32(153, 153, 153, byte.MaxValue),
                    new Color32(209, 209, 209, byte.MaxValue),
                    () => ShowCategoryMenu(mainmenumanager),
                    GetString(KeyBack),
                    transform: mainmenumanager.screenTint.transform
                );
                CategoryBackButton.Button.gameObject.SetActive(false);
            }

            if (SimpleButton.IsNullOrDestroyed(OpenConfigButton))
            {
                OpenConfigButton = MainMenuManagerPatch.CreateSimpleButton(
                    "BugReport_OpenConfig",
                    new Vector3(2.2f, -2.0f, -5f),
                    new Color32(153, 153, 153, byte.MaxValue),
                    new Color32(209, 209, 209, byte.MaxValue),
                    () => OpenConfigFile(),
                    GetString(KeyOpenConfig),
                    transform: mainmenumanager.screenTint.transform
                );
                OpenConfigButton.Button.transform.localScale *= 0.85f;
                OpenConfigButton.Button.gameObject.SetActive(false);
            }

            if (SimpleButton.IsNullOrDestroyed(ConfirmYesButton))
            {
                ConfirmYesButton = MainMenuManagerPatch.CreateSimpleButton(
                    "BugReport_Confirm_Yes",
                    new Vector3(2f, -2f, -5f),
                    new Color32(0, 202, 255, byte.MaxValue),
                    new Color32(60, 255, 255, byte.MaxValue),
                    () => OnConfirmYes(mainmenumanager),
                    GetString(KeyYes),
                    transform: mainmenumanager.screenTint.transform
                );
                ConfirmYesButton.Button.gameObject.SetActive(false);
            }

            if (SimpleButton.IsNullOrDestroyed(ConfirmNoButton))
            {
                ConfirmNoButton = MainMenuManagerPatch.CreateSimpleButton(
                    "BugReport_Confirm_No",
                    new Vector3(-0.1f, -2f, -5f),
                    new Color32(255, 120, 120, byte.MaxValue),
                    new Color32(255, 180, 180, byte.MaxValue),
                    () => OnConfirmNo(mainmenumanager),
                    GetString(KeyNo),
                    transform: mainmenumanager.screenTint.transform
                );
                ConfirmNoButton.Button.gameObject.SetActive(false);
            }

            if (SimpleButton.IsNullOrDestroyed(ResultCloseButton))
            {
                ResultCloseButton = MainMenuManagerPatch.CreateSimpleButton(
                    "BugReport_Result_Close",
                    new Vector3(2f, -2f, -5f),
                    new Color32(0, 202, 255, byte.MaxValue),
                    new Color32(60, 255, 255, byte.MaxValue),
                    () => OnResultClose(mainmenumanager),
                    GetString(KeyResultClose),
                    transform: mainmenumanager.screenTint.transform
                );
                ResultCloseButton.Button.gameObject.SetActive(false);
            }

            if (SimpleButton.IsNullOrDestroyed(ResultBackButton))
            {
                ResultBackButton = MainMenuManagerPatch.CreateSimpleButton(
                    "BugReport_Result_Back",
                    new Vector3(-2.2f, -2f, -5f),
                    new Color32(153, 153, 153, byte.MaxValue),
                    new Color32(209, 209, 209, byte.MaxValue),
                    () => OnResultBack(mainmenumanager),
                    GetString(KeyResultBack),
                    transform: mainmenumanager.screenTint.transform
                );
                ResultBackButton.Button.gameObject.SetActive(false);
            }

            if (SimpleButton.IsNullOrDestroyed(OpenWebsiteButton))
            {
                OpenWebsiteButton = MainMenuManagerPatch.CreateSimpleButton(
                    "BugReport_OpenWebsite",
                    new Vector3(-0.1f, -2f, -5f),
                    new Color32(153, 153, 153, byte.MaxValue),
                    new Color32(209, 209, 209, byte.MaxValue),
                    () => OpenReportWebsite(),
                    GetString(KeyOpenWebsite),
                    transform: mainmenumanager.screenTint.transform
                );
                OpenWebsiteButton.Button.gameObject.SetActive(false);
            }

            EnsureLoadingEffect(mainmenumanager);
            SetLoadingEffectVisible(false);
            IsSending = false;
        }

        public static void Show(MainMenuManager mainmenumanager)
        {
            try
            {
                mainmenumanager.screenTint.enabled = true;
                if (string.IsNullOrEmpty(SelectedCategoryKey)) ShowCategoryMenu(mainmenumanager);
                else ShowForm(mainmenumanager);
            }
            catch (Exception ex)
            {
                Logger.Exception(ex, "BugReportWindow.Show");
            }
        }

        public static void Hide(MainMenuManager mainmenumanager)
        {
            try
            {
                ShowCategoryMenu(mainmenumanager);
                TitleInput?.gameObject?.SetActive(false);
                ContentInput?.gameObject?.SetActive(false);
                TitleText?.gameObject?.SetActive(false);
                SendButton?.Button?.gameObject?.SetActive(false);

                CategoryTitleText?.gameObject?.SetActive(false);
                OtherCategoryText?.gameObject?.SetActive(false);
                BugReportCategoryText?.gameObject?.SetActive(false);
                Divider1?.gameObject?.SetActive(false);
                //Divider2?.gameObject?.SetActive(false);
                CategoryBtnInGame?.Button?.gameObject?.SetActive(false);
                CategoryBtnOther?.Button?.gameObject?.SetActive(false);
                CategoryBtnQuestion?.Button?.gameObject?.SetActive(false);
                CategoryBtnSuggestion?.Button?.gameObject?.SetActive(false);
                CategoryBackButton?.Button?.gameObject?.SetActive(false);
                OpenConfigButton?.Button?.gameObject?.SetActive(false);

                ConfirmYesButton?.Button?.gameObject?.SetActive(false);
                ConfirmNoButton?.Button?.gameObject?.SetActive(false);
                ResultCloseButton?.Button?.gameObject?.SetActive(false);
                ResultBackButton?.Button?.gameObject?.SetActive(false);
                OpenWebsiteButton?.Button?.gameObject?.SetActive(false);

                SetLoadingEffectVisible(false);
                IsSending = false;
            }
            catch { }
        }

        #endregion

        #region Send Logic

        private static void OnSendClicked(MainMenuManager mainmenumanager)
        {
            try
            {
                if (IsSending) return;

                var title = TitleInput?.text ?? "";
                var content = ContentInput?.text ?? "";

                if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(content))
                {
                    if (string.IsNullOrWhiteSpace(title)) TitleInput?.SetText(GetString(KeyTitle));
                    if (string.IsNullOrWhiteSpace(content)) ContentInput?.SetText(GetString(KeyContent));
                    return;
                }

                PendingTitle = title;
                PendingContent = content;
                ShowConfirm(mainmenumanager);
            }
            catch (Exception ex)
            {
                Logger.Exception(ex, "BugReportWindow.Send");
            }
        }

        private static void OnConfirmYes(MainMenuManager mainmenumanager)
        {
            if (IsSending) return;

            if (string.IsNullOrEmpty(PendingTitle) || string.IsNullOrEmpty(PendingContent)) return;

            // Discord Botは使用しないため、入力内容をクエリに載せてサイトの報告フォームを開く
            IsSending = false;
            SetLoadingEffectVisible(false);

            string category = SelectedCategoryKey switch
            {
                "bugreport_cat_ingame" => "ingame",
                "bugreport_cat_other" => "other",
                "bugreport_cat_question" => "question",
                "bugreport_cat_suggestion" => "suggestion",
                _ => "other"
            };

            string friendCode = GetFriendCode();
            string modVersion = Main.PluginVersionWithDebugNumber;

            ConfirmYesButton?.Button?.gameObject?.SetActive(false);
            ConfirmNoButton?.Button?.gameObject?.SetActive(false);

            LastReportVersion = modVersion;
            LastReportUrl = BuildReportUrl(category, friendCode, modVersion, null);

            if (TitleText != null)
            {
                TitleText.fontSize = 2.5f;
                TitleText.enableWordWrapping = true;
                TitleText.text = $"ブラウザで報告ページを\n開きました。\n<size=60%>入力した内容は反映済みです。サイトの「送信する」で報告が完了します</size>";
            }

            OpenWebsiteButton?.Button?.gameObject?.SetActive(true);
            ResultCloseButton?.Button?.gameObject?.SetActive(true);
            ResultBackButton?.Button?.gameObject?.SetActive(true);

            OpenReportWebsite();
        }

        /// <summary>
        /// Config(cfgファイル)から現在のDiscord ID設定を読み込む。
        /// 外部エディタでの変更を反映するため、読み取り前にリロードする。
        /// </summary>
        private static string GetConfiguredDiscordId()
        {
            try
            {
                Main.Instance?.Config?.Reload();
                string value = Main.DiscordIdInput?.Value;
                if (string.IsNullOrWhiteSpace(value)) return null;
                value = value.Trim();
                return value.All(char.IsDigit) ? value : null;
            }
            catch (Exception ex)
            {
                Logger.Exception(ex, "BugReportWindow.GetConfiguredDiscordId");
                return null;
            }
        }

        private static void OnConfirmNo(MainMenuManager mainmenumanager)
        {
            if (IsSending) return;
            ShowForm(mainmenumanager);
        }

        private static string GetFriendCode()
        {
            try
            {

                if (EOSManager.Instance != null && EOSManager.Instance.friendCode != null)
                {
                    return EOSManager.Instance.friendCode;
                }

                var localPlayer = PlayerControl.LocalPlayer;
                if (localPlayer != null)
                {
                    return localPlayer.PlayerId.ToString();
                }

                if (GameData.Instance != null)
                {
                    return GameData.Instance.GetHashCode().ToString();
                }
            }
            catch (Exception ex)
            {
                Logger.Error($"フレンドコード取得エラー: {ex.Message}", "BugReportWindow");
            }

            return "unknown";
        }

        private static void OnResultClose(MainMenuManager mainmenumanager)
        {
            if (IsSending) return;
            mainmenumanager.StartCoroutine(CloseAfterDelay(mainmenumanager, 0f));
        }

        private static void OnResultBack(MainMenuManager mainmenumanager)
        {
            if (IsSending) return;
            ResultCloseButton?.Button?.gameObject?.SetActive(false);
            ResultBackButton?.Button?.gameObject?.SetActive(false);
            OpenWebsiteButton?.Button?.gameObject?.SetActive(false);
            ShowForm(mainmenumanager);
        }

        private static IEnumerator CloseAfterDelay(MainMenuManager mainmenumanager, float delay)
        {
            yield return new WaitForSeconds(delay);

            TownOfHost.MainMenuManagerPatch.CloseOverlaysAndReturnToMain(mainmenumanager);
            SelectedCategoryKey = null;
            PendingTitle = null;
            PendingContent = null;

            if (TitleInput != null) TitleInput.SetText(GetString(KeyTitle));
            if (ContentInput != null) ContentInput.SetText(GetString(KeyContent));
        }

        #endregion

        #region UI Helpers

        private static void ShowCategoryMenu(MainMenuManager mainmenumanager)
        {
            SelectedCategoryKey = null;
            PendingTitle = null;
            PendingContent = null;

            TitleInput?.gameObject?.SetActive(false);
            ContentInput?.gameObject?.SetActive(false);
            TitleText?.gameObject?.SetActive(false);
            SendButton?.Button?.gameObject?.SetActive(false);
            ConfirmYesButton?.Button?.gameObject?.SetActive(false);
            ConfirmNoButton?.Button?.gameObject?.SetActive(false);
            ResultCloseButton?.Button?.gameObject?.SetActive(false);
            ResultBackButton?.Button?.gameObject?.SetActive(false);
            OpenWebsiteButton?.Button?.gameObject?.SetActive(false);

            SetLoadingEffectVisible(false);
            IsSending = false;

            if (CategoryTitleText != null)
            {
                CategoryTitleText.fontSize = 2.3f;
                CategoryTitleText.enableWordWrapping = true;
                CategoryTitleText.text = GetString(KeySelectCategoryTitle)
                    + "\n" + "<size=45%>ブラウザで報告ページが開きます</size>";
                CategoryTitleText.gameObject.SetActive(true);
                CategoryTitleText.transform.localPosition = new Vector3(-0.95f, 1.63f, -5f);
            }

            if (OtherCategoryText != null)
            {
                OtherCategoryText.fontSize = 3.0f;
                OtherCategoryText.enableWordWrapping = true;
                OtherCategoryText.text = GetString(KeyOtherCategoryTitle);
                OtherCategoryText.gameObject.SetActive(true);
                OtherCategoryText.transform.localPosition = new Vector3(-0.95f, 0.0f, -5f);
            }

            if (BugReportCategoryText != null)
            {
                BugReportCategoryText.fontSize = 3.0f;
                BugReportCategoryText.enableWordWrapping = true;
                BugReportCategoryText.text = GetString(KeyBugReportCategoryTitle);
                BugReportCategoryText.gameObject.SetActive(true);
                BugReportCategoryText.transform.localPosition = new Vector3(-0.95f, 1.1f, -5f);
            }

            if (Divider1 != null)
            {
                Divider1.transform.localPosition = new(0.5f, 1.4f, -5f);
                Divider1.gameObject.SetActive(true);
            }

            /*if (Divider2 != null)
            {
                Divider2.transform.localPosition = new(0.5f, 0.2f, -5f);
                Divider2.gameObject.SetActive(true);
            }*/

            CategoryBtnInGame?.Button?.gameObject?.SetActive(true);
            CategoryBtnOther?.Button?.gameObject?.SetActive(true);
            CategoryBtnQuestion?.Button?.gameObject?.SetActive(true);
            CategoryBtnSuggestion?.Button?.gameObject?.SetActive(true);          
            OpenConfigButton?.Button?.gameObject?.SetActive(false);

            CategoryBackButton?.Button?.gameObject?.SetActive(false);
        }
        private static void SelectCategoryAndOpenSite(string categoryKey, MainMenuManager mainmenumanager)
        {
            if (IsSending) return;
            SelectedCategoryKey = categoryKey;

            string category = categoryKey switch
            {
                "bugreport_cat_ingame" => "ingame",
                "bugreport_cat_other" => "other",
                "bugreport_cat_question" => "question",
                "bugreport_cat_suggestion" => "suggestion",
                _ => "other"
            };

            LastReportVersion = Main.PluginVersionWithDebugNumber;
            ShowSendingScreen(category == "ingame" || category == "other");

            if (category == "ingame" || category == "other")
            {

                IsSending = true;
                SetLoadingEffectVisible(true);
                mainmenumanager.StartCoroutine(UploadLogAndOpenSite(category));
            }
            else
            {
                LastReportUrl = BuildReportUrl(category, GetFriendCode(), LastReportVersion, null);
                OpenReportWebsite();
                ShowOpenedScreen(null);
            }
        }

        private static void ShowSendingScreen(bool withLog)
        {
            CategoryTitleText?.gameObject?.SetActive(false);
            OtherCategoryText?.gameObject?.SetActive(false);
            BugReportCategoryText?.gameObject?.SetActive(false);
            CategoryBtnInGame?.Button?.gameObject?.SetActive(false);
            CategoryBtnOther?.Button?.gameObject?.SetActive(false);
            CategoryBtnQuestion?.Button?.gameObject?.SetActive(false);
            CategoryBtnSuggestion?.Button?.gameObject?.SetActive(false);
            OpenConfigButton?.Button?.gameObject?.SetActive(false);
            Divider1?.gameObject?.SetActive(false);
            OpenWebsiteButton?.Button?.gameObject?.SetActive(false);
            ResultCloseButton?.Button?.gameObject?.SetActive(false);
            ResultBackButton?.Button?.gameObject?.SetActive(false);

            if (TitleText != null)
            {
                TitleText.fontSize = 2.5f;
                TitleText.enableWordWrapping = true;
                TitleText.transform.localPosition = new Vector3(0f, 0.6f, -5f);
                TitleText.text = withLog
                    ? "ログを送信しています..."
                    : "ブラウザを開いています...";
                TitleText.gameObject.SetActive(true);
            }
        }

        private static void ShowOpenedScreen(string logNote)
        {
            SetLoadingEffectVisible(false);
            IsSending = false;

            if (TitleText != null)
            {
                TitleText.fontSize = 2.5f;
                TitleText.enableWordWrapping = true;
                var note = string.IsNullOrEmpty(logNote) ? "" : "\n" + "<size=55%>" + logNote + "</size>";
                TitleText.text = "ブラウザで報告ページを\n開きました。" + "\n"
                    + "<size=60%>続きはサイトで入力して「送信する」を押してください</size>" + note;
                TitleText.gameObject.SetActive(true);
            }

            OpenWebsiteButton?.Button?.gameObject?.SetActive(true);
            ResultCloseButton?.Button?.gameObject?.SetActive(true);
        }

        private static void ShowForm(MainMenuManager mainmenumanager)
        {
            CategoryTitleText?.gameObject?.SetActive(false);
            OtherCategoryText?.gameObject?.SetActive(false);
            BugReportCategoryText?.gameObject?.SetActive(false);
            CategoryBtnInGame?.Button?.gameObject?.SetActive(false);
            CategoryBtnOther?.Button?.gameObject?.SetActive(false);
            CategoryBtnQuestion?.Button?.gameObject?.SetActive(false);
            CategoryBtnSuggestion?.Button?.gameObject?.SetActive(false);
            OpenConfigButton?.Button?.gameObject?.SetActive(false);

            ConfirmYesButton?.Button?.gameObject?.SetActive(false);
            ConfirmNoButton?.Button?.gameObject?.SetActive(false);
            ResultCloseButton?.Button?.gameObject?.SetActive(false);
            ResultBackButton?.Button?.gameObject?.SetActive(false);
            OpenWebsiteButton?.Button?.gameObject?.SetActive(false);

            SetLoadingEffectVisible(false);
            IsSending = false;

            if (TitleText != null)
            {
                var cat = string.IsNullOrEmpty(SelectedCategoryKey) ? "" : $" - {GetString(SelectedCategoryKey)}";
                TitleText.fontSize = 2.5f;
                TitleText.enableWordWrapping = true;
                TitleText.text = $"{GetString(KeyWindowTitle)}{cat}";
                TitleText.gameObject.SetActive(true);
                TitleText.transform.localPosition = new Vector3(0.4f, 1.7f, -5f);
            }

            if (TitleInput != null)
            {
                TitleInput.gameObject.SetActive(true);
                TitleInput.transform.localPosition = new Vector3(0.5f, 0.85f, -5f);
                TitleInput.transform.localScale = new Vector3(1.0f, 1.0f, 1.0f);
                if (string.IsNullOrWhiteSpace(TitleInput.text) || TitleInput.text == GetString(KeyTitle))
                    TitleInput.SetText("");
            }

            if (ContentInput != null)
            {
                ContentInput.gameObject.SetActive(true);
                ContentInput.transform.localPosition = new Vector3(0.5f, -0.3f, -5f);
                ContentInput.transform.localScale = new Vector3(1.0f, 1.0f, 1.0f);
                if (string.IsNullOrWhiteSpace(ContentInput.text) || ContentInput.text == GetString(KeyContent))
                    ContentInput.SetText("");
            }

            SendButton?.Button?.gameObject?.SetActive(true);

            if (CategoryBackButton != null)
            {
                CategoryBackButton.Button.gameObject.SetActive(true);
                CategoryBackButton.Button.transform.localPosition = new Vector3(-2.2f, -2.0f, -5f);
            }
        }

        private static void ShowConfirm(MainMenuManager mainmenumanager)
        {
            TitleInput?.gameObject?.SetActive(false);
            ContentInput?.gameObject?.SetActive(false);
            SendButton?.Button?.gameObject?.SetActive(false);

            CategoryBackButton?.Button?.gameObject?.SetActive(false);

            if (TitleText != null)
            {
                var message = GetString(KeyConfirmQuestion);
                if (string.IsNullOrEmpty(message) || message == KeyConfirmQuestion)
                {
                    message = "この内容で送信しますか？";
                }
                TitleText.fontSize = 2.5f;
                TitleText.enableWordWrapping = true;
                TitleText.text = message;
                TitleText.gameObject.SetActive(true);
                TitleText.transform.localPosition = new Vector3(0.4f, 1.7f, -5f);
            }

            ConfirmNoButton?.Button?.gameObject.SetActive(true);
            ConfirmYesButton?.Button?.gameObject.SetActive(true);
        }

        private static void EnsureLoadingEffect(MainMenuManager mainmenumanager)
        {
            if (LoadingEffectGO != null) return;

            try
            {
                var transforms = mainmenumanager.GetComponentsInChildren<Transform>(true);
                foreach (var t in transforms)
                {
                    if (t != null && t.name == "LoadingAnimNetwork")
                    {
                        LoadingEffectGO = t.gameObject;
                        break;
                    }
                }
            }
            catch { }
        }

        private static void SetLoadingEffectVisible(bool visible)
        {
            try
            {
                if (LoadingEffectGO == null)
                {
                    var mm = MainMenuManagerPatch.Instance ?? Object.FindObjectOfType<MainMenuManager>();
                    if (mm != null) EnsureLoadingEffect(mm);
                }
                if (LoadingEffectGO == null) return;

                if (visible)
                {
                    HasPrevActive = true;
                    LoadingPrevActive = LoadingEffectGO.activeSelf;
                    LoadingEffectGO.SetActive(true);
                }
                else
                {
                    if (HasPrevActive)
                    {
                        LoadingEffectGO.SetActive(LoadingPrevActive);
                        HasPrevActive = false;
                    }
                    else
                    {
                        LoadingEffectGO.SetActive(false);
                    }
                }
            }
            catch { }
        }

        private static void DestroyNameMono(GameObject obj)
        {
            if (obj.TryGetComponent<NameTextBehaviour>(out var nameTextBehaviour))
            {
                Object.Destroy(nameTextBehaviour);
            }
        }

        public static void Update()
        {
            var inGameBtn = CategoryBtnInGame?.Button;
            var sendBtn = SendButton?.Button;

            if ((inGameBtn != null && inGameBtn.isActiveAndEnabled)
                || (sendBtn != null && sendBtn.isActiveAndEnabled))
            {
                CategoryBtnInGame?.Button?.transform.localPosition = new(-1.9f, 0.6f);
                CategoryBtnOther?.Button?.transform.localPosition = new(1.1f, 0.6f);
                CategoryBtnQuestion?.Button?.transform.localPosition = new(-1.9f, -0.5f);
                CategoryBtnSuggestion?.Button?.transform.localPosition = new(1.1f, -0.5f);

                if (SendButton?.Button != null && CategoryBackButton?.Button != null)
                {
                    SendButton.Button.transform.localPosition =
                        new(2.2f, CategoryBackButton.Button.transform.localPosition.y);

                    CategoryBackButton.Button.transform.localPosition =
                        new(-1.5f, CategoryBackButton.Button.transform.localPosition.y);
                }
            }
        }

        public static void ChangeLanguage()
        {
            CategoryBtnInGame?.Label.text = GetString(GetKeyByValue(CategoryBtnInGame.Label.text));
            CategoryBtnOther?.Label.text = GetString(GetKeyByValue(CategoryBtnOther.Label.text));
            CategoryBtnQuestion?.Label.text = GetString(GetKeyByValue(CategoryBtnQuestion.Label.text));
            CategoryBtnSuggestion?.Label.text = GetString(GetKeyByValue(CategoryBtnSuggestion.Label.text));
            CategoryBackButton?.Label.text = GetString(GetKeyByValue(CategoryBackButton.Label.text));
            OpenConfigButton?.Label.text = GetString(GetKeyByValue(OpenConfigButton.Label.text));
            SendButton?.Label.text = GetString(GetKeyByValue(SendButton.Label.text));
            ResultCloseButton?.Label.text = GetString(GetKeyByValue(ResultCloseButton.Label.text));
            ResultBackButton?.Label.text = GetString(GetKeyByValue(ResultBackButton.Label.text));
            OpenWebsiteButton?.Label.text = GetString(GetKeyByValue(OpenWebsiteButton.Label.text));
        }

        #region ログの読み込み
        private static string ReadLogTail(out string note)
        {
            note = null;
            try
            {
                var path = System.IO.Path.Combine(Environment.CurrentDirectory, "BepInEx", "LogOutput.log");
                if (!File.Exists(path))
                {
                    note = "ログファイルが見つかりませんでした";
                    Logger.Warn($"ログが見つかりません: {path}", "BugReportWindow");
                    return null;
                }

                byte[] data;
                using (var fsLog = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    long start = Math.Max(0, fsLog.Length - MaxLogBytes);
                    fsLog.Seek(start, SeekOrigin.Begin);
                    data = new byte[fsLog.Length - start];
                    int read = 0;
                    while (read < data.Length)
                    {
                        int n = fsLog.Read(data, read, data.Length - read);
                        if (n <= 0) break;
                        read += n;
                    }
                }

                var text = Encoding.UTF8.GetString(data);

                
                var utf8 = Encoding.UTF8.GetBytes(text);
                if (utf8.Length > MaxTotalSendBytes)
                {
                    text = Encoding.UTF8.GetString(utf8, utf8.Length - MaxTotalSendBytes, MaxTotalSendBytes);

                    // 先頭が文字の途中で切れている可能性があるので、最初の改行以降にする
                    var nl = text.IndexOf((char)10);
                    if (nl >= 0) text = text.Substring(nl + 1);
                }

                return RegexHelper.GetRegex("[\\u0000-\\u0008\\u000B\\u000C\\u000E-\\u001F]").Replace(text, "");
            }
            catch (Exception ex)
            {
                Logger.Exception(ex, "BugReportWindow.ReadLog");
                note = "ログの読み込みに失敗しました";
                return null;
            }
        }

        #endregion

        private static IEnumerator UploadLogAndOpenSite(string category)
        {
            string friendCode = GetFriendCode();
            string modVersion = LastReportVersion;
            string logDocId = null;
            string note = null;

            string logText = ReadLogTail(out note);

            if (!string.IsNullOrEmpty(logText))
            {
                if (string.IsNullOrEmpty(AuthIdToken) || DateTime.UtcNow >= AuthIdTokenExpires)
                {
                    var savedRefresh = LoadRefreshToken();
                    if (!string.IsNullOrEmpty(savedRefresh))
                    {
                        var refreshReq = MakePostRequest(
                            $"{RefreshTokenUrl}?key={FirebaseApiKey}",
                            "grant_type=refresh_token&refresh_token=" + UnityWebRequest.EscapeURL(savedRefresh),
                            "application/x-www-form-urlencoded");

                        yield return refreshReq.SendWebRequest();

                        if (refreshReq.result == UnityWebRequest.Result.Success)
                            StoreTokens(refreshReq.downloadHandler.text);
                        else
                            Logger.Warn("トークンを更新できませんでした", "BugReportWindow");
                    }

                    if (string.IsNullOrEmpty(AuthIdToken))
                    {
                        var signUpReq = MakePostRequest(
                            $"{SignUpUrl}?key={FirebaseApiKey}",
                            "{\"returnSecureToken\":true}",
                            "application/json");

                        yield return signUpReq.SendWebRequest();

                        if (signUpReq.result == UnityWebRequest.Result.Success)
                            StoreTokens(signUpReq.downloadHandler.text);
                        else
                            Logger.Error($"ログインに失敗: {signUpReq.error} / {signUpReq.downloadHandler?.text}", "BugReportWindow");
                    }
                }

                var chunks = SplitLogIntoChunks(logText);
                if (chunks.Count > MaxSendParts)
                {
                    chunks = chunks.GetRange(chunks.Count - MaxSendParts, MaxSendParts);
                }

                var groupId = GenerateDocumentId();
                var total = chunks.Count;
                var sent = 0;

                for (var i = 0; i < total; i++)
                {
                    var body = "{" +
                        "\"fields\":{" +
                        "\"text\":{\"stringValue\":\"" + EscapeJsonString(chunks[i]) + "\"}," +
                        "\"created_at\":{\"stringValue\":\"" + DateTime.UtcNow.ToString("o") + "\"}," +
                        "\"source\":{\"stringValue\":\"in-game\"}," +
                        "\"version\":{\"stringValue\":\"" + EscapeJsonString(modVersion ?? "") + "\"}," +
                        "\"friendcode\":{\"stringValue\":\"" + EscapeJsonString(friendCode ?? "") + "\"}," +
                        "\"filename\":{\"stringValue\":\"LogOutput.log\"}," +
                        "\"part\":{\"integerValue\":\"" + (i + 1) + "\"}," +
                        "\"total\":{\"integerValue\":\"" + total + "\"}," +
                        "\"group\":{\"stringValue\":\"" + groupId + "\"}" +
                        "}}";

                    var url = i == 0
                        ? $"{FirestoreLogsUrl}?documentId={groupId}&key={FirebaseApiKey}"
                        : $"{FirestoreLogsUrl}?key={FirebaseApiKey}";

                    var request = new UnityWebRequest(url, "POST")
                    {
                        uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body)),
                        downloadHandler = new DownloadHandlerBuffer(),
                        timeout = 60
                    };
                    request.SetRequestHeader("Content-Type", "application/json");
                    if (!string.IsNullOrEmpty(AuthIdToken))
                        request.SetRequestHeader("Authorization", "Bearer " + AuthIdToken);

                    yield return request.SendWebRequest();

                    if (request.result != UnityWebRequest.Result.Success)
                    {
                        Logger.Error($"ログの保存に失敗 ({i + 1}/{total}): {request.error} / {request.downloadHandler?.text}", "BugReportWindow");
                        break;
                    }

                    sent++;
                }

                if (sent == 0)
                {
                    note = "ログの添付に失敗しました（サイトから貼り付けで送れます）";
                }
                else
                {
                    logDocId = groupId;
                    var kb = Encoding.UTF8.GetByteCount(logText) / 1024;                   
                    note = sent < total
                        ? "ログを一部だけ添付しました"
                        : $"ログを添付しました（{kb}KB）";
                    Logger.Info($"ログを保存しました: {groupId}（{sent}/{total}）", "BugReportWindow");
                }
            }

            LastReportUrl = BuildReportUrl(category, friendCode, modVersion, logDocId);
            OpenReportWebsite();
            ShowOpenedScreen(note);
        }

        /// <summary>Firestoreのドキュメントidと同じ形式の文字列を作る。</summary>
        private static string GenerateDocumentId()
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
            var sb = new StringBuilder(20);
            for (var i = 0; i < 20; i++) sb.Append(chars[DocIdRandom.Next(chars.Length)]);
            return sb.ToString();
        }
        private static readonly System.Random DocIdRandom = new();

        private static List<string> SplitLogIntoChunks(string text)
        {
            var chunks = new List<string>();
            var sb = new StringBuilder();
            var bytes = 0;

            void Push(string piece)
            {
                var size = Encoding.UTF8.GetByteCount(piece);
                if (bytes + size > MaxSendBytes && sb.Length > 0)
                {
                    chunks.Add(sb.ToString());
                    sb.Clear();
                    bytes = 0;
                }
                sb.Append(piece);
                bytes += size;
            }

            var start = 0;
            while (start < text.Length)
            {
                var nl = text.IndexOf((char)10, start);
                var end = nl < 0 ? text.Length : nl + 1;
                var line = text.Substring(start, end - start);
                start = end;

                if (Encoding.UTF8.GetByteCount(line) > MaxSendBytes)
                {
                    foreach (var piece in SplitLongLine(line)) Push(piece);
                }
                else Push(line);
            }

            if (sb.Length > 0) chunks.Add(sb.ToString());
            if (chunks.Count == 0) chunks.Add(text);
            return chunks;
        }                
        private static IEnumerable<string> SplitLongLine(string line)
        {
            var rest = line;
            while (Encoding.UTF8.GetByteCount(rest) > MaxSendBytes)
            {
                var lo = 1;
                var hi = rest.Length;
                while (lo < hi)
                {
                    var mid = (lo + hi + 1) / 2;
                    if (Encoding.UTF8.GetByteCount(rest.Substring(0, mid)) <= MaxSendBytes) lo = mid;
                    else hi = mid - 1;
                }
                if (lo > 1 && char.IsHighSurrogate(rest[lo - 1])) lo--;
                yield return rest.Substring(0, lo);
                rest = rest.Substring(lo);
            }
            yield return rest;
        }

        private static readonly string AuthTokenPath = "./TOHF_DATA/System/report_auth.txt";
        private static string AuthIdToken;
        private static DateTime AuthIdTokenExpires;

        private static string LoadRefreshToken()
        {
            try
            {
                return File.Exists(AuthTokenPath) ? File.ReadAllText(AuthTokenPath).Trim() : null;
            }
            catch (Exception ex)
            {
                Logger.Exception(ex, "BugReportWindow.LoadRefreshToken");
                return null;
            }
        }

        private static void SaveRefreshToken(string token)
        {
            if (string.IsNullOrEmpty(token)) return;
            try
            {
                var dir = System.IO.Path.GetDirectoryName(AuthTokenPath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(AuthTokenPath, token);
            }
            catch (Exception ex)
            {
                Logger.Exception(ex, "BugReportWindow.SaveRefreshToken");
            }
        }

        private static void StoreTokens(string json)
        {
            var id = RegexHelper.GetRegex("\"id_?[Tt]oken\"\\s*:\\s*\"([^\"]+)\"").Match(json);
            var refresh = RegexHelper.GetRegex("\"refresh_?[Tt]oken\"\\s*:\\s*\"([^\"]+)\"").Match(json);

            if (id.Success)
            {
                AuthIdToken = id.Groups[1].Value;
                AuthIdTokenExpires = DateTime.UtcNow.AddMinutes(50);
            }
            if (refresh.Success) SaveRefreshToken(refresh.Groups[1].Value);
        }

        private static UnityWebRequest MakePostRequest(string url, string body, string contentType)
        {
            var request = new UnityWebRequest(url, "POST")
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body)),
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = 30
            };
            request.SetRequestHeader("Content-Type", contentType);
            return request;
        }

        private static string GetPlatformName()
        {
            try
            {
                return Constants.GetPlatformType() switch
                {
                    Platforms.StandaloneSteamPC => "Steam",
                    Platforms.StandaloneEpicPC => "Epic",
                    Platforms.StandaloneItch => "itch.io",
                    Platforms.StandaloneMac => "Mac",
                    Platforms.StandaloneWin10 => "Microsoft Store",
                    Platforms.Android => "Android",
                    Platforms.IPhone => "iOS",
                    var other => other.ToString(),
                };
            }
            catch (Exception ex)
            {
                Logger.Exception(ex, "BugReportWindow.GetPlatformName");
                return "";
            }
        }

        private static string BuildReportUrl(string category, string friendCode, string modVersion, string logDocId)
        {
            var sb = new StringBuilder();
            sb.Append(WebsiteUrlBase);
          
            sb.Append("/support?cat=").Append(UnityWebRequest.EscapeURL(category ?? "other"));

            if (!string.IsNullOrEmpty(friendCode) && friendCode != "unknown")
            {
                sb.Append("&fc=").Append(UnityWebRequest.EscapeURL(friendCode));
            }
            if (!string.IsNullOrEmpty(modVersion))
            {
                sb.Append("&v=").Append(UnityWebRequest.EscapeURL(modVersion));
            }

            sb.Append("&pf=").Append(UnityWebRequest.EscapeURL(GetPlatformName()));
            sb.Append("&av=").Append(UnityWebRequest.EscapeURL(Application.version ?? ""));
            if (!string.IsNullOrEmpty(logDocId))
            {
                sb.Append("&logdoc=").Append(UnityWebRequest.EscapeURL(logDocId));
            }

            return sb.ToString();
        }

        private static void OpenReportWebsite()
        {
            try
            {
                var url = string.IsNullOrEmpty(LastReportUrl)
                    ? $"{WebsiteUrlBase}/"
                    : LastReportUrl;

                Logger.Info($"サイトを開きます: {url}", "BugReportWindow");
                Application.OpenURL(url);
            }
            catch (Exception ex)
            {
                Logger.Exception(ex, "BugReportWindow.OpenReportWebsite");
            }
        }

        private static void OpenConfigFile()
        {
            try
            {
                var path = Path.Combine(BepInEx.Paths.ConfigPath, $"{Main.PluginGuid}.cfg");
                if (!File.Exists(path))
                {
                    Logger.Error($"設定ファイルが見つかりません: {path}", "BugReportWindow");
                    return;
                }
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Logger.Exception(ex, "BugReportWindow.OpenConfigFile");
            }
        }

        #endregion

        #region JSON Helper

        private static string EscapeJsonString(string str)
        {
            if (string.IsNullOrEmpty(str)) return "";

            return str
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\n", "\\n")
                .Replace("\r", "\\r")
                .Replace("\t", "\\t");
        }

        /// <summary>
        /// レスポンスJSON中の \uXXXX エスケープを実際の文字に戻す。
        /// サーバー側でensure_ascii=Trueのままでも文字化け表示を防ぐための保険。
        /// </summary>
        private static string UnescapeUnicode(string str)
        {
            if (string.IsNullOrEmpty(str)) return str;

            return RegexHelper.GetRegex(@"\\u([0-9a-fA-F]{4})").Replace(
                str,
                m => ((char)Convert.ToInt32(m.Groups[1].Value, 16)).ToString()
            );
        }

        #endregion

        #region TMP Patch

        [HarmonyPatch(typeof(TextBoxTMP))]
        class TextBoxTMPPatch
        {
            static bool _waitSetting;
            static bool _notBackspace;

            [HarmonyPatch(typeof(TextBoxTMP), nameof(TextBoxTMP.SetText))]
            static void Prefix(TextBoxTMP __instance, string input, string inputCompo)
            {
                _notBackspace = false;
                if (ContentInput == null || __instance != ContentInput) return;

                if (string.IsNullOrEmpty(input)) return;

                if (input.Length < __instance.text.Length)
                    return;

                string raw = input.Replace("\n", "");
                if (raw.Length <= 15)
                    return;
                _notBackspace = true;
            }
            [HarmonyPatch(typeof(TextBoxTMP), nameof(TextBoxTMP.SetText))]
            static void Postfix(TextBoxTMP __instance, string input, string inputCompo)
            {
                if (_notBackspace)
                {
                    string raw = input.Replace("\n", "");
                    var sb = new System.Text.StringBuilder();

                    for (int i = 0; i < raw.Length; i++)
                    {
                        sb.Append(raw[i]);
                        if ((i + 1) % 15 == 0 && i != raw.Length - 1)
                            sb.Append('\n');
                    }

                    __instance.text = sb.ToString();
                }
            }
        }
        #endregion
    }
}