using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using HarmonyLib;
using TownOfHost.Roles.Core;

namespace TownOfHost.Modules;

public static class OptionSaver
{
    private static readonly DirectoryInfo SaveDataDirectoryInfo = new("./TOHF_DATA/System");
    private static readonly FileInfo OptionSaverFileInfo = new($"{SaveDataDirectoryInfo.FullName}/Options_TOHf.json");
    private static readonly LogHandler logger = Logger.Handler(nameof(OptionSaver));
    private static bool saveFailedLogged = false;

    public static void Initialize()
    {
        if (!SaveDataDirectoryInfo.Exists)
        {
            SaveDataDirectoryInfo.Create();
            SaveDataDirectoryInfo.Attributes |= FileAttributes.Hidden;
        }
        if (!OptionSaverFileInfo.Exists)
        {
            OptionSaverFileInfo.Create().Dispose();
        }
        /*バグり散らかしてv30に戻したいってのがなくなるまで削除処理を入れないでおく。
        FileInfo oldinfo = new($"{SaveDataDirectoryInfo.FullName}/Options_TOHk.json");
        if (oldinfo.Exists)
        {
            oldinfo.Delete();
        }*/
    }
    /// <summary>現在のオプションからjsonシリアライズ用のオブジェクトを生成</summary>
    private static SerializableOptionsData GenerateOptionsData()
    {
        Dictionary<int, int> singleOptions = new();
        Dictionary<int, int[]> presetOptions = new();
        Dictionary<int, Dictionary<int, int[]>> assignOptions = new();
        foreach (var option in OptionItem.AllOptions)
        {
            if (option.IsSingleValue)
            {
                if (!singleOptions.TryAdd(option.Id, option.SingleValue))
                {
                    logger.Warn($"SingleOptionのID {option.Id} が重複");
                }
            }
            else if (option is AssignOptionItem assignOptionitem)
            {
                Dictionary<int, int[]> assign = new();

                var i = 0;
                foreach (var _ in option.AllValues)
                {
                    List<int> ids = new();
                    if (assignOptionitem.RoleValues.Count <= 0)
                    {
                        assign.Add(i, []);

                        i++;
                        continue;
                    }
                    assignOptionitem.RoleValues[i].Do(role =>
                    {
                        ids.Add(role.GetRoleInfo()?.ConfigId ?? (Options.CustomRoleSpawnChances.TryGetValue(role, out var opt) ? opt.Id : -100));
                    });

                    assign.Add(i, ids.ToArray());
                    i++;
                }
                if (!assignOptions.TryAdd(option.Id, assign))
                {
                    logger.Warn($"アサインオプションの{option.Id}が重複");
                }
            }
            else if (!presetOptions.TryAdd(option.Id, option.AllValues))
            {
                logger.Warn($"プリセットオプションのID {option.Id} が重複");
            }
        }
        return new SerializableOptionsData
        {
            Version = Version,
            SingleOptions = singleOptions,
            PresetOptions = presetOptions,
            AssignOptions = assignOptions,
        };
    }
    /// <summary>デシリアライズされたオブジェクトを読み込み，オプション値を設定</summary>
    private static void LoadOptionsData(SerializableOptionsData serializableOptionsData)
    {
        if (serializableOptionsData.Version != Version)
        {
            // 今後バージョン間の移行方法を用意する場合，ここでバージョンごとの変換メソッドに振り分ける
            logger.Info($"読み込まれたオプションのバージョン {serializableOptionsData.Version} が現在のバージョン {Version} と一致しないためデフォルト値で上書きします");
            // バックアップだけ取っておく
            string backupPath = OptionSaverFileInfo.FullName + $".{Main.PluginVersion}.{DateTime.Now:yyyyMMdd_HHmmss}.bak";
            try
            {
                // 既存ファイルがあれば削除してから退避
                if (File.Exists(backupPath))
                    File.Delete(backupPath);

                File.Move(OptionSaverFileInfo.FullName, backupPath);

                logger.Info("退避完了: " + backupPath);
            }
            catch (Exception ex)
            {
                logger.Error($"バージョンの古いファイルの退避に失敗したため、諦めて初期データで続行します({ex})");
            }
            // 上書き
            Save();
            Main.Preset1.Value = Translator.GetString("Preset_1");
            Main.Preset2.Value = Translator.GetString("Preset_2");
            Main.Preset3.Value = Translator.GetString("Preset_3");
            Main.Preset4.Value = Translator.GetString("Preset_4");
            Main.Preset5.Value = Translator.GetString("Preset_5");
            Main.Preset6.Value = Translator.GetString("Preset_6");
            Main.Preset7.Value = Translator.GetString("Preset_7");
            return;
        }
        Dictionary<int, int> singleOptions = serializableOptionsData.SingleOptions ?? new();
        Dictionary<int, int[]> presetOptions = serializableOptionsData.PresetOptions ?? new();
        Dictionary<int, Dictionary<int, int[]>> assignOptions = serializableOptionsData.AssignOptions ?? new();
        foreach (var singleOption in singleOptions)
        {
            var id = singleOption.Key;
            var value = singleOption.Value;
            if (OptionItem.FastOptions.TryGetValue(id, out var optionItem))
            {
                optionItem.SetValue(value, doSave: false);
            }
        }
        foreach (var presetOption in presetOptions)
        {
            var id = presetOption.Key;
            var values = presetOption.Value;
            if (OptionItem.FastOptions.TryGetValue(id, out var optionItem))
            {
                optionItem.SetAllValues(values);
            }
        }
        foreach (var assignoption in assignOptions)
        {
            var id = assignoption.Key;
            var values = assignoption.Value;
            if (OptionItem.FastOptions.TryGetValue(id, out var optionItem))
            {
                if (optionItem is AssignOptionItem assignOptionItem)
                {
                    Dictionary<int, List<CustomRoles>> role = new();
                    foreach (var item in values)
                    {
                        List<CustomRoles> rolelist = new();
                        if (item.Value.Count() <= 0)
                        {
                            role.Add(item.Key, rolelist);
                            continue;
                        }
                        foreach (var roleid in item.Value)
                        {
                            // AllOptionsはFastOptionsと同じListなのでFastOptionsでいい
                            if (OptionItem.FastOptions.TryGetValue(roleid, out var roleopt))
                            {
                                rolelist.Add(roleopt.CustomRole);
                            }
                            else if (roleid is -1) rolelist.Add(CustomRoles.Crewmate);
                            else if (roleid is -3) rolelist.Add(CustomRoles.Impostor);
                            else
                            {
                                var info = CustomRoleManager.AllRolesInfo.Values.FirstOrDefault(x => x.ConfigId == roleid);
                                if (info is not null)
                                {
                                    rolelist.Add(info.RoleName);
                                }
                            }
                        }
                        role.Add(item.Key, rolelist);
                    }
                    assignOptionItem.RoleValues = role;
                    for (var i = 0; i < OptionItem.NumPresets; i++)
                    {
                        if (!assignOptionItem.RoleValues.ContainsKey(i))
                            assignOptionItem.RoleValues[i] = new();
                    }
                }
            }
        }
    }
    /// <summary>現在のオプションをjsonファイルに保存</summary>
    public static void Save()
    {
        // 接続済みで，ホストじゃなければ保存しない
        if (AmongUsClient.Instance != null && !AmongUsClient.Instance.AmHost)
        {
            return;
        }
        try
        {
            var jsonString = JsonSerializer.Serialize(GenerateOptionsData(), SaveJsonOptions);
            UtilsFile.AtomicWriteText(OptionSaverFileInfo.FullName, jsonString);
            saveFailedLogged = false;
        }
        catch (Exception ex)
        {
            if (!saveFailedLogged)
            {
                logger.Error("オプションの保存に失敗しました: " + ex.Message);
                saveFailedLogged = true;
            }
        }
    }
    // 毎回生成するとシリアライザの内部キャッシュが使えないので使い回す
    private static readonly JsonSerializerOptions SaveJsonOptions = new() { WriteIndented = true };
    /// <summary>jsonファイルからオプションを読み込み</summary>
    public static void Load()
    {
        try
        {
            var jsonString = File.ReadAllText(OptionSaverFileInfo.FullName);
            // 空なら読み込まず，デフォルト値をセーブする
            if (string.IsNullOrWhiteSpace(jsonString))
            {
                logger.Info("オプションデータが空のためデフォルト値を保存");
                Save();
                return;
            }

            var serializableOptionsData = JsonSerializer.Deserialize<SerializableOptionsData>(jsonString)
                ?? throw new JsonException("JSONデータがnullです");
            LoadOptionsData(serializableOptionsData);
        }
        catch (JsonException)
        {
            ErrorText.Instance?.AddError(ErrorCode.OptionErrorAndBackup);

            logger.Error("jsonデータの解析に失敗しました");
            logger.Info("ファイルが破損している可能性があるため、.bakファイルに退避し、初期データで続行します");
            string backupPath = OptionSaverFileInfo.FullName + $".{DateTime.Now:yyyyMMdd_HHmmss}.bak";

            try
            {
                // 既存ファイルがあれば削除してから退避
                if (File.Exists(backupPath))
                    File.Delete(backupPath);

                File.Move(OptionSaverFileInfo.FullName, backupPath);

                logger.Info("退避完了: " + backupPath);
            }
            catch (Exception ex)
            {
                logger.Error($"破損ファイルの退避に失敗したため、諦めて初期データで続行します({ex})");
            }
            Save();
        }
        catch (Exception ex)
        {
            logger.Error("オプションデータの読み込みに失敗しました: " + ex);
            logger.Info("ファイルが破損している可能性があるため、.bakファイルに退避し、初期データで続行します");
            string backupPath = OptionSaverFileInfo.FullName + $".{DateTime.Now:yyyyMMdd_HHmmss}.bak";

            try
            {
                // 既存ファイルがあれば削除してから退避
                if (File.Exists(backupPath))
                    File.Delete(backupPath);

                File.Move(OptionSaverFileInfo.FullName, backupPath);

                logger.Info("退避完了: " + backupPath);
            }
            catch (Exception ex2)
            {
                logger.Error($"破損ファイルの退避に失敗したため、諦めて初期データで続行します({ex2})");
            }
            Save();
        }
    }

    /// <summary>json保存に適したオプションデータ</summary>
    public class SerializableOptionsData
    {
        public int Version { get; init; }
        /// <summary>プリセット外のオプション</summary>
        public Dictionary<int, int> SingleOptions { get; init; }
        /// <summary>プリセット内のオプション</summary>
        public Dictionary<int, int[]> PresetOptions { get; init; }
        /// <summary>アサインオプション</summary>
        public Dictionary<int, Dictionary<int, int[]>> AssignOptions { get; init; }
    }

    /// <summary>オプションの形式に互換性のない変更(プリセット数変更など)を加えるときはここの数字を上げる</summary>
    public const int Version = 4;
}
