// 初期状態のテキスト
// Valueの保存
/*
using System;
using System.IO;
using System.Text;
using TMPro;
using TownOfHost.Attributes;
using TownOfHost.Modules.ClientOptions;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TownOfHost
{
    public static class SplitSettingsScreen
    {
        private static readonly DirectoryInfo SYSTEM_FOLDER_INFO = new("./TOHF_DATA/System");
        private static readonly FileInfo SPLIT_SETTINGS_INFO = new($"{SYSTEM_FOLDER_INFO.FullName}/SplitSettingData.txt");
        
        public static SlideBar SplitSettingsBar { get; private set; }
        public static TextMeshPro SplitSettingsText { get; private set; }
        public static TextMeshPro WarningText { get; private set; }

        [PluginModuleInitializer]
        public static void Load()
        {
            if (!SYSTEM_FOLDER_INFO.Exists)
            {
                SYSTEM_FOLDER_INFO.Create();
                SYSTEM_FOLDER_INFO.Attributes |= FileAttributes.Hidden;
            }

            if (!SPLIT_SETTINGS_INFO.Exists)
            {
                SPLIT_SETTINGS_INFO.Create().Dispose();
                using (StreamWriter writer = SPLIT_SETTINGS_INFO.AppendText())
                {
                    writer.Write("0.5");
                }
            }
        }

        public static int GetValue()
        {
            if (SplitSettingsBar?.Value == null)
            {
                using (StreamReader sr = new(SPLIT_SETTINGS_INFO.FullName))
                {
                    string line;
                    if ((line = sr.ReadLine()) != null)
                    {
                        // 変換
                        if (float.TryParse(line, out float value))
                            return ConvertValue(value);
                    }
                }
            }
            else return ConvertValue(SplitSettingsBar.Value);
            return ConvertValue(0.5f);
        }
        public static void Init(OptionsMenuBehaviour __instance)
        {
            if (AmongUsClient.Instance?.AmHost == true)
            {
                SplitSettingsText = Object.Instantiate(__instance.JoystickSizeSlider.transform.FindChild("Text_TMP").GetComponent<TextMeshPro>(), ClientActionItem.CustomBackground.transform);
                SplitSettingsText.text = "Initualing now...";
                SplitSettingsText.transform.localPosition = new(0f, -1.2f, ClientActionItem.CustomBackground.transform.localPosition.z);

                WarningText = Object.Instantiate(__instance.JoystickSizeSlider.transform.FindChild("Text_TMP").GetComponent<TextMeshPro>(), ClientActionItem.CustomBackground.transform);
                WarningText.text = "<size=60%>Initualing now...</size>";
                WarningText.transform.localPosition = new(0f, -1.5f, ClientActionItem.CustomBackground.transform.localPosition.z);
                WarningText.enabled = false;
                WarningText.gameObject.SetActive(false);

                var bar = Object.Instantiate(__instance.JoystickSizeSlider, ClientActionItem.CustomBackground.transform);
                bar.transform.localPosition = new(-2.2f, -0.8f, ClientActionItem.CustomBackground.transform.localPosition.z);
                bar.transform.localScale = new(1.2f, 1.2f, bar.transform.localScale.z);
                bar.Bar.transform.localPosition -= new Vector3(0.4f, 0);
                bar.transform.transform.SetLocalZ(ClientActionItem.CustomBackground.transform.localPosition.z);
                bar.gameObject.SetActive(true);
                bar.OnValueChange = new();
                bar.OnValueChange.AddListener((Action)OnChangeValue);
                bar.transform.FindChild("Text_TMP").GetComponent<TextMeshPro>().DestroyTranslator();
                bar.transform.FindChild("Text_TMP").GetComponent<TextMeshPro>().text = Translator.GetString("SplitSettings");

                bar.enabled = true;
                bar.gameObject.SetActive(true);

                SplitSettingsBar = bar;

                _ = new LateTask(() =>
                {
                    // 初期値の設定
                    using (StreamReader sr = new(SPLIT_SETTINGS_INFO.FullName))
                    {
                        string line;
                        if ((line = sr.ReadLine()) != null)
                        {
                            // 変換
                            if (float.TryParse(line, out float value))
                            {
                                if (value <= 1f)
                                {
                                    SplitSettingsBar.SetValue(value);
                                    Logger.Info($"{value}にセット", "SplitSettingsScreen");
                                }
                                else
                                {
                                    SplitSettingsBar.SetValue(1f);
                                    Logger.Warn($"{value}が1を超えています。\nValueを1fにセットしました。", "SplitSettingsScreen");
                                }
                            }
                            else
                            {
                                File.WriteAllText(SPLIT_SETTINGS_INFO.FullName, "0.5");
                                SplitSettingsBar.SetValue(0.5f);
                                Logger.Warn($"{line}をfloatに変換しようとしましたが、失敗しました。\nファイルに「0.5」を書き込み、Valueを0.5にセットしました", "SplitSettingsScreen");
                            }
                        }
                        else
                        {
                            File.WriteAllText(SPLIT_SETTINGS_INFO.FullName, "0.5");
                            SplitSettingsBar.SetValue(0.5f);
                            Logger.Warn($"ファイルの1行目を読み取ろうとしましたが、ファイルが空でした。\nファイルに「0.5」を書き込み、Valueを0.5にセットしました", "SplitSettingsScreen");
                        }
                    }
                    SplitSettingsBar.UpdateValue();

                }, 0.8f, "SplitSettings_SetValue");

                SplitSettingsText.enabled = false;
                SplitSettingsText.gameObject.SetActive(false);
                WarningText.enabled = false;
                WarningText.gameObject.SetActive(false);
            }

        }

        public static void OnChangeValue()
        {
            if (SplitSettingsBar == null ||
                SplitSettingsText == null ||
                WarningText == null)
                return;

            SplitSettingsText.enabled = true;
            SplitSettingsText.gameObject.SetActive(true);

            var v = GetValue();
            var colorCode = v == 2500 ? "ff0000" : (v >= 2250 ? "ff5e09" : (v >= 2000 ? "fff800" : "ffffff"));
            SplitSettingsText.text = $"<color=#{colorCode}>{v}</color>";
            File.WriteAllText(SPLIT_SETTINGS_INFO.FullName, SplitSettingsBar.Value.ToString());
            if (v >= 2000)
            {
                WarningText.text = $"<size=60%><color=#{colorCode}>" + "SplitSettingsWarn".GetString() + "</color></size>";
            }
            WarningText.enabled = v >= 2000;
            WarningText.gameObject.SetActive(v >= 2000);
        }

        public static int ConvertValue(float value)
        {
            value = Mathf.Clamp01(value);
            int integer = Mathf.RoundToInt(value * 24f);
            return 100 + 100 * integer;
        }
    }
}
*/