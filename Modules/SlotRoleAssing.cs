using System;
using System.Collections.Generic;
using TownOfHost.Roles.Core;
using UnityEngine;

namespace TownOfHost
{
    public static class SlotButton
    {
        public static PassiveButton SlotOptionButton;
        public static void Destroy()
        {
            SlotOptionButton = null;
        }
        public static void Create(PassiveButton @base, Transform parent)
        {
            SlotOptionButton = UnityEngine.Object.Instantiate(@base, parent);
            SlotOptionButton.SelectButton(false);
            SlotOptionButton.gameObject.SetActive(false);
        }
        public static void SettingButton()
        {
            if (SlotOptionButton)
            {
                SlotOptionButton.gameObject.name = "SlotOptionButton";
                SlotOptionButton.buttonText.text = $"{"SlotRoleTitle".GetString()}";

                SlotOptionButton.inactiveSprites.GetComponent<SpriteRenderer>().color =
                SlotOptionButton.activeSprites.GetComponent<SpriteRenderer>().color =
                SlotOptionButton.selectedSprites.GetComponent<SpriteRenderer>().color = StringHelper.CodeColor("#e0c25f");
                SlotOptionButton.buttonText.DestroyTranslator();
            }

        }
        public static void SetAction()
        {
            SlotOptionButton.OnClick = new();
            SlotOptionButton.OnClick.AddListener((Action)(() =>
            {
                GameSettingMenuStartPatch.tabButtons[(int)TabGroup.SlotOptions].OnClick.Invoke();
                SlotOptionButton.SelectButton(true);
                GameSettingMenuChangeTabPatch.meg = "SlotSettingsInfo".GetString();

            }));
        }
        public static void Update(bool inActive)
        {
            SlotOptionButton.gameObject.SetActive(inActive);
            SlotOptionButton.transform.localPosition = new(-2f, 3.31f);
            SlotOptionButton.transform.localScale = new(0.6f, 0.6f, SlotOptionButton.transform.localScale.z);
        }
    }

    static class SlotRoleAssign
    {
        public static List<SlotBaseOptionInfo> SlotRoles = new();
        public static void SetupOptionItem()
        {
            for (var i = 0; i < 15; i++)
            {
                var slotEnabled = (BooleanOptionItem)BooleanOptionItem.Create(114000 + i * 100, $"SlotEnabled{i + 1}", false, TabGroup.SlotOptions, false).SetHeader(i is 0).SetColorcode("#efd87f").SetTooltip(() => i is 0 ? Translator.GetString("SlotRoleInfo") : "");
                var slotrole = (AssignOptionItem)AssignOptionItem.Create(114000 + i * 100 + 1, "SlotRole", 0, TabGroup.SlotOptions, false, true, true, true, true, false).SetParent(slotEnabled);
                var slotMax = (IntegerOptionItem)IntegerOptionItem.Create(114000 + i * 100 + 2, "SlotMax", new(1, 15, 1), 1, TabGroup.SlotOptions, false).SetParent(slotEnabled);

                SlotRoles.Add(new SlotBaseOptionInfo(slotEnabled, slotrole, slotMax));
            }
        }

        public static bool IsSeted(CustomRoles role)
        {
            if (SlotRoles?.Count is 0 or null) return false;
            foreach (var info in SlotRoles)
            {
                if (info.AssignOption.GetNowRoleValue().Contains(role)) return true;
            }
            return false;
        }

        public static void Reset()
        {
            SlotRoles.Do(info => info.Reset());
        }
    }
    public class SlotBaseOptionInfo
    {
        public BooleanOptionItem EnabledOption;
        public AssignOptionItem AssignOption;
        public IntegerOptionItem MaxOption;
        public List<CustomRoles> AssignedRoles;

        public SlotBaseOptionInfo(BooleanOptionItem enabled, AssignOptionItem assignOptionItem, IntegerOptionItem max)
        {
            EnabledOption = enabled;
            AssignOption = assignOptionItem;
            MaxOption = max;
            AssignedRoles = new List<CustomRoles>();
        }

        public void Reset()
        {
            AssignedRoles.Clear();
        }

        /// <summary>
        /// 役職の割り当てチェックと上書きを行います
        /// </summary>
        /// <param name="role">割り当て予定の役職</param>
        /// <returns>0→変更なし 1→既に割り当て済み 2→排他的アサイン適用</returns>
        public int CheckAssignRole(ref CustomRoles role)
        {
            // 無効だったら何もしない
            if (!EnabledOption.GetBool()) return 0;

            // 既に最大数に達している場合return
            if (AssignedRoles.Count >= MaxOption.GetInt())
            {
                if (AssignOption.GetNowRoleValue().Contains(role)) return 1;

                return 0;
            }

            // 上限に達していない かつ アサイン予定の役職が排他設定に含まれているなら
            if (AssignOption.GetNowRoleValue().Contains(role))
            {
                List<CustomRoles> list = new();

                foreach (var chancerole in AssignOption.GetNowRoleValue())
                {
                    // 重複しないように
                    if (AssignedRoles.Contains(chancerole)) continue;

                    for (var i = 0; i < Options.GetRoleChance(chancerole); i++)
                    {
                        list.Add(chancerole);
                    }
                }

                if (list.Count <= 0) return 0;

                // 抽選
                var select = list[IRandom.Instance.Next(list.Count)];

                AssignedRoles.Add(select);
                role = select;

                return 2;
            }

            return 0;
        }

        public string AssignChanceRolestring()
        {
            List<string> strings = new();
            foreach (var role in AssignOption.GetNowRoleValue())
            {
                strings.Add(UtilsRoleText.GetRoleColorAndtext(role));
            }
            return string.Join(", ", strings);
        }
    }
}