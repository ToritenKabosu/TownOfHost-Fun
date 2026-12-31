// 参考: https://github.com/Gurge44/EndlessHostRoles/blob/main/Roles/AddOns/IAddon.cs
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace TownOfHost.Roles.Core
{
    public enum AddonType : byte
    {
        Buff,
        Debuff,
    }

    /// <summary>
    /// 属性に付けるインターフェイス。<br/>
    /// 実装必須プロパティとメソッドを定義すれば、自動的にアドオンとして認識されるが、<br/>
    /// main側のカラーコード初期化処理は必要。
    /// </summary>
    public interface IAddon
    {
        public abstract int Id { get; }
        public abstract CustomRoles Role { get; }
        public abstract AddonType Type { get; }
        public abstract string RoleMark { get; }
        public abstract string Command { get; }
        public Color RoleColor { get => UtilsRoleText.GetRoleColor(Role); }
        public From From { get => From.None; }
        public bool DisableSystemAdd { get => false; }
        public bool DisableSystemOnGameEnd { get => false; }
        public string SubRoleMark
        {
            get
            {
                var customMark = CustomAddonMark.GetCustomMark(Role);
                return Utils.ColorString(RoleColor, customMark != "" ? customMark : RoleMark);
            }
        }
        public List<byte> PlayerIdList { get; protected set; }

        public virtual void SetupCustomOption() { }

        public void SystemInit()
        {
            PlayerIdList = new();
        }
        public virtual void Init() { }
        public void SystemAdd(byte playerId)
        {
            if (!DisableSystemAdd)
            {
                if (PlayerIdList == null) PlayerIdList = new();
                PlayerIdList.Add(playerId);
            }
        }
        public virtual void Add(byte playerId) { }
        public void SystemOnGameEnd()
        {
            if (!DisableSystemOnGameEnd)
            {
                PlayerIdList?.Clear();
            }
        }
        public virtual void OnGameEnd() { }

        private static IEnumerable<IAddon> AllAddons;
        private static HashSet<CustomRoles> allAddonRoles;
        private static HashSet<CustomRoles> buffAddonRoles;
        private static HashSet<CustomRoles> debuffAddonRoles;
        // 参考: https://github.com/Gurge44/EndlessHostRoles/blob/32c4bddecceb2f8b1975887c9664afce18e0ee47/Modules/OptionHolder.cs#L1499-L1509
        public static IEnumerable<IAddon> GetAllAddons()
        {
            CheckAndInitAllAddons();
            return AllAddons;
        }
        public static bool IsAddon(CustomRoles role)
        {
            CheckAndInitAllAddons();
            return allAddonRoles.Contains(role);
        }
        public static bool IsBuffAddon(CustomRoles role)
        {
            CheckAndInitAllAddons();
            return buffAddonRoles.Contains(role);
        }
        public static bool IsDebuffAddon(CustomRoles role)
        {
            CheckAndInitAllAddons();
            return debuffAddonRoles.Contains(role);
        }
        private static void CheckAndInitAllAddons()
        {
            if (AllAddons == null)
            {
                var langId = SupportedLangs.English;
                if (TranslationController.InstanceExists && TranslationController.Instance.currentLanguage != null)
                {
                    langId = TranslationController.Instance.currentLanguage.languageID;
                }

                AllAddons =
                Assembly
                .GetExecutingAssembly()
                .GetTypes()
                .Where(t => typeof(IAddon).IsAssignableFrom(t) && !t.IsInterface)
                .OrderBy(t => Translator.GetString(t.Name),
                         StringComparer.Create(langId switch
                         {
                             SupportedLangs.English => new CultureInfo("en-US"),
                             SupportedLangs.Latam => new CultureInfo("es-419"),
                             SupportedLangs.Brazilian => new CultureInfo("pt-BR"),
                             SupportedLangs.Portuguese => new CultureInfo("pt-PT"),
                             SupportedLangs.Korean => new CultureInfo("ko-KR"),
                             SupportedLangs.Russian => new CultureInfo("ru-RU"),
                             SupportedLangs.Dutch => new CultureInfo("nl-NL"),
                             SupportedLangs.Filipino => new CultureInfo("fil-PH"),
                             SupportedLangs.French => new CultureInfo("fr-FR"),
                             SupportedLangs.German => new CultureInfo("de-DE"),
                             SupportedLangs.Italian => new CultureInfo("it-IT"),
                             SupportedLangs.Japanese => new CultureInfo("ja-JP"),
                             SupportedLangs.Spanish => new CultureInfo("es-ES"),
                             SupportedLangs.SChinese => new CultureInfo("zh-CN"),
                             SupportedLangs.TChinese => new CultureInfo("zh-TW"),
                             SupportedLangs.Irish => new CultureInfo("ga-IE"),
                             _ => CultureInfo.InvariantCulture
                         }, false))
                .Select(type => (IAddon)Activator.CreateInstance(type))
                .Where(x => x != null)
                // 遅延評価のままだと列挙のたびにアセンブリ全体のリフレクションが走る
                .ToArray()
                ;

                // キャッシュの作成
                allAddonRoles = new();
                buffAddonRoles = new();
                debuffAddonRoles = new();
                foreach (var addon in AllAddons)
                {
                    allAddonRoles.Add(addon.Role);
                    switch (addon.Type)
                    {
                        case AddonType.Buff: buffAddonRoles.Add(addon.Role); break;
                        case AddonType.Debuff: debuffAddonRoles.Add(addon.Role); break;
                    }
                }
            }
        }
    }
}
