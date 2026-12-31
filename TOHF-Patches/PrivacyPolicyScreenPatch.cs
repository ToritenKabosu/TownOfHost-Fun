// 参考: https://github.com/Gurge44/EndlessHostRoles/blob/main/Modules/ModConsentPopUp.cs
using System;
using System.Collections;
using System.Collections.Generic;
using AmongUs.Data;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using HarmonyLib;
using TMPro;
using TownOfHost.Modules.Extensions;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TownOfHost.Patches;

[HarmonyPatch(typeof(PrivacyPolicyScreen))]
public static class PrivacyPolicyScreenPatch
{
    [HarmonyPatch(nameof(PrivacyPolicyScreen.Show))]
    [HarmonyPrefix]
    static void ShowPrefix(PrivacyPolicyScreen __instance)
    {
        ModConsentMessage.Register();
        PrivacyPolicyScreenCore.HandleShow(__instance);
    }

    [HarmonyPatch(nameof(PrivacyPolicyScreen.Close))]
    [HarmonyPrefix]
    static bool ClosePrefix()
    {
        return !PrivacyPolicyScreenCore.ShouldBlockClose();
    }

    [HarmonyPatch(nameof(PrivacyPolicyScreen.Close))]
    [HarmonyPostfix]
    static void ClosePostfix()
    {
        PrivacyPolicyScreenCore.HandleClosed();
    }
}

/// <summary>
/// PrivacyPolicyScreen の差し替え・ボタン制御・表示タイミングを管理するコア。
/// 表示するメッセージ本体は各機能側から <see cref="PrivacyPolicyMessage"/> として登録する。
/// </summary>
public static class PrivacyPolicyScreenCore
{
    private const string LogTag = "PrivacyPolicyScreen";
    private const int MaxScreenFindFrames = 600;

    private static readonly List<PrivacyPolicyMessage> messages = new();
    private static MainMenuManager coroutineFallbackRunner;

    private static PrivacyPolicyScreen displayedScreen;
    private static PrivacyPolicyMessage displayedMessage;
    private static PrivacyPolicyMessageButtons activeButtons;
    private static int presentationVersion;
    private static bool pendingMessageRoutineRunning;

    public static void SetCoroutineRunner(MainMenuManager instance)
    {
        coroutineFallbackRunner = instance;
    }

    public static void Register(PrivacyPolicyMessage message)
    {
        if (message == null) return;
        if (messages.Exists(existing => existing.Id == message.Id)) return;

        messages.Add(message);
        messages.Sort((left, right) => right.Priority.CompareTo(left.Priority));
    }

    private static PrivacyPolicyMessage SelectMessage()
    {
        foreach (var message in messages)
        {
            if (!message.IsEnabled || message.ShouldShow == null) continue;

            try
            {
                if (message.ShouldShow()) return message;
            }
            catch (Exception ex)
            {
                Logger.Warn($"Failed to evaluate message condition '{message.Id}': {ex.Message}", LogTag);
            }
        }

        return null;
    }

    public static void HandleShow(PrivacyPolicyScreen screen)
    {
        if (screen == null) return;

        var message = SelectMessage();
        if (message == null) return;

        SetLastAcceptedPrivacyPolicyVersion(-1);
        SchedulePresentation(screen);
    }

    public static bool ShouldBlockClose()
    {
        if (!IsActiveMessageNonClosable() && !HasPendingNonClosableMessage()) return false;

        Logger.Info($"Ignored PrivacyPolicyScreen.Close while message '{displayedMessage?.Id}' is active.", LogTag);
        return true;
    }

    public static void HandleClosed()
    {
        if (IsActiveMessageNonClosable() || HasPendingNonClosableMessage()) return;

        var message = displayedMessage;
        ClearDisplayedMessage();

        if (message?.OnClosed == null) return;

        try
        {
            message.OnClosed();
        }
        catch (Exception ex)
        {
            Logger.Warn($"Message '{message.Id}' close callback failed: {ex}", LogTag);
        }
    }

    private static bool HasPendingNonClosableMessage()
    {
        var winner = SelectMessage();
        if (winner == null || ReferenceEquals(winner, displayedMessage)) return false;

        var buttons = CreateButtons(winner);
        return buttons != null && !buttons.AllowClose;
    }

    /// <summary>
    /// メッセージの表示条件が変わったときに呼ぶ。
    /// 画面がまだ表示されていない場合は PrivacyPolicyScreen.Show を起動し、
    /// 表示中なら優先度の高いメッセージへ差し替える。
    /// </summary>
    public static void NotifyConditionChanged()
    {
        if (pendingMessageRoutineRunning) return;

        pendingMessageRoutineRunning = true;
        StartManagedCoroutine(RefreshPendingMessageRoutine());
    }

    private static IEnumerator RefreshPendingMessageRoutine()
    {
        PrivacyPolicyScreen screen = null;
        for (var frame = 0; frame < MaxScreenFindFrames; frame++)
        {
            try
            {
                screen = DestroyableSingleton<AccountManager>.Instance?.PrivacyPolicy;
            }
            catch (Exception ex)
            {
                Logger.Warn($"Failed to get PrivacyPolicyScreen: {ex.Message}", LogTag);
            }

            if (screen != null) break;
            yield return null;
        }

        pendingMessageRoutineRunning = false;

        if (screen == null)
        {
            Logger.Warn("PrivacyPolicyScreen was not found; cannot show pending message.", LogTag);
            yield break;
        }

        var message = SelectMessage();
        if (message == null) yield break;

        if (screen.gameObject.activeSelf)
        {
            SchedulePresentation(screen);
            yield break;
        }

        SetLastAcceptedPrivacyPolicyVersion(-1);
        Logger.Info($"Showing privacy screen message '{message.Id}'.", LogTag);
        StartManagedCoroutine(screen.Show());
    }

    private static void SchedulePresentation(PrivacyPolicyScreen screen)
    {
        var version = ++presentationVersion;
        StartManagedCoroutine(PresentAfterFrame(screen, version));
    }

    private static IEnumerator PresentAfterFrame(PrivacyPolicyScreen screen, int version)
    {
        yield return new WaitForEndOfFrame();
        if (version != presentationVersion) yield break;
        if (screen == null || !screen.gameObject.activeSelf) yield break;

        PresentWinner(screen);
    }

    private static void PresentWinner(PrivacyPolicyScreen screen)
    {
        var message = SelectMessage();
        if (message == null) return;
        if (displayedScreen == screen && ReferenceEquals(displayedMessage, message)) return;

        PresentMessage(screen, message);
    }

    private static void PresentMessage(PrivacyPolicyScreen screen, PrivacyPolicyMessage message)
    {
        var buttons = CreateButtons(message);
        var text = GetMessageText(message);

        SetHyperlinkText(screen.DefaultHyperlinkText, text);
        SetHyperlinkText(screen.PlayStationHyperlinkText, text);

        try
        {
            screen.OnTextUpdated();
        }
        catch (Exception ex)
        {
            Logger.Warn($"OnTextUpdated() failed for message '{message.Id}': {ex}", LogTag);
        }

        ConfigureButtons(screen, buttons);
        displayedScreen = screen;
        displayedMessage = message;
        activeButtons = buttons;

        try
        {
            message.OnShown?.Invoke();
        }
        catch (Exception ex)
        {
            Logger.Warn($"Message '{message.Id}' shown callback failed: {ex}", LogTag);
        }
    }

    private static string GetMessageText(PrivacyPolicyMessage message)
    {
        try
        {
            return message.GetText?.Invoke() ?? "";
        }
        catch (Exception ex)
        {
            Logger.Warn($"Failed to get text for message '{message.Id}': {ex.Message}", LogTag);
            return "";
        }
    }

    private static PrivacyPolicyMessageButtons CreateButtons(PrivacyPolicyMessage message)
    {
        try
        {
            var buttons = message.GetButtons?.Invoke();
            if (buttons != null) return buttons;
        }
        catch (Exception ex)
        {
            Logger.Warn($"Failed to create buttons for message '{message.Id}': {ex.Message}", LogTag);
        }

        return new PrivacyPolicyMessageButtons
        {
            AcceptText = "Ok".GetString(),
            OnAccept = () => Application.Quit(),
            CloseOnAccept = false,
            HideManageData = true,
            AllowClose = false,
        };
    }

    private static void ConfigureButtons(PrivacyPolicyScreen screen, PrivacyPolicyMessageButtons buttons)
    {
        var acceptButton = screen.AcceptButton?.gameObject;
        if (acceptButton != null)
        {
            var accept = acceptButton.GetComponentInChildren<PassiveButton>();
            if (accept != null)
            {
                accept.OnClick.RemoveAllListeners();
                accept.OnClick.AddListener((Action)(() =>
                {
                    buttons.OnAccept?.Invoke();
                    if (buttons.CloseOnAccept) screen.Close();
                }));
            }

            SetButtonText(acceptButton, buttons.AcceptText ?? "");
            acceptButton.SetActive(true);

            // 同意画面から差し替わった場合に前回の拒否ボタンが残らないようにする
            var existingDisagree = acceptButton.transform.parent?.Find("DisagreeButton");
            if (existingDisagree != null) Object.Destroy(existingDisagree.gameObject);

            var pos = acceptButton.transform.localPosition;
            if (!string.IsNullOrEmpty(buttons.DeclineText))
            {
                var disagreeButton = Object.Instantiate(acceptButton, acceptButton.transform.parent);
                disagreeButton.name = "DisagreeButton";

                float z = pos.z;
                acceptButton.transform.localPosition = new Vector3(1.35f, -1.74f, z);
                disagreeButton.transform.localPosition = new Vector3(-1.25f, -1.74f, z);

                var disagree = disagreeButton.GetComponentInChildren<PassiveButton>();
                if (disagree != null)
                {
                    disagree.OnClick.RemoveAllListeners();
                    disagree.OnClick.AddListener((Action)(() => buttons.OnDecline?.Invoke()));
                }

                SetButtonText(disagreeButton, buttons.DeclineText);
            }
            else
            {
                acceptButton.transform.localPosition = new Vector3(0.05f, pos.y, pos.z);
            }
        }

        if (screen.ManageDataButton != null)
            screen.ManageDataButton.gameObject.SetActive(!buttons.HideManageData);
        if (buttons.HideBack && screen.BackButton != null)
            screen.BackButton.gameObject.SetActive(false);
    }

    private static bool IsActiveMessageNonClosable()
    {
        return activeButtons != null && !activeButtons.AllowClose;
    }

    private static void ClearDisplayedMessage()
    {
        displayedScreen = null;
        displayedMessage = null;
        activeButtons = null;
    }

    private static void SetLastAcceptedPrivacyPolicyVersion(int value)
    {
        try
        {
            DataManager.Player.Onboarding.LastAcceptedPrivacyPolicyVersion = value;
        }
        catch (Exception ex)
        {
            Logger.Warn($"Failed to update onboarding state: {ex.Message}", LogTag);
        }
    }

    private static void SetHyperlinkText(OpenHyperlinks hyperlink, string text)
    {
        if (hyperlink == null) return;
        RemoveTranslator(hyperlink.GetComponent<TextTranslatorTMP>());
        hyperlink.Text = text;
    }

    private static void SetButtonText(GameObject button, string text)
    {
        var tmp = button.GetComponentInChildren<TMP_Text>();
        if (tmp == null) return;
        RemoveTranslator(tmp.GetComponent<TextTranslatorTMP>());
        tmp.text = text;
    }

    private static void RemoveTranslator(Component comp)
    {
        if (comp == null) return;
        Object.Destroy(comp);
    }

    private static void StartManagedCoroutine(IEnumerator coroutine)
    {
        try
        {
            if (EOSManager.Instance != null)
                EOSManager.Instance.StartCoroutine(coroutine.SafeWrap().WrapToIl2Cpp());
            else if (coroutineFallbackRunner != null)
                coroutineFallbackRunner.StartCoroutine(coroutine.SafeWrap().WrapToIl2Cpp());
            else
                Logger.Warn("No coroutine runner is available for privacy screen.", LogTag);
        }
        catch (Exception ex)
        {
            Logger.Warn($"Failed to start privacy screen coroutine: {ex.Message}", LogTag);
            Logger.Exception(ex, LogTag);
        }
    }

    private static void StartManagedCoroutine(Il2CppSystem.Collections.IEnumerator coroutine)
    {
        try
        {
            if (EOSManager.Instance != null)
                EOSManager.Instance.StartCoroutine(coroutine);
            else if (coroutineFallbackRunner != null)
                coroutineFallbackRunner.StartCoroutine(coroutine);
            else
                Logger.Warn("No coroutine runner is available for privacy screen.", LogTag);
        }
        catch (Exception ex)
        {
            Logger.Warn($"Failed to start privacy screen coroutine: {ex.Message}", LogTag);
            Logger.Exception(ex, LogTag);
        }
    }
}

public sealed class PrivacyPolicyMessage
{
    public string Id { get; set; }
    public int Priority { get; set; }
    public bool IsEnabled { get; set; } = true;
    public Func<bool> ShouldShow { get; set; }
    public Func<string> GetText { get; set; }
    public Func<PrivacyPolicyMessageButtons> GetButtons { get; set; }
    public Action OnShown { get; set; }
    public Action OnClosed { get; set; }
}

public sealed class PrivacyPolicyMessageButtons
{
    public string AcceptText { get; set; }
    public Action OnAccept { get; set; }
    public bool CloseOnAccept { get; set; } = true;
    public string DeclineText { get; set; }
    public Action OnDecline { get; set; }
    public bool HideManageData { get; set; } = true;
    public bool HideBack { get; set; }
    public bool AllowClose { get; set; } = true;
}
