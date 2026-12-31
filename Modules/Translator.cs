using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using Csv;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using TownOfHost.Attributes;
using EventData = System.Collections.Generic.Dictionary<TownOfHost.Event.Events, System.Collections.Generic.Dictionary<int, string>>;
using EventEnum = TownOfHost.Event.Events;
// 言語データ。<言語Id, 内容>
using LanguageData = System.Collections.Generic.Dictionary<int, string>;

namespace TownOfHost
{
    public static class Translator
    {
        public static Dictionary<string, LanguageData> translateMaps;
        static Dictionary<string, EventData> specialMaps;
        internal static Dictionary<string, EventData> specialMapsAll;
        public static Dictionary<string, Dictionary<int, string>> achievementMaps;
        public const string LANGUAGE_FOLDER_NAME = "Language";

        // JSON内のコメントを読み飛ばす
        private static readonly JsonSerializerOptions JsonReadOptions = new()
        {
            ReadCommentHandling = JsonCommentHandling.Skip,
        };

        // 翻訳対象の言語一覧。JSONファイル名はSupportedLangsのもの。
        private static readonly SupportedLangs[] SupportedTranslationLangs = new[]
        {
            SupportedLangs.English,
            SupportedLangs.Japanese,
            SupportedLangs.SChinese,
            SupportedLangs.TChinese,
            SupportedLangs.Brazilian,
            SupportedLangs.Russian,
            SupportedLangs.Portuguese,
        };

        // 特殊翻訳のイベントコードとEventEnumの対応表
        // 正直わかりにくいからEnumと同じ名前でもいいかも。
        private static readonly (string code, Event.Events ev)[] SpecialSections = new[]
        {
            ("ch", Event.Events.Christmas),
            ("vt", Event.Events.Valentine),
            ("wh", Event.Events.WhiteDay),
            ("hw", Event.Events.Halloween),
            ("gw", Event.Events.GoldenWeek),
            ("ap", Event.Events.AprilFools),
            ("tb", Event.Events.Tanabata),
            ("ny", Event.Events.NewYearSeason),
            ("k", Event.Events.TOHKInitialRelease),
            ("f", Event.Events.TOHFInitialRelease),
            ("ev", Event.Events.CanUseEventRole),
            ("rj", Event.Events.Now),
        };

        [PluginModuleInitializer(InitializePriority.VeryHigh)]
        public static void Init()
        {
            // 言語Dictの初期化
            Logger.Info("Language Dictionary Initialize...", "Translator");
            LoadLangs();
            LoadSpecial();
            LoadAchievementLangs();
            Logger.Info("Language Dictionary Initialize Finished", "Translator");
        }
        public static void LoadLangs()
        {
            var assembly = ModAssemblyInfo.ModAssembly;
            translateMaps = new Dictionary<string, LanguageData>();
            _keyByValueIndex = null;

            foreach (var lang in SupportedTranslationLangs)
            {
                var resourceName = $"TownOfHost.Resources.Language.strings.{lang}.json";
                var stream = assembly.GetManifestResourceStream(resourceName);
                if (stream == null)
                {
                    Logger.Warn($"翻訳JSONがないよ!!: {resourceName}", "Translator");
                    continue;
                }
                try
                {
                    using var reader = new StreamReader(stream, Encoding.UTF8);
                    var json = reader.ReadToEnd();
                    var dict = JsonSerializer.Deserialize<Dictionary<string, string>>(json, JsonReadOptions);
                    if (dict == null) continue;
                    foreach (var kv in dict)
                    {
                        if (!translateMaps.TryGetValue(kv.Key, out var data))
                        {
                            data = new LanguageData();
                            translateMaps[kv.Key] = data;
                        }
                        data[(int)lang] = kv.Value ?? "";
                    }
                }
                catch (Exception ex)
                {
                    Logger.Warn(ex.ToString(), "Translator");
                }
            }

            if (Main.IsAndroid()) return;
            // カスタム翻訳ファイルの読み込み
            if (!Directory.Exists(LANGUAGE_FOLDER_NAME)) Directory.CreateDirectory(LANGUAGE_FOLDER_NAME);

            // 翻訳テンプレートの作成
            CreateTemplateFile();
            foreach (var lang in EnumHelper.GetAllValues<SupportedLangs>())
            {
                if (File.Exists(@$"./{LANGUAGE_FOLDER_NAME}/{lang}.dat"))
                    LoadCustomTranslation($"{lang}.dat", lang);
            }
        }
        public static void LoadAchievementLangs()
        {
            var assembly = ModAssemblyInfo.ModAssembly;
            achievementMaps = new Dictionary<string, Dictionary<int, string>>();

            foreach (var lang in SupportedTranslationLangs)
            {
                var resourceName = $"TownOfHost.Resources.Language.achievements.{lang}.json";
                var stream = assembly.GetManifestResourceStream(resourceName);
                if (stream == null)
                {
                    Logger.Warn($"実績JSONがないよ!!: {resourceName}", "Translator");
                    continue;
                }
                try
                {
                    using var reader = new StreamReader(stream, Encoding.UTF8);
                    var dict = JsonSerializer.Deserialize<Dictionary<string, string>>(reader.ReadToEnd(), JsonReadOptions);
                    if (dict == null) continue;
                    foreach (var kv in dict)
                    {
                        if (!achievementMaps.TryGetValue(kv.Key, out var data))
                        {
                            data = new Dictionary<int, string>();
                            achievementMaps[kv.Key] = data;
                        }
                        data[(int)lang] = kv.Value ?? "";
                    }
                }
                catch (Exception ex)
                {
                    Logger.Warn(ex.ToString(), "Translator");
                }
            }
        }

        // これするの大変だった(^q^)
        //このソースコ―ドを見た人へ。口外しないでもらえると嬉しいです...
        //To anyone who has seen this source code. I would appreciate it if you would keep your mouth shut...
        public static void LoadSpecial()
        {
            var assembly = ModAssemblyInfo.ModAssembly;
            specialMaps = new Dictionary<string, EventData>();
            specialMapsAll = new Dictionary<string, EventData>();

            foreach (var (code, ev) in SpecialSections)
            {
                // イベントの翻訳を全言語分読み込む。
                // 構造があまりにも複雑すぎるのもいつかどうにかできるならどうにかしたい
                var eventDataForEvent = new Dictionary<string, LanguageData>();
                foreach (var lang in SupportedTranslationLangs)
                {
                    var resourceName = $"TownOfHost.Resources.Language.special.{code}.{lang}.json";
                    var stream = assembly.GetManifestResourceStream(resourceName);
                    if (stream == null)
                    {
                        Logger.Warn($"Event翻訳JSONがないよ!!!: {resourceName}", "Translator");
                        continue;
                    }
                    try
                    {
                        using var reader = new StreamReader(stream, Encoding.UTF8);
                        var dict = JsonSerializer.Deserialize<Dictionary<string, string>>(reader.ReadToEnd(), JsonReadOptions);
                        if (dict == null) continue;
                        foreach (var kv in dict)
                        {
                            if (!eventDataForEvent.TryGetValue(kv.Key, out var data))
                            {
                                data = new LanguageData();
                                eventDataForEvent[kv.Key] = data;
                            }
                            data[(int)lang] = kv.Value ?? "";
                        }
                    }
                    catch (Exception ex)
                    {
                        Logger.Warn(ex.ToString(), "Translator");
                    }
                }

                Logger.Info($"{ev}", "Sp");

                // specialMapsAllに全イベント分の翻訳を追加
                foreach (var kv in eventDataForEvent)
                {
                    if (!specialMapsAll.ContainsKey(kv.Key))
                    {
                        var dat = new EventData();
                        dat[ev] = kv.Value;
                        specialMapsAll[kv.Key] = dat;
                    }
                }

                // specialMapsの初期化
                if (Event.IsEventActive(ev))
                {
                    foreach (var kv in eventDataForEvent)
                    {
                        if (!specialMaps.ContainsKey(kv.Key))
                        {
                            var dat = new EventData();
                            dat[ev] = kv.Value;
                            specialMaps[kv.Key] = dat;
                        }
                    }
                }
            }
        }
        public static string GetString(string s, Dictionary<string, string> replacementDic = null)
        {
            var langId = SupportedLangs.English;
            if (TranslationController.InstanceExists && TranslationController.Instance.currentLanguage != null)
            {
                langId = TranslationController.Instance.currentLanguage.languageID;
            }
            if (Main.ForceJapanese?.Value ?? false) langId = SupportedLangs.Japanese;
            string str = GetString(s, langId);
            if (replacementDic != null)
                foreach (var rd in replacementDic)
                {
                    str = str.Replace(rd.Key, rd.Value);
                }
            return str;
        }
        public static HashSet<string> NotString = new();
        // StringNamesの引き当て用キャッシュ。毎回Enum.GetValues()するのは重いので
        private static Dictionary<string, StringNames> _stringNamesLookup;
        public static string GetString(string str, SupportedLangs langId)
        {
            string res = null;
            if ((Event.OptionLoad.Contains(str) || str is "CakeshopInfoLong" or "CakeshopInfo" or "Cakeshop") && !Event.Special && !Event.CheckRole(CustomRoles.Cakeshop)) return $"<INVALID:{str}>";
            if (str is "VegaInfoLong" or "VegaInfo" or "Vega" && !Event.CheckRole(CustomRoles.Vega)) return $"<INVALID:{str}>";
            if (str is "AltairInfoLong" or "AltairInfo" or "Altair" && !Event.CheckRole(CustomRoles.Altair)) return $"<INVALID:{str}>";
            if (str is "Chameleon" or "ChameleonInfo" or "ChameleonInfoLong" && !Event.CheckRole(CustomRoles.Chameleon)) return $"<INVALID:{str}>";
            if (str is "SpeedStar" or "SpeedStarInfo" or "SpeedStarInfoLong" && !Event.CheckRole(CustomRoles.SpeedStar)) return $"<INVALID:{str}>";
            if (translateMaps.TryGetValue(str, out var dic) && (!dic.TryGetValue((int)langId, out res) && dic.ContainsKey(0) || string.IsNullOrEmpty(res))) //strに該当する&無効なlangIdかresが空
            {
                res = $"*{dic[0]}";
            }
            if (specialMaps.TryGetValue(str, out var data))
            {
                if (data.TryGetValue(EventEnum.Now, out var langData))
                {
                    if (langData.TryGetValue((int)langId, out var specialStr) && !string.IsNullOrEmpty(specialStr))
                        res = specialStr;
                }
                else if (Main.CustomName?.Value ?? false)
                {
                    var activeEvent = Event.GetActiveEvent();
                    if (data.TryGetValue(activeEvent, out var _langData))
                    {
                        if (_langData.TryGetValue((int)langId, out var specialStr) && !string.IsNullOrEmpty(specialStr))
                            res = specialStr;
                    }
                }
            }

            if (!translateMaps.ContainsKey(str)) //translateMapsにない場合、StringNamesにあれば取得する
            {
                if (_stringNamesLookup == null)
                {
                    var lookup = new Dictionary<string, StringNames>();
                    foreach (var stringName in EnumHelper.GetAllValues<StringNames>())
                    {
                        var name = stringName.ToString();
                        if (!lookup.ContainsKey(name)) lookup[name] = stringName;
                    }
                    _stringNamesLookup = lookup;
                }
                if (_stringNamesLookup.TryGetValue(str, out var matchedStringName))
                    res = GetString(matchedStringName);
            }
            if (res == null)
            {
                res = $"<INVALID:{str}>";
                if (NotString.Contains(res)) return res;
                NotString.Add(res);
                Logger.Warn($"未翻訳の関数 : {str}", "Translator");
#if DEBUG
                // 実際になかったキーもmissing_keyに記録する。
                TownOfHost.Modules.FullTextKeyChecker.RecordUnresolvedKey(str);
#endif
            }
            return res;
        }
        public static string GetString(StringNames stringName)
            => DestroyableSingleton<TranslationController>.Instance.GetString(stringName, new Il2CppReferenceArray<Il2CppSystem.Object>(0));

        /// <summary>
        /// 翻訳ファイルから指定されたキーで翻訳を探し、<br/>
        /// 見つからなければEmptyを返します
        /// </summary>
        public static string TryGetString(string s)
        {
            var CurrentLanguage = TranslationController.Instance.currentLanguage.languageID;
            var lang = CurrentLanguage;
            if (Main.ForceJapanese.Value && Main.JapaneseRoleName.Value)
                lang = SupportedLangs.Japanese;
            else if (CurrentLanguage == SupportedLangs.Japanese && !Main.JapaneseRoleName.Value)
                lang = SupportedLangs.English;

            string str = GetString(s, lang);
            return str.Contains("INVALID") ? string.Empty : str;
        }

        private static Dictionary<string, string> _keyByValueIndex;
        /// <summary>
        /// 翻訳ファイルから指定されたValueでキーを探します。<br/>
        /// また、翻訳ファイルに見つからない場合はEmptyが返されます。
        /// <b><u>中身がとてもシンプルなので問題があるかもしれません。</u></b>
        /// </summary>
        public static string GetKeyByValue(string v)
        {
            // 逆引きは一度だけ作る
            if (_keyByValueIndex == null)
            {
                var index = new Dictionary<string, string>();
                foreach (var map in translateMaps)
                    foreach (var text in map.Value.Values)
                        if (text != null && !index.ContainsKey(text)) index[text] = map.Key;
                _keyByValueIndex = index;
            }
            return _keyByValueIndex.TryGetValue(v, out var key) ? key : string.Empty;
        }

        public static string GetRoleString(string str)
        {
            var CurrentLanguage = TranslationController.Instance.currentLanguage.languageID;
            var lang = CurrentLanguage;
            if (Main.ForceJapanese.Value && Main.JapaneseRoleName.Value)
                lang = SupportedLangs.Japanese;
            else if (CurrentLanguage == SupportedLangs.Japanese && !Main.JapaneseRoleName.Value)
                lang = SupportedLangs.English;

            if (DebugModeManager.HideRoleName?.GetBool() == true)
                return new string('?', GetString(str, lang).Length);

            return GetString(str, lang);
        }
        public static void LoadCustomTranslation(string filename, SupportedLangs lang)
        {
            if (Main.IsAndroid()) return;
            string path = @$"./{LANGUAGE_FOLDER_NAME}/{filename}";
            if (File.Exists(path))
            {
                Logger.Info($"カスタム翻訳ファイル「{filename}」を読み込み", "LoadCustomTranslation");
                using StreamReader sr = new(path, Encoding.GetEncoding("UTF-8"));
                string text;
                string[] tmp = Array.Empty<string>();
                _keyByValueIndex = null;
                while ((text = sr.ReadLine()) != null)
                {
                    tmp = text.Split(":");
                    if (tmp.Length > 1 && tmp[1] != "")
                    {
                        try
                        {
                            translateMaps[tmp[0]][(int)lang] = tmp.Skip(1).Join(delimiter: ":").Replace("\\n", "\n").Replace("\\r", "\r");
                        }
                        catch (KeyNotFoundException)
                        {
                            Logger.Warn($"「{tmp[0]}」は有効なキーではありません。", "LoadCustomTranslation");
                        }
                    }
                }
            }
            else
            {
                Logger.Error($"カスタム翻訳ファイル「{filename}」が見つかりませんでした", "LoadCustomTranslation");
            }
        }

        private static void CreateTemplateFile()
        {
            var sb = new StringBuilder();

            foreach (var title in translateMaps)
            {
                if (!title.Value.TryGetValue(0, out var text))
                {
                    Logger.Error($"翻訳キー「{title.Key}」に言語ID'0'がありません。登録キー: [{string.Join(", ", title.Value.Keys)}]", "CreateTemplateFile");
                    continue;
                }

                sb.Append($"{title.Key}:{text.Replace("\n", "\\n").Replace("\r", "\\r")}\n");
            }

            File.WriteAllText(@$"./{LANGUAGE_FOLDER_NAME}/template_English.dat", sb.ToString());

            sb.Clear();

            foreach (var title in translateMaps) sb.Append($"{title.Key}:\n");

            File.WriteAllText(@$"./{LANGUAGE_FOLDER_NAME}/template.dat", sb.ToString());
        }
        public static void ExportCustomTranslation()
        {
            LoadLangs();
            var sb = new StringBuilder();
            var lang = TranslationController.Instance.currentLanguage.languageID;
            foreach (var title in translateMaps)
            {
                if (!title.Value.TryGetValue((int)lang, out var text)) text = "";
                sb.Append($"{title.Key}:{text.Replace("\n", "\\n").Replace("\r", "\\r")}\n");
            }
            File.WriteAllText(@$"./{LANGUAGE_FOLDER_NAME}/export_{lang}.dat", sb.ToString());
        }

        public static bool IsRegistered(string key) => translateMaps.ContainsKey(key) || specialMapsAll.ContainsKey(key);
    }
}