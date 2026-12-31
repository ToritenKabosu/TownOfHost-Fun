using System;
using System.Linq;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using HarmonyLib;
using TMPro;
using TownOfHost.Modules;
using TownOfHost.Modules.Extensions;
using UnityEngine;
using static TownOfHost.Translator;

namespace TownOfHost;

[HarmonyPatch(typeof(GamePresetsTab))]
class PresetMenu
{
    private static bool now = false;

    [HarmonyPatch(nameof(GamePresetsTab.Start)), HarmonyPostfix]
    public static void StartPostfixPatch(GamePresetsTab __instance)
    {
        var AlternateRules = __instance.SecondPresetButton;
        AlternateRules.transform.localScale = new(0.6f, 0.6f);
        AlternateRules.transform.localPosition = new(-0.638f, 0.8f);
        AlternateRules.transform.FindChild("ModeText").GetComponent<TextMeshPro>().sortingOrder = 5;
        AlternateRules.transform.FindChild("Active/Background").GetComponent<SpriteRenderer>().sortingOrder = 0;
        AlternateRules.transform.FindChild("Active/Frame").GetComponent<SpriteRenderer>().sortingOrder = 1;
        AlternateRules.transform.FindChild("Active/Label").GetComponent<SpriteRenderer>().sortingOrder = 2;
        AlternateRules.transform.FindChild("Active/SelectionBackground").GetComponent<SpriteRenderer>().sortingOrder = 3;
        AlternateRules.transform.FindChild("Inactive/Background").GetComponent<SpriteRenderer>().sortingOrder = 0;
        AlternateRules.transform.FindChild("Inactive/Frame").GetComponent<SpriteRenderer>().sortingOrder = 1;
        AlternateRules.transform.FindChild("Inactive/Label").GetComponent<SpriteRenderer>().sortingOrder = 2;
        AlternateRules.transform.FindChild("Selected/Background").GetComponent<SpriteRenderer>().sortingOrder = 0;
        AlternateRules.transform.FindChild("Selected/Frame").GetComponent<SpriteRenderer>().sortingOrder = 1;
        AlternateRules.transform.FindChild("Selected/Label").GetComponent<SpriteRenderer>().sortingOrder = 2;
        AlternateRules.transform.FindChild("Selected/SelectionBackground").GetComponent<SpriteRenderer>().sortingOrder = 3;
        AlternateRules.transform.FindChild("Selected/SelectionBackground/Check").GetComponent<SpriteRenderer>().sortingOrder = 4;
        AlternateRules.transform.FindChild("InactiveSelected/Background").GetComponent<SpriteRenderer>().sortingOrder = 0;
        AlternateRules.transform.FindChild("InactiveSelected/Frame").GetComponent<SpriteRenderer>().sortingOrder = 1;
        AlternateRules.transform.FindChild("InactiveSelected/Label").GetComponent<SpriteRenderer>().sortingOrder = 2;
        AlternateRules.transform.FindChild("InactiveSelected/SelectionBackground").GetComponent<SpriteRenderer>().sortingOrder = 3;
        AlternateRules.transform.FindChild("InactiveSelected/SelectionBackground/Check").GetComponent<SpriteRenderer>().sortingOrder = 4;
        var StandardRules = __instance.StandardPresetButton;//StandardRules
        StandardRules.transform.localScale = new(0.6f, 0.6f);
        StandardRules.transform.localPosition = new(-2.38f, 0.8f, 0);
        StandardRules.transform.FindChild("ModeText").GetComponent<TextMeshPro>().sortingOrder = 5;
        StandardRules.transform.FindChild("Active/Background").GetComponent<SpriteRenderer>().sortingOrder = 0;
        StandardRules.transform.FindChild("Active/Frame").GetComponent<SpriteRenderer>().sortingOrder = 1;
        StandardRules.transform.FindChild("Active/Label").GetComponent<SpriteRenderer>().sortingOrder = 2;
        StandardRules.transform.FindChild("Active/SelectionBackground").GetComponent<SpriteRenderer>().sortingOrder = 3;
        StandardRules.transform.FindChild("Inactive/Background").GetComponent<SpriteRenderer>().sortingOrder = 0;
        StandardRules.transform.FindChild("Inactive/Frame").GetComponent<SpriteRenderer>().sortingOrder = 1;
        StandardRules.transform.FindChild("Inactive/Label").GetComponent<SpriteRenderer>().sortingOrder = 2;
        StandardRules.transform.FindChild("Selected/Background").GetComponent<SpriteRenderer>().sortingOrder = 0;
        StandardRules.transform.FindChild("Selected/Frame").GetComponent<SpriteRenderer>().sortingOrder = 1;
        StandardRules.transform.FindChild("Selected/Label").GetComponent<SpriteRenderer>().sortingOrder = 2;
        StandardRules.transform.FindChild("Selected/SelectionBackground").GetComponent<SpriteRenderer>().sortingOrder = 3;
        StandardRules.transform.FindChild("Selected/SelectionBackground/Check").GetComponent<SpriteRenderer>().sortingOrder = 4;
        StandardRules.transform.FindChild("InactiveSelected/Background").GetComponent<SpriteRenderer>().sortingOrder = 0;
        StandardRules.transform.FindChild("InactiveSelected/Frame").GetComponent<SpriteRenderer>().sortingOrder = 1;
        StandardRules.transform.FindChild("InactiveSelected/Label").GetComponent<SpriteRenderer>().sortingOrder = 2;
        StandardRules.transform.FindChild("InactiveSelected/SelectionBackground").GetComponent<SpriteRenderer>().sortingOrder = 3;
        StandardRules.transform.FindChild("InactiveSelected/SelectionBackground/Check").GetComponent<SpriteRenderer>().sortingOrder = 4;

        // ConfirmPopUp
        var confirmpopup = __instance.transform.FindChild("ConfirmPopUp").gameObject;
        confirmpopup.transform.FindChild("Fill").GetComponent<SpriteRenderer>().sortingOrder = 20;
        confirmpopup.transform.FindChild("Background").GetComponent<SpriteRenderer>().sortingOrder = 20;
        confirmpopup.transform.FindChild("Background/TitleText_TMP").GetComponent<TextMeshPro>().sortingOrder = 21;
        confirmpopup.transform.FindChild("Background/DividerImage").GetComponent<SpriteRenderer>().sortingOrder = 21;
        confirmpopup.transform.FindChild("Background/Text_TMP").GetComponent<TextMeshPro>().sortingOrder = 21;
        confirmpopup.transform.FindChild("Background/BackButton/FontPlacer").GetComponent<SpriteRenderer>().sortingOrder = 21;
        confirmpopup.transform.FindChild("Background/BackButton/FontPlacer/Text_TMP").GetComponent<TextMeshPro>().sortingOrder = 21;
        confirmpopup.transform.FindChild("Background/BackButton/Highlight").GetComponent<SpriteRenderer>().sortingOrder = 21;
        confirmpopup.transform.FindChild("Background/BackButton/Inactive").GetComponent<SpriteRenderer>().sortingOrder = 21;
        confirmpopup.transform.FindChild("Background/BackButton/Selected").GetComponent<SpriteRenderer>().sortingOrder = 21;
        confirmpopup.transform.FindChild("Background/ContinueButton/FontPlacer").GetComponent<SpriteRenderer>().sortingOrder = 21;
        confirmpopup.transform.FindChild("Background/ContinueButton/FontPlacer/Text_TMP").GetComponent<TextMeshPro>().sortingOrder = 21;
        confirmpopup.transform.FindChild("Background/ContinueButton/Highlight").GetComponent<SpriteRenderer>().sortingOrder = 21;
        confirmpopup.transform.FindChild("Background/ContinueButton/Inactive").GetComponent<SpriteRenderer>().sortingOrder = 21;
        confirmpopup.transform.FindChild("Background/ContinueButton/Disabled").GetComponent<SpriteRenderer>().sortingOrder = 21;
        confirmpopup.transform.FindChild("Background/CloseButton/Inactive").GetComponent<SpriteRenderer>().sortingOrder = 21;
        confirmpopup.transform.FindChild("Background/CloseButton/Active").GetComponent<SpriteRenderer>().sortingOrder = 21;
        var transitionOpen = confirmpopup.GetComponent<TransitionOpen>();
        var continuePassiveButton = confirmpopup.transform.FindChild("Background/ContinueButton").GetComponent<PassiveButton>();
        continuePassiveButton.OnClick = new();
        continuePassiveButton.OnClick.AddListener((Action)(() =>
        {
            transitionOpen.Close();
        }));
        var backPassiveButton = confirmpopup.transform.FindChild("Background/BackButton").GetComponent<PassiveButton>();
        backPassiveButton.OnClick = new();
        backPassiveButton.OnClick.AddListener((Action)(() =>
        {
            transitionOpen.Close();
        }));
        var closePassiveButton = confirmpopup.transform.FindChild("Background/CloseButton").GetComponent<PassiveButton>();
        closePassiveButton.OnClick = new();
        closePassiveButton.OnClick.AddListener((Action)(() =>
        {
            transitionOpen.Close();
        }));
        confirmpopup.SetActive(true);
        var titletext_tmp = confirmpopup.transform.FindChild("Background/TitleText_TMP").GetComponent<TextMeshPro>();
        titletext_tmp.DestroyTranslator();
        titletext_tmp.text = "PresetConfirmTitleMod".GetString();
        var bodytext_tmp = confirmpopup.transform.FindChild("Background/Text_TMP").GetComponent<TextMeshPro>();
        bodytext_tmp.DestroyTranslator();
        bodytext_tmp.text = "PresetConfirmTextMod".GetString();
        var backtext_tmp = backPassiveButton.GetComponentInChildren<TextMeshPro>();
        backtext_tmp.DestroyTranslator();
        backtext_tmp.text = "PresetConfirmBackButtonMod".GetString();
        var continuetext_tmp = continuePassiveButton.GetComponentInChildren<TextMeshPro>();
        continuetext_tmp.DestroyTranslator();
        continuetext_tmp.text = "PresetConfirmContinueButtonMod".GetString();
        confirmpopup.SetActive(false);

        // ボタン作成
        var RoleReset = CreatePresetButton(GetString("RoleReset"), new Color32(255, 100, 255, byte.MaxValue), 0, () =>
        {
            confirmpopup.SetActive(true);

            continuePassiveButton.OnClick = new();
            continuePassiveButton.OnClick.AddListener((System.Action)(() =>
            {
                __instance.StartCoroutine(ApplyPresetCoroutine(__instance, () =>
                {
                    foreach (var roleopt in Options.CustomRoleSpawnChances)
                    {
                        if (roleopt.Value.GetValue() != 0)
                            roleopt.Value.SetValue(0, false, false);
                    }
                    foreach (var slotopt in OptionItem.AllOptions.Where(opt => opt.Name.Contains("SlotRole")))
                    {
                        if (slotopt is AssignOptionItem assignOption)
                        {
                            assignOption.SetRoleValue([]);
                        }
                    }
                }, "RoleResetted", transitionOpen).SafeWrap().WrapToIl2Cpp());
            }));
        });
        RoleReset.OnMouseOver.AddListener((Action)(() =>
        {
            __instance.PresetDescriptionText.text = "MouseOver.RoleReset".GetString();
        }));

        var SheriffAndMad = CreatePresetButton(GetString("SheriffAndMadPreset"), new Color32(255, 178, 40, byte.MaxValue), 1, () =>
        {
            confirmpopup.SetActive(true);

            continuePassiveButton.OnClick = new();
            continuePassiveButton.OnClick.AddListener((System.Action)(() =>
            {
                __instance.StartCoroutine(ApplyPresetCoroutine(__instance, () =>
                {
                    foreach (var roleopt in Options.CustomRoleSpawnChances)
                    {
                        bool IsShrima = roleopt.Key is CustomRoles.Sheriff or CustomRoles.MadSnitch or CustomRoles.EvilHacker or CustomRoles.EvilTracker;
                        roleopt.Value.SetValue(IsShrima ? 10 : 0, false, false);
                    }
                }, "RoleSetted", transitionOpen).SafeWrap().WrapToIl2Cpp());
            }));
        });

        SheriffAndMad.OnMouseOver.AddListener((Action)(() =>
        {
            __instance.PresetDescriptionText.text = "MouseOver.SheriffAndMad".GetString();
        }));

        var SetMenyRole = CreatePresetButton(GetString("SetMenyRole"), new Color32(255, 0, 40, byte.MaxValue), 2, () =>
        {
            confirmpopup.SetActive(true);

            continuePassiveButton.OnClick = new();
            continuePassiveButton.OnClick.AddListener((System.Action)(() =>
            {
                __instance.StartCoroutine(ApplyPresetCoroutine(__instance, () =>
                {
                    foreach (var roleopt in Options.CustomRoleSpawnChances)
                    {
                        bool IsShrima = roleopt.Key is CustomRoles.Jumper or CustomRoles.EvilSatellite or CustomRoles.MadGuardian or CustomRoles.SwitchSheriff or CustomRoles.PonkotuTeller or CustomRoles.Insider
                        or CustomRoles.Stolener or CustomRoles.Snowman or CustomRoles.Walker or CustomRoles.Jackal or CustomRoles.Jester;
                        if ((IsShrima ? 10 : 0) != roleopt.Value.GetValue()) roleopt.Value.SetValue(IsShrima ? 10 : 0, false, false);
                    }
                }, "RoleSetted", transitionOpen).SafeWrap().WrapToIl2Cpp());
            }));
        });

        SetMenyRole.OnMouseOver.AddListener((Action)(() =>
        {
            __instance.PresetDescriptionText.text = "MouseOver.SetMenyRole".GetString();
        }));

        var SetAllRole = CreatePresetButton($"<#aa84f0>{GetString("AllRole")}</color>", new Color32(69, 24, 153, byte.MaxValue), 3, () =>
        {
            confirmpopup.SetActive(true);

            continuePassiveButton.OnClick = new();
            continuePassiveButton.OnClick.AddListener((System.Action)(() =>
            {
                __instance.StartCoroutine(ApplyPresetCoroutine(__instance, () =>
                {
                    foreach (var option in Options.CustomRoleSpawnChances)
                    {
                        var role = option.Key;
                        if (role is CustomRoles.NotAssigned) continue;
                        if (Event.CheckRole(role) is false) continue;
                        if (role.IsImpostor() || role.IsCrewmate() || role.IsMadmate() || role.IsNeutral())
                        {
                            if (option.Value.GetValue() is not 10)
                                option.Value.SetValue(10, false, false);
                        }
                    }
                }, "RoleSetted", transitionOpen).SafeWrap().WrapToIl2Cpp());
            }));
        });

        SetAllRole.OnMouseOver.AddListener((Action)(() =>
        {
            __instance.PresetDescriptionText.text = "MouseOver.SetAllRole".GetString();
        }));

        var SetAllRoleAndAddon = CreatePresetButton($"<#aa84f0>{GetString("AllRoleAndSubRole")}</color>", new Color32(60, 60, 60, byte.MaxValue), 4, () =>
        {
            confirmpopup.SetActive(true);

            continuePassiveButton.OnClick = new();
            continuePassiveButton.OnClick.AddListener((System.Action)(() =>
            {
                __instance.StartCoroutine(ApplyPresetCoroutine(__instance, () =>
                {
                    foreach (var option in Options.CustomRoleSpawnChances)
                    {
                        var role = option.Key;
                        if (role is CustomRoles.NotAssigned) continue;
                        if (Event.CheckRole(role) is false) continue;
                        if (option.Value.GetValue() is not 10)
                            option.Value.SetValue(10, false, false);
                    }
                }, "RoleSetted", transitionOpen).SafeWrap().WrapToIl2Cpp());
            }));
        });

        SetAllRoleAndAddon.OnMouseOver.AddListener((Action)(() =>
        {
            __instance.PresetDescriptionText.text = "MouseOver.SetAllRoleAndAddon".GetString();
        }));

        var SetSuddenDeathMode = CreatePresetButton($"<#ffaf8a>{GetString("SetSuddenDeathMode")}</color>", new Color32(242, 125, 70, byte.MaxValue), 5, () =>
        {
            confirmpopup.SetActive(true);

            continuePassiveButton.OnClick = new();
            continuePassiveButton.OnClick.AddListener((System.Action)(() =>
            {
                __instance.StartCoroutine(ApplyPresetCoroutine(__instance, () =>
                {
                    foreach (var option in Options.CustomRoleSpawnChances.Where(option => option.Key is not CustomRoles.NotAssigned && Event.CheckRole(option.Key)))
                    {
                        int IsShrima = option.Key is CustomRoles.Jumper or CustomRoles.Evilgambler or CustomRoles.EvilHacker or CustomRoles.Mole or CustomRoles.QuickKiller or CustomRoles.Sniper
                        or CustomRoles.UltraStar or CustomRoles.Shyboy or CustomRoles.DoppelGanger or CustomRoles.Terrorist or CustomRoles.Vulture ? 10 : 0;
                        if (option.Value.GetValue() != IsShrima) option.Value.SetValue(IsShrima, false, false);
                    }
                }, "RoleSetted", transitionOpen).SafeWrap().WrapToIl2Cpp());
            }));
        });

        SetSuddenDeathMode.OnMouseOver.AddListener((Action)(() =>
        {
            __instance.PresetDescriptionText.text = "MouseOver.SetSuddenDeathMode".GetString();
        }));
    }

    private static PassiveButton CreatePresetButton(string text, Color32 color, int yNum, Action onClick)
    {
        var setPresetButton = GameObject.Instantiate(GameSettingMenu.Instance.GamePresetsButton, GameSettingMenu.Instance.PresetsTab.AlternateRulesText.transform.parent);
        if (setPresetButton)
        {
            setPresetButton.buttonText.text = text;
            setPresetButton.buttonText.DestroyTranslator();
            setPresetButton.inactiveSprites.GetComponent<SpriteRenderer>().color =
            setPresetButton.activeSprites.GetComponent<SpriteRenderer>().color =
            setPresetButton.selectedSprites.GetComponent<SpriteRenderer>().color = color;
            setPresetButton.transform.localPosition = new Vector3(5.561f, 1.7467f - (0.89803f * yNum), 0);
            setPresetButton.transform.localScale = new Vector3(1.25f, 1.25f, 0);
            setPresetButton.OnClick = new();
            setPresetButton.OnClick.AddListener(onClick);

            if (ControllerManager.Instance.CurrentUiState.MenuName == GameSettingMenu.Instance.PresetsTab.name)
                ControllerManager.Instance.CurrentUiState.SelectableUiElements.Add(setPresetButton);
            else
                GameSettingMenu.Instance.PresetsTab.ControllerSelectable.Add(setPresetButton);
        }
        return setPresetButton;
    }

    private static System.Collections.IEnumerator ApplyPresetCoroutine(GamePresetsTab __instance, Action presetLogic, string noticeKey, TransitionOpen transitionOpen)
    {
        now = true;
        presetLogic?.Invoke();
        now = false;
        yield return null;
        OptionItem.SyncAllOptions();
        yield return null;
        OptionSaver.Save();
        __instance.PresetDescriptionText.text = noticeKey.GetString();
        _ = new LateTask(() =>
        {
            if (!now && __instance != null && __instance.PresetDescriptionText != null)
                __instance.PresetDescriptionText.text = "";
        }, 2.5f);
        transitionOpen.Close();

        yield break;
    }
}