using System;
using System.Collections;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using Newtonsoft.Json.Linq;
using TownOfHost.Modules.Extensions;
using TownOfHost.Patches;
using UnityEngine;

namespace TownOfHost.Modules;

public static class RemoteConfig
{
    private const string LogTag = "RemoteConfig";
    private const int RequestTimeoutSeconds = 10;
    private const string ModAvailabilityFileName = "ModAvailability.json";
    private const string VersionAvailabilityFileName = "VersionAvailability.json";

    private const string ModUnavailableFallbackKey = "RemoteConfigModUnavailable";
    private const string VersionBlockedFallbackKey = "RemoteConfigVersionBlocked";

    public static bool IsBlocked { get; private set; }
    public static string BlockMessage { get; private set; } = "";
    private static string blockFallbackKey = ModUnavailableFallbackKey;

    private static bool fetchStarted;

    public static void Start(MainMenuManager instance)
    {
        PrivacyPolicyScreenCore.Register(RemoteBlockMessage.Registration);

        if (fetchStarted) return;
        fetchStarted = true;

        if (instance == null)
        {
            Logger.Warn("MainMenuManager instance is null; skipping remote config check.", LogTag);
            return;
        }

        instance.StartCoroutine(LoadRemoteConfig().SafeWrap().WrapToIl2Cpp());
    }

    public static string GetBlockMessage()
    {
        if (!string.IsNullOrWhiteSpace(BlockMessage)) return BlockMessage;
        return blockFallbackKey.GetString();
    }

    private static IEnumerator LoadRemoteConfig()
    {
        // メインメニューの初期化と競合しないよう1フレーム待つ
        yield return null;

        Logger.Info($"Fetching {ModAvailabilityFileName} and {VersionAvailabilityFileName}...", LogTag);

        JObject modJson = null;
        string modError = null;
        yield return JsonLoader.LoadJsonFromGitHubRawFile(
            $"{Main.GithubRawUrl}{ModAvailabilityFileName}",
            json => modJson = json,
            error => modError = error,
            RequestTimeoutSeconds);

        JObject versionJson = null;
        string versionError = null;
        yield return JsonLoader.LoadJsonFromGitHubRawFile(
            $"{Main.GithubRawUrl}{VersionAvailabilityFileName}",
            json => versionJson = json,
            error => versionError = error,
            RequestTimeoutSeconds);

        Evaluate(modJson, modError, versionJson, versionError);
    }

    private static void Evaluate(JObject modJson, string modError, JObject versionJson, string versionError)
    {
        bool modUnavailable = false;
        string modMessage = null;

        if (!string.IsNullOrEmpty(modError))
            Logger.Warn($"{ModAvailabilityFileName} fetch failed: {modError}", LogTag);
        else if (modJson == null)
            Logger.Warn($"{ModAvailabilityFileName} returned no data; treating the mod as available.", LogTag);
        else
        {
            var availableToken = modJson["available"];
            if (availableToken == null || availableToken.Type == JTokenType.Null)
                Logger.Warn($"{ModAvailabilityFileName}: 'available' is missing; treating the mod as available.", LogTag);
            else if (availableToken.Type == JTokenType.Boolean)
            {
                modUnavailable = !(bool)availableToken;
                if (modUnavailable) modMessage = modJson["message"]?.ToString();
            }
            else
            {
                Logger.Warn($"{ModAvailabilityFileName}: 'available' is not a boolean ({availableToken.Type}); treating the mod as available.", LogTag);
            }
        }

        bool versionBlocked = false;
        string versionMessage = null;

        if (!string.IsNullOrEmpty(versionError))
            Logger.Warn($"{VersionAvailabilityFileName} fetch failed: {versionError}", LogTag);
        else if (versionJson == null)
            Logger.Warn($"{VersionAvailabilityFileName} returned no data; treating the current version as allowed.", LogTag);
        else
        {
            var blockedVersionsToken = versionJson["blockedVersions"];
            if (blockedVersionsToken == null || blockedVersionsToken.Type == JTokenType.Null)
                Logger.Info($"{VersionAvailabilityFileName}: 'blockedVersions' is missing; treating the current version as allowed.", LogTag);
            else if (blockedVersionsToken.Type != JTokenType.Array)
                Logger.Warn($"{VersionAvailabilityFileName}: 'blockedVersions' is not an array ({blockedVersionsToken.Type}); treating the current version as allowed.", LogTag);
            else
            {
                for (var blockedVersionToken = blockedVersionsToken.First; blockedVersionToken != null; blockedVersionToken = blockedVersionToken.Next)
                {
                    var blockedVersion = blockedVersionToken.ToString()?.Trim();
                    if (string.IsNullOrEmpty(blockedVersion)) continue;
                    if (string.Equals(blockedVersion, Main.PluginVersion, StringComparison.OrdinalIgnoreCase))
                    {
                        versionBlocked = true;
                        break;
                    }
                }
                if (versionBlocked) versionMessage = versionJson["message"]?.ToString();
            }
        }

        Logger.Info(
            $"{ModAvailabilityFileName}: {(modUnavailable ? "unavailable" : "available")}, " +
            $"{VersionAvailabilityFileName}: current version {Main.PluginVersion} {(versionBlocked ? "is blocked" : "is allowed")}",
            LogTag);

        if (!modUnavailable && !versionBlocked)
        {
            Logger.Info("Remote config check passed; continuing normally.", LogTag);
            return;
        }

        if (modUnavailable)
        {
            BlockMessage = modMessage ?? "";
            blockFallbackKey = ModUnavailableFallbackKey;
        }
        else
        {
            BlockMessage = versionMessage ?? "";
            blockFallbackKey = VersionBlockedFallbackKey;
        }

        IsBlocked = true;
        Logger.Warn(
            $"Remote config blocked startup (modUnavailable={modUnavailable}, versionBlocked={versionBlocked}, version={Main.PluginVersion}).",
            LogTag);
        PrivacyPolicyScreenCore.NotifyConditionChanged();
    }
}

public static class RemoteBlockMessage
{
    public static PrivacyPolicyMessage Registration { get; } = new PrivacyPolicyMessage
    {
        Id = "RemoteBlock",
        Priority = 100,
        ShouldShow = () => RemoteConfig.IsBlocked,
        GetText = () => RemoteConfig.GetBlockMessage(),
        GetButtons = RemoteBlockMessage.CreateButtons,
        OnShown = RemoteBlockMessage.OnShown,
    };

    public static PrivacyPolicyMessageButtons CreateButtons()
    {
        return new PrivacyPolicyMessageButtons
        {
            AcceptText = "RemoteConfigExitGame".GetString(),
            OnAccept = () => Application.Quit(),
            CloseOnAccept = false,
            DeclineText = null,
            HideManageData = true,
            HideBack = true,
            AllowClose = false,
        };
    }

    public static void OnShown()
    {
        Logger.Info("Remote-config block screen shown.", "RemoteConfig");
    }
}
