using System;
using System.IO;

namespace TownOfHost
{
    public static class UtilsFile
    {
        public static void AtomicWriteText(string path, string content)
        {
            if (string.IsNullOrEmpty(path)) return;

            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var tempPath = path + ".tmp";
            var backupPath = path + ".bak";
            try
            {
                File.WriteAllText(tempPath, content);

                if (File.Exists(path))
                {
                    // 既存の .bak が残っていると File.Replace が失敗するため先に削除する
                    if (File.Exists(backupPath))
                    {
                        try
                        {
                            File.SetAttributes(backupPath, FileAttributes.Normal);
                        }
                        catch
                        {
                            // 属性変更失敗は削除で再試行する
                        }
                        File.Delete(backupPath);
                    }
                    File.Replace(tempPath, path, backupPath);
                }
                else
                {
                    File.Move(tempPath, path);
                }
            }
            catch
            {
                try
                {
                    if (File.Exists(tempPath))
                    {
                        File.Delete(tempPath);
                    }
                }
                catch
                {
                    // temp の削除失敗は無視する
                }
                throw;
            }
        }
    }
}
