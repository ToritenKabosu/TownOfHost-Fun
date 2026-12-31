// [TOH-F]
// StartPostfixをいったん封印。
// リリースまで放置。
// [TOH-F]
// InfoPopUp関連はいったん削除。
// もしTOH-Fでやるなら、DisconnectPopupを使った方がいいと思う。
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using static TownOfHost.Translator;

namespace TownOfHost
{
    [HarmonyPatch]
    public class ModUpdater
    {
        public static bool hasUpdate = false;
        public static bool isBroken = false;
        public static bool isChecked = false;
        public static bool isSubUpdata = false;
        public static Version latestVersion = null;
        public static string latestTitle = null;
        public static string downloadUrl = null;
        public static bool isChecking;
        public static GenericPopup InfoPopup;
        public static bool? BlockPublicRoom = null;
        public static string body = "詳細のチェックに失敗しました\nFailed to verify the details.";
        public static List<Release> releases = new();
        public static List<Release> snapshots = new();

        public static System.Collections.IEnumerator StartPostfix(MainMenuManager __instance)
        {
            // ここに置かせて!!
            _ = RestarterInstaller.CheckAndInstall();

            DeleteOldDLL();

            while (!MainMenuManagerPatch.Initialized) yield return null;

            InfoPopup = UnityEngine.Object.Instantiate(Twitch.TwitchManager.Instance.TwitchPopup);
            InfoPopup.name = "InfoPopup";
            InfoPopup.TextAreaTMP.GetComponent<RectTransform>().sizeDelta = new(2.5f, 2f);
            yield return null;

            if (!isChecked)
            {
                _ = CheckRelease(Main.BetaBuildURL.Value != "");
                while (isChecking) yield return null;
            }

            MainMenuManagerPatch.ModUpdateButton.Button.gameObject.SetActive(hasUpdate);
            MainMenuManagerPatch.ModUpdateButton.Button.transform.Find("FontPlacer/Text_TMP").GetComponent<TMPro.TMP_Text>().SetText($"{GetString("updateButton")}\n{latestTitle}");
            MainMenuManagerPatch.ModUpdateDetailsButton.Button.gameObject.SetActive(hasUpdate);
            yield break;
        }
        /// <param name="all">1ページ分のリリースをすべて取得し、releasesとsnapshotsを更新します</param>
        /// <param name="forced">allパラメータと同時に使用します / キャッシュを使用せずもう一度取得します</param>
        public static async Task<bool> CheckRelease(bool beta = false, bool all = false, bool forced = false)
        {
            isChecking = true;
            try
            {
                //bool updateCheck = version != null && version.Update.Version != null;
                string url = beta ? Main.BetaBuildURL.Value : Main.GithubReposUrl + "/releases" + (all ? "" : "/latest");
                if (all) url = url + "?page=1";

                //強制オプションが使用されていない & allオプションが使用されている & 既に取得済み
                if (!forced && all && releases.Any()) return true;
                if (Main.IsAndroid()) return true;

                string result;
                using (HttpClient client = new())
                {
                    client.DefaultRequestHeaders.Add("User-Agent", "TownOfHost-Fun Updater");
                    using var response = await client.GetAsync(new Uri(url), HttpCompletionOption.ResponseContentRead);
                    if (!response.IsSuccessStatusCode || response.Content == null)
                    {
                        Logger.Error($"ステータスコード: {response.StatusCode}", "CheckRelease");
                        return false;
                    }
                    result = await response.Content.ReadAsStringAsync();
                }
                JObject data = all ? null : JObject.Parse(result);
                if (beta)
                {
                    latestTitle = data["name"].ToString();
                    downloadUrl = data["url"].ToString();
                    hasUpdate = !string.IsNullOrEmpty(ThisAssembly.Git.Commit) && latestTitle != ThisAssembly.Git.Commit;
                }
                else if (all)
                {
                    snapshots = new();
                    releases = JsonSerializer.Deserialize<List<Release>>(result);
                    foreach (var release in releases)
                    {
                        var tag = release.TagName;
                        var assets = release.Assets;
                        foreach (var asset in assets)
                        {
                            if (asset.Name == "TownOfHost-Fun_Steam.dll" && Constants.GetPlatformType() == Platforms.StandaloneSteamPC)
                            {
                                release.DownloadUrl = asset.DownloadUrl;
                                break;
                            }
                            if (asset.Name == "TownOfHost-Fun_Epic.dll" && Constants.GetPlatformType() == Platforms.StandaloneEpicPC)
                            {
                                release.DownloadUrl = asset.DownloadUrl;
                                break;
                            }
                            if (asset.Name == "TownOfHost-Fun.dll")
                                release.DownloadUrl = asset.DownloadUrl;
                        }
                        release.OpenURL = $"{Main.GithubUrl}/releases/tag/{tag}";
                        var bodyLines = release.body?.Split('\n');
                        if (bodyLines != null && bodyLines.Length >= 3)
                            release.Info = bodyLines[1] + "\n" + bodyLines[2];
                        else
                            release.Info = release.body ?? "";

                        if (tag == null) continue;

                        //動かないバージョンに切り替えれないようにするための応急手当。.31になる頃には消す。
                        if (!tag.Contains($"{Main.ModVersion}")) continue;//そのバージョンの奴じゃないなら除外
                        if (tag.StartsWith("5.") || tag.StartsWith("S5.") || tag.StartsWith("s5.") || tag.Contains("519.") || tag.Contains("S519.")) continue;//今の表記は519とかなので5.1.x表示ならもう表示しない

                        snapshots.Add(release);
                    }
                }
                else
                {
                    latestVersion = new(data["tag_name"]?.ToString().TrimStart('v')?.Trim('S')?.Trim('s'));
                    latestTitle = $"Ver. {latestVersion}";
                    JArray assets = data["assets"] as JArray;
                    if (assets != null)
                    {
                        for (int i = 0; i < assets.Count; i++)
                        {
                            if (assets[i]["name"].ToString() == "TownOfHost-Fun_Steam.dll" && Constants.GetPlatformType() == Platforms.StandaloneSteamPC)
                            {
                                downloadUrl = assets[i]["browser_download_url"].ToString();
                                break;
                            }
                            if (assets[i]["name"].ToString() == "TownOfHost-Fun_Epic.dll" && Constants.GetPlatformType() == Platforms.StandaloneEpicPC)
                            {
                                downloadUrl = assets[i]["browser_download_url"].ToString();
                                break;
                            }
                            if (assets[i]["name"].ToString() == "TownOfHost-Fun.dll")
                                downloadUrl = assets[i]["browser_download_url"].ToString();
                        }
                    }
                    var body = data["body"].ToString();
                    bool? check = body?.Contains("IsforceUpdate") ?? null;
                    hasUpdate = latestVersion.CompareTo(Main.version) > 0 ||
                    //最後のアプデのcheckが有効で～最終バージョンと現バージョンが一緒じゃない
                    (check is true && latestVersion.CompareTo(Main.version) is not 0);
                }
                if (all) return true;
                if (downloadUrl == null)
                {
                    Logger.Error("ダウンロードURLを取得できませんでした。", "CheckRelease");
                    return false;
                }
                isChecked = true;
                isBroken = false;
                var ages = data["body"].ToString().Split("## ");
                for (var i = 0; i < ages.Length - 1; i++)
                {
                    if (i == 0)
                    {
                        body = ages[0] + "<size=80%>";
                        continue;
                    }
                    if (i == 1) continue;
                    var ages2 = ages[i].Split("\n");
                    for (var i2 = 0; i2 < ages2.Length; i2++)
                    {
                        if (i2 == 0)
                        {
                            body += $"<b><size=120%>{ages2[i2]}";
                            body += "</b></size>\n";
                            continue;
                        }
                        body += ages2[i2] + "\n";
                    }
                }
            }
            catch (Exception ex)
            {
                isBroken = true;
                Logger.Error($"リリースのチェックに失敗しました。\n{ex}", "CheckRelease", false);
                return false;
            }
            finally
            {
                isChecking = false;
            }
            return true;
        }
        public static System.Collections.IEnumerator CheckReleaseCoroutine(bool beta = false, bool all = false, bool forced = false, Action<bool> onComplete = null)
        {
            isChecking = true;

            string url = beta
                ? Main.BetaBuildURL.Value
                : Main.GithubReposUrl + "/releases" + (all ? "" : "/latest");

            if (all)
                url += "?page=1";

            // 強制オプションが使用されていない & allオプションが使用されている & 既に取得済み
            if (!forced && all && releases.Any())
            {
                isChecking = false;
                onComplete?.Invoke(true);
                yield break;
            }

            if (Main.IsAndroid())
            {
                isChecking = false;
                onComplete?.Invoke(true);
                yield break;
            }

            bool resultSuccess = false;
            string result = null;

            Task<string> requestTask = null;

            try
            {
                requestTask = Task.Run(async () =>
                {
                    using HttpClient client = new();

                    client.DefaultRequestHeaders.Add(
                        "User-Agent",
                        "TownOfHost-Fun Updater"
                    );

                    using var response = await client.GetAsync(
                        new Uri(url),
                        HttpCompletionOption.ResponseContentRead
                    );

                    if (!response.IsSuccessStatusCode || response.Content == null)
                    {
                        Logger.Error(
                            $"ステータスコード: {response.StatusCode}",
                            "CheckRelease"
                        );

                        return null;
                    }

                    return await response.Content.ReadAsStringAsync();
                });

                // HTTP通信中はUnityのメインスレッドを止めない
                while (!requestTask.IsCompleted)
                    yield return null;

                // Taskで例外が発生している場合
                if (requestTask.IsFaulted)
                {
                    throw requestTask.Exception?.GetBaseException()
                        ?? new Exception("Release check failed.");
                }

                if (requestTask.IsCanceled)
                {
                    Logger.Error(
                        "リリースのチェックがキャンセルされました。",
                        "CheckRelease"
                    );

                    isBroken = true;
                    onComplete?.Invoke(false);
                    yield break;
                }

                result = requestTask.Result;

                if (string.IsNullOrEmpty(result))
                {
                    isBroken = true;
                    onComplete?.Invoke(false);
                    yield break;
                }

                JObject data = all ? null : JObject.Parse(result);

                if (beta)
                {
                    latestTitle = data["name"]?.ToString();
                    downloadUrl = data["url"]?.ToString();

                    hasUpdate = !string.IsNullOrEmpty(ThisAssembly.Git.Commit) && latestTitle != ThisAssembly.Git.Commit;
                }
                else if (all)
                {
                    snapshots = new();

                    releases = JsonSerializer.Deserialize<List<Release>>(result);

                    if (releases == null)
                    {
                        Logger.Error(
                            "リリース情報を取得できませんでした。",
                            "CheckRelease"
                        );

                        isBroken = true;
                        onComplete?.Invoke(false);
                        yield break;
                    }

                    foreach (var release in releases)
                    {
                        var tag = release.TagName;
                        var assets = release.Assets;

                        foreach (var asset in assets)
                        {
                            if (asset.Name == "TownOfHost-Fun_Steam.dll" &&
                                Constants.GetPlatformType() == Platforms.StandaloneSteamPC)
                            {
                                release.DownloadUrl = asset.DownloadUrl;
                                break;
                            }

                            if (asset.Name == "TownOfHost-Fun_Epic.dll" &&
                                Constants.GetPlatformType() == Platforms.StandaloneEpicPC)
                            {
                                release.DownloadUrl = asset.DownloadUrl;
                                break;
                            }

                            if (asset.Name == "TownOfHost-Fun.dll")
                            {
                                release.DownloadUrl = asset.DownloadUrl;
                            }
                        }

                        release.OpenURL =
                            $"{Main.GithubUrl}/releases/tag/{tag}";

                        var bodyLines = release.body?.Split('\n');

                        if (bodyLines != null && bodyLines.Length >= 3)
                        {
                            release.Info =
                                bodyLines[1] + "\n" + bodyLines[2];
                        }
                        else
                        {
                            release.Info = release.body ?? "";
                        }

                        if (tag == null)
                            continue;

                        // 動かないバージョンに切り替えれないようにするための応急手当
                        if (!tag.Contains($"{Main.ModVersion}") ||
                            tag.Contains(".32.1") ||
                            tag.Contains(".32.2") ||
                            tag.Contains(".32.3") ||
                            tag.Contains(".32.4") ||
                            tag.Contains(".30.51"))
                        {
                            continue;
                        }

                        // 古い表記を除外
                        if (tag.StartsWith("5.") ||
                            tag.StartsWith("S5.") ||
                            tag.StartsWith("s5.") ||
                            tag.Contains("519.") ||
                            tag.Contains("S519."))
                        {
                            continue;
                        }

                        snapshots.Add(release);

                        // 大量のReleaseがある場合のフレーム分散
                        yield return null;
                    }
                }
                else
                {
                    latestVersion = new(
                        data["tag_name"]?
                            .ToString()
                            .TrimStart('v')
                            .Trim('S')
                            .Trim('s')
                    );

                    latestTitle = $"Ver. {latestVersion}";

                    JArray assets = data["assets"] as JArray;

                    if (assets != null)
                    {
                        for (int i = 0; i < assets.Count; i++)
                        {
                            string assetName = assets[i]["name"]?.ToString();

                            if (assetName == "TownOfHost-Fun_Steam.dll" &&
                                Constants.GetPlatformType() == Platforms.StandaloneSteamPC)
                            {
                                downloadUrl =
                                    assets[i]["browser_download_url"]?.ToString();
                                break;
                            }

                            if (assetName == "TownOfHost-Fun_Epic.dll" &&
                                Constants.GetPlatformType() == Platforms.StandaloneEpicPC)
                            {
                                downloadUrl =
                                    assets[i]["browser_download_url"]?.ToString();
                                break;
                            }

                            if (assetName == "TownOfHost-Fun.dll")
                            {
                                downloadUrl =
                                    assets[i]["browser_download_url"]?.ToString();
                            }
                        }
                    }

                    var bodyText = data["body"]?.ToString() ?? "";

                    bool? check =
                        bodyText.Contains("IsforceUpdate");

                    hasUpdate =
                        latestVersion.CompareTo(Main.version) > 0 ||
                        (
                            check is true &&
                            latestVersion.CompareTo(Main.version) is not 0
                        );

                    yield return null;
                }

                if (all)
                {
                    resultSuccess = true;
                    onComplete?.Invoke(true);
                    yield break;
                }

                if (downloadUrl == null)
                {
                    Logger.Error(
                        "ダウンロードURLを取得できませんでした。",
                        "CheckRelease"
                    );

                    resultSuccess = false;
                    onComplete?.Invoke(false);
                    yield break;
                }

                isChecked = true;
                isBroken = false;

                var ages = data["body"]?
                    .ToString()
                    .Split("## ");

                body = "";

                if (ages != null)
                {
                    for (var i = 0; i < ages.Length - 1; i++)
                    {
                        if (i == 0)
                        {
                            body = ages[0] + "<size=80%>";
                            continue;
                        }

                        if (i == 1)
                            continue;

                        var ages2 = ages[i].Split("\n");

                        for (var i2 = 0; i2 < ages2.Length; i2++)
                        {
                            if (i2 == 0)
                            {
                                body +=
                                    $"<b><size=120%>{ages2[i2]}</b></size>\n";
                                continue;
                            }

                            body += ages2[i2] + "\n";
                        }

                        // 大きなRelease本文を処理する場合もフレームを譲る
                        yield return null;
                    }
                }

                resultSuccess = true;
                onComplete?.Invoke(true);
            }
            /*catch (Exception ex)
            {
                isBroken = true;

                Logger.Error(
                    $"リリースのチェックに失敗しました。\n{ex}",
                    "CheckRelease",
                    false
                );

                resultSuccess = false;
                onComplete?.Invoke(false);
            }*/
            finally
            {
                isChecking = false;
            }
        }
        public static void StartUpdate(string url, string openurl = "")
        {
            ShowPopup(GetString("updatePleaseWait"));
            _ = DownloadDLL(url, openurl);
            return;
        }
        public static bool BackupDLL()
        {
            try
            {
                File.Move(ModAssemblyInfo.ModAssembly.Location, ModAssemblyInfo.ModAssembly.Location + ".bak");
            }
            catch
            {
                Logger.Error("バックアップに失敗しました", "BackupDLL");
                return false;
            }
            return true;
        }
        public static bool RestoreDLL()
        {
            try
            {
                var dllPath = ModAssemblyInfo.ModAssembly.Location;
                var bakPath = dllPath + ".bak";
                if (File.Exists(bakPath) && !File.Exists(dllPath))
                {
                    File.Move(bakPath, dllPath);
                }
            }
            catch
            {
                Logger.Error("復旧に失敗しました", "RestoreDLL");
                return false;
            }
            return true;
        }
        public static void DeleteOldDLL()
        {
            try
            {
                var bakPath = ModAssemblyInfo.ModAssembly.Location + ".bak";
                if (File.Exists(bakPath))
                {
                    Logger.Info($"{Path.GetFileName(bakPath)}を削除", "DeleteOldDLL");
                    File.Delete(bakPath);
                }
            }
            catch
            {
                Logger.Error("削除に失敗しました", "DeleteOldDLL");
            }
            return;
        }
        public static async Task<bool> DownloadDLL(string url, string openurl)
        {
            var dllPath = ModAssemblyInfo.ModAssembly.Location;
            var tempPath = dllPath + ".tmp";
            try
            {
                using HttpClient client = new();
                using var response = await client.GetAsync(url);
                if (!response.IsSuccessStatusCode)
                {
                    ShowPopup(GetString("updateManually"), true, openurl);
                    return false;
                }
                using var content = response.Content;
                using var stream = content.ReadAsStream();
                using var file = new FileStream(tempPath, FileMode.Create, FileAccess.Write);
                stream.CopyTo(file);
            }
            catch (Exception ex)
            {
                Logger.Error($"ダウンロードに失敗しました。\n{ex}", "DownloadDLL", false);
                ShowPopup(GetString("updateManually"), true, openurl);
                return false;
            }
            // ダウンロードが成功してから、現行DLLをバックアップして置き換える
            if (!BackupDLL())
            {
                ShowPopup(GetString("updateManually"), true, openurl);
                return false;
            }
            try
            {
                File.Move(tempPath, dllPath);
            }
            catch (Exception ex)
            {
                Logger.Error($"置換に失敗しました。\n{ex}", "DownloadDLL", false);
                RestoreDLL();
                ShowPopup(GetString("updateManually"), true, openurl);
                return false;
            }
            ShowPopup(GetString("updateRestart"), true, openurl);
            return true;
        }
        private static void DownloadCallBack(object sender, DownloadProgressChangedEventArgs e)
        {
            ShowPopup($"{GetString("updateInProgress")}\n{e.BytesReceived}/{e.TotalBytesToReceive}({e.ProgressPercentage}%)");
        }
        private static void ShowPopup(string message, bool showButton = false, string OpenURL = "")
        {
            if (InfoPopup != null)
            {
                string restarterPath = Path.Combine("BepInEx", "tohf", "Restarter", "Restarter.exe");
                InfoPopup.Show(message);
                var button = InfoPopup.transform.FindChild("ExitGame");
                if (button != null)
                {
                    button.gameObject.SetActive(showButton);
                    button.GetComponentInChildren<TextTranslatorTMP>().DestroyTranslator();

                    button.GetComponent<TextMeshPro>().text = File.Exists(restarterPath) ? "Restart" : "Quit";

                    var passive = button.GetComponent<PassiveButton>();
                    passive.OnClick = new();
                    passive.OnClick.AddListener((Action)(() =>
                    {
                        if (File.Exists(restarterPath)) Process.Start(restarterPath, "--townofhost_fun");

                        Application.OpenURL(OpenURL == "" ? $"{Main.GithubUrl}/releases/latest" : OpenURL);
                        Application.Quit();
                    }));
                }
            }
        }
        public class Release
        {
            [JsonPropertyName("tag_name")]
            public string TagName { get; set; }
            [JsonPropertyName("assets")]
            public List<Asset> Assets { get; set; }
            [JsonPropertyName("body")]
            public string body { get; set; }

            public string DownloadUrl { get; set; }
            public string OpenURL { get; set; }
            public string Info { get; set; }

            public class Asset
            {
                [JsonPropertyName("name")]
                public string Name { get; set; }
                [JsonPropertyName("browser_download_url")]
                public string DownloadUrl { get; set; }
            }
        }
    }
}
