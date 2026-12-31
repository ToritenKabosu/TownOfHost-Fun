namespace TownOfHost
{
    /*
    public static class NGWordGameManager
    {
        private static string NGWords_File_Path = "./TOHF_DATA/NGWords.txt";
        public static List<string> NGWords = new();

        [PluginModuleInitializer]
        public static void Init()
        {
            CreateNGWordsFile();
            GetNGWords();
        }

        private static void CreateNGWordsFile()
        {
            if (!File.Exists(NGWords_File_Path))
            {
                if (!Directory.Exists(@"TOHF_DATA")) Directory.CreateDirectory(@"TOHF_DATA");

                if (File.Exists(@"./NGWords.txt"))
                {
                    File.Move(@"./NGWords.txt", NGWords_File_Path);
                }
                else
                {
                    Logger.Info("Among Us.exeと同じフォルダにNGWords.txtが見つかりませんでした。新規作成します。", "TohfSystems_CreateNGWordsFile");
                    File.WriteAllText(NGWords_File_Path, "一単語ごとに改行してください。例:\n始めよ\n開始");
                }
            }
        }
        private static void GetNGWords()
        {
            NGWords.Clear();
            string text = File.ReadAllText(NGWords_File_Path);

            NGWords.AddRange(
                text.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(word => word.Trim())
                    .Where(word => !string.IsNullOrEmpty(word))
            );
        }
        public static bool CheckNGWord(this string text) => NGWords.Contains(text);
    }
    */
}
