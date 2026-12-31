using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;

namespace TownOfHost;

public static class RestarterInstaller
{
    public const string DownloadUrl = "https://github.com/ToritenKabosu/Restarter/releases/latest/download/";
    public static readonly string[] RestarterFiles = {
        "Restarter.deps.json",
        "Restarter.dll",
        "Restarter.exe",
        "Restarter.pdb",
        "Restarter.runtimeconfig.json"
    };


    public static async Task CheckAndInstall()
    {
        try
        {
            var baseDirInfo = new DirectoryInfo(Main.BaseDirectory);
            string targetDir = Path.Combine(baseDirInfo.Parent.FullName, @"BepInEx\tohf\Restarter");
            string restarterExePath = Path.Combine(targetDir, "Restarter.exe");

            // 既に存在するなら何もしない
            if (File.Exists(restarterExePath)) return;

            Logger.Info("Restarter.exeが見つかりませんでした。自動ダウンロードを行います", "RestarterInstaller");

            if (!Directory.Exists(targetDir))
            {
                Directory.CreateDirectory(targetDir);
            }

            // ModUpdater.cs と全く同じ安心の HttpClient 構成
            using (HttpClient client = new())
            {
                client.DefaultRequestHeaders.Add("User-Agent", "TownOfHost-Fun Updater");

                foreach (var fileName in RestarterFiles)
                {
                    using var response = await client.GetAsync(DownloadUrl + fileName);
                    if (response.IsSuccessStatusCode)
                    {
                        using var content = response.Content;
                        using var stream = await content.ReadAsStreamAsync();

                        // .exe ファイルとして直接書き込む（解凍処理は一切不要！）
                        using var file = new FileStream(Path.Combine(targetDir, fileName), FileMode.Create, FileAccess.Write);
                        await stream.CopyToAsync(file);
                    }
                    else
                    {
                        Logger.Error($"{fileName}のダウンロードに失敗しました。ステータスコード: {response.StatusCode}", "RestarterInstaller");
                    }
                }
                Logger.Info("Restarterのインストール完了", "RestarterInstaller");
            }
        }
        catch (Exception ex)
        {
            Logger.Error($"Restarterの自動インストール中にエラーが発生しました:\n{ex}", "RestarterInstaller");
        }
    }
}