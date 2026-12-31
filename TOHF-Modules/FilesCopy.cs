using System;
using System.IO;

namespace TownOfHost;

public static class FilesCopy
{
    public static void Init()
    {
        Logger.Info("Init_Load", "FilesCopy");
        // TownOfHost-Fun.dllのパス
        string dllPath = ModAssemblyInfo.ModAssembly.Location;
        // TownOfHost-Fun.dllのディレクトリー
        string dllDirectory = Path.GetDirectoryName(dllPath);

        // 3回
        string amousPath = Directory.GetParent(Directory.GetParent(Directory.GetParent(dllPath).FullName).FullName).FullName;
        string dotnetPath = amousPath + @"\dotnet";
        // (AmongUs)\BepInEx
        string bepInExPath = amousPath + @"\BepInEx";

        string codePagesPath = dotnetPath + @"\System.Text.Encoding.CodePages.dll";

        byte errorPage = 0;
        try
        {
            File.Copy(codePagesPath, bepInExPath + @"\interop\System.Text.Encoding.CodePages.dll", overwrite: true);
            errorPage++; // 1
            File.Copy(codePagesPath, bepInExPath + @"\core\System.Text.Encoding.CodePages.dll", overwrite: true);
            errorPage++; // 2
            File.Copy(codePagesPath, bepInExPath + @"\plugins\System.Text.Encoding.CodePages.dll", overwrite: true);
            Logger.Info("コピー完了", "FilesCopy");
        }
        catch (Exception e)
        {
            string errorLocation = errorPage switch
            {
                0 => "interop",
                1 => "core",
                2 => "plugins",
                _ => ""
            };
            Logger.Error($"{errorLocation}のコピー中にエラーが発生しました。msg: {e.Message}", "FilesCopy");
        }
    }
}
