using System;
using System.Collections.Generic;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using TownOfHost;
using TownOfHost.Modules.Extensions;
using TownOfHost.Roles.Core;
using static TownOfHost.GameSettingMenuStartPatch;

public static class SettingsHistoryManager
{
    private static List<string> history = new();
    private static int currentIndex = -1;

    // 履歴適用中フラグ（GoBack / GoForward による遷移を判定）
    private static bool isApplyingHistory = false;

    public static void InitHistory()
    {
        history = new();
        currentIndex = -1;
    }

    public static void DestoryHistory()
    {
        history.Clear();
        currentIndex = -1;
    }

    /// <summary>
    /// 画面が切り替わったときに呼び出してね
    /// </summary>
    public static void NavigateTo(string pageId)
    {
        if (isApplyingHistory) return;

        if (currentIndex >= 0 && currentIndex < history.Count && history[currentIndex] == pageId) return;

        if (currentIndex < history.Count - 1) history.RemoveRange(currentIndex + 1, history.Count - (currentIndex + 1));

        history.Add(pageId);
        currentIndex++;
    }

    public static void GoBack()
    {
        if (currentIndex > 0) // 履歴が存在するなら
        {
            currentIndex--;
            string previousPage = history[currentIndex];

            try
            {
                isApplyingHistory = true;
                ApplyPage(previousPage);
            }
            finally
            {
                isApplyingHistory = false;
            }
        }
    }

    public static void GoForward()
    {
        if (currentIndex < history.Count - 1) // 履歴が存在するなら
        {
            currentIndex++;
            string nextPage = history[currentIndex];

            try
            {
                isApplyingHistory = true;
                ApplyPage(nextPage);
            }
            finally
            {
                isApplyingHistory = false;
            }
        }
    }

    /// <summary>
    /// 画面の切り替え
    /// </summary>
    private static void ApplyPage(string pageId)
    {
        string[] splitResult = pageId.Split('.');
        if (splitResult.Length < 2) return;

        var key = splitResult[0];
        var value = splitResult[1];

        switch (key)
        {
            case "Tab":
                if (int.TryParse(value, out var index))
                {
                    GameSettingMenu.Instance?.ChangeTab(index, false);
                }
                break;

            case "ModTab":
                if (Enum.TryParse(typeof(TownOfHost.TabGroup), value, out var tabGroup))
                {
                    var length = EnumHelper.GetAllValues<TownOfHost.TabGroup>().Length;
                    var tab = (TownOfHost.TabGroup)tabGroup;

                    // コルーチンとして起動する
                    if (GameSettingMenu.Instance != null)
                    {
                        GameSettingMenu.Instance.StartCoroutine(
                            OpenTab(length, tab).SafeWrap().WrapToIl2Cpp()
                        );
                    }

                    if (int.TryParse(splitResult[2], out int y))
                    {
                        ModSettingsTab.scrollBar.Inner.localPosition = new(ModSettingsTab.scrollBar.Inner.localPosition.x, y, ModSettingsTab.scrollBar.Inner.localPosition.z);
                    }
                }
                break;

            case "RoleSettings":
                if (splitResult.Length >= 3 && Enum.TryParse(typeof(CustomRoles), value, out var roleObj))
                {
                    var role = (CustomRoles)roleObj;
                    if (int.TryParse(splitResult[2], out int optid))
                    {
                        // 辞書キーの存在チェック
                        if (!optionGenerated.TryGetValue(optid, out var option)) break;
                        if (!rolebutton.TryGetValue(role, out var button)) break;

                        var tab = TownOfHost.TabGroup.MainSettings;
                        SimpleRoleInfo info;
                        if ((info = role.GetRoleInfo()) != null) tab = info.Tab;
                        else if (role.IsCombinationRole()) tab = TownOfHost.TabGroup.Combinations;
                        else if (role.IsGhostRole()) tab = TownOfHost.TabGroup.GhostRoles;
                        else if (role.IsSubRole())
                        {
                            if (role.IsLovers()) tab = TownOfHost.TabGroup.Lovers;
                            else if (role.IsAddOn()) tab = TownOfHost.TabGroup.Addons;
                        }

                        var LabelBackgroundSprite = UtilsSprite.LoadSprite("TownOfHost.Resources.Label.LabelBackground.png");
                        var LabelBackgroundToolSprite =  UtilsSprite.LoadSprite("TownOfHost.Resources.Label.LabelBackgroundTool.png");

                        NowRoleTab = CustomRoles.NotAssigned;

                        // 先にタブの方を開く
                        if (GameSettingMenu.Instance != null)
                        {
                            var length = EnumHelper.GetAllValues<TownOfHost.TabGroup>().Length;
                            GameSettingMenu.Instance.StartCoroutine(
                                OpenTab(length, tab).SafeWrap().WrapToIl2Cpp()
                            );
                        }

                        OpenRoleSettings(
                            option, role, tab, button,
                            option.OptionBehaviour as StringOption,
                            LabelBackgroundSprite, LabelBackgroundToolSprite,
                            GameSettingMenu.Instance.RoleSettingsTab.transform.parent
                        );
                    }
                }
                break;
        }
    }
}