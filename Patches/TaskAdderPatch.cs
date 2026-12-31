using System.Linq;
using AmongUs.GameOptions;
using HarmonyLib;
using TownOfHost.Roles.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TownOfHost
{
    [HarmonyPatch(typeof(TaskAdderGame), nameof(TaskAdderGame.ShowFolder))]
    class ShowFolderPatch
    {
        private static TaskFolder CustomRolesFolder;

        private static TaskFolder CustomImpostorFolder;
        private static TaskFolder CustomMadmateFolder;
        private static TaskFolder CustomCrewmateFolder;
        private static TaskFolder CustomNeutralFolder;
        private static TaskFolder CustomAddOnFolder;
        public static void Prefix(TaskAdderGame __instance, [HarmonyArgument(0)] TaskFolder taskFolder)
        {
            if (__instance.Root == taskFolder && CustomRolesFolder == null)
            {
                CustomRolesFolder = CreateFolder("Mod", Main.ModColor);

                // SubFolder作成
                CustomImpostorFolder = CreateFolder2("Impostor", ModColors.ImpostorRed, CustomRolesFolder);
                CustomMadmateFolder = CreateFolder2("Madmate", ModColors.MadMateOrenge, CustomImpostorFolder);
                CustomCrewmateFolder = CreateFolder2("Crewmate", ModColors.CrewMateBlue, CustomRolesFolder);
                CustomNeutralFolder = CreateFolder2("Neutral", ModColors.NeutralGray, CustomRolesFolder);
                CustomAddOnFolder = CreateFolder2("AddOn", ModColors.AddonsColor, CustomRolesFolder);
            }
            TaskFolder CreateFolder(string name, string colorcode, TaskFolder parent = null) => CreateFolder2(name, StringHelper.CodeColor(colorcode), parent);
            TaskFolder CreateFolder2(string name, Color color, TaskFolder parent = null)
            {
                TaskFolder folder = Object.Instantiate(
                    __instance.RootFolderPrefab,
                    __instance.transform
                );
                folder.gameObject.SetActive(false);
                folder.FolderName = name;
                folder.GetComponent<SpriteRenderer>().color = color;
                folder.buttonRolloverHandler.OverColor = new Color(color.r * 1.2f, color.g * 1.2f, color.b * 1.2f);
                folder.buttonRolloverHandler.OutColor = color;
                if (parent == null) __instance.Root.SubFolders.Add(folder);
                else parent.SubFolders.Add(folder);
                return folder;
            }
        }
        public static void Postfix(TaskAdderGame __instance, [HarmonyArgument(0)] TaskFolder taskFolder)
        {
            Logger.Info("Opened " + taskFolder.FolderName, "TaskFolder");
            float xCursor = 0f;
            float yCursor = 0f;
            float maxHeight = 0f;
            if (CustomRolesFolder != null && CustomRolesFolder.FolderName == taskFolder.FolderName)
            {
                var crewBehaviour = DestroyableSingleton<RoleManager>.Instance.AllRoles.ToArray().Where(role => role.Role == RoleTypes.Crewmate).FirstOrDefault();
                foreach (var cRole in CustomRolesHelper.AllRoles)
                {
                    /*if(cRole == CustomRoles.Crewmate ||
                    cRole == CustomRoles.Impostor ||
                    cRole == CustomRoles.Scientist ||
                    cRole == CustomRoles.Engineer ||
                    cRole == CustomRoles.GuardianAngel ||
                    cRole == CustomRoles.Shapeshifter
                    ) continue;*/

                    TaskAddButton button = Object.Instantiate(__instance.RoleButton);
                    button.Text.text = UtilsRoleText.GetRoleName(cRole);
                    switch (cRole.GetCustomRoleTypes())
                    {
                        case CustomRoleTypes.Impostor:
                            __instance.AddFileAsChild(CustomImpostorFolder, button, ref xCursor, ref yCursor, ref maxHeight);
                            break;

                        case CustomRoleTypes.Madmate:
                            __instance.AddFileAsChild(CustomMadmateFolder, button, ref xCursor, ref yCursor, ref maxHeight);
                            break;

                        case CustomRoleTypes.Crewmate:
                            __instance.AddFileAsChild(CustomCrewmateFolder, button, ref xCursor, ref yCursor, ref maxHeight);
                            break;

                        case CustomRoleTypes.Neutral:
                            __instance.AddFileAsChild(CustomNeutralFolder, button, ref xCursor, ref yCursor, ref maxHeight);
                            break;

                        default:
                            if (cRole.IsAddOn())
                                __instance.AddFileAsChild(CustomAddOnFolder, button, ref xCursor, ref yCursor, ref maxHeight);
                            else button.transform.localPosition = SharedVector.offMap;
                            break;
                    }
                    var roleBehaviour = new RoleBehaviour
                    {
                        Role = (RoleTypes)cRole + 1000
                    };
                    button.Role = roleBehaviour;

                    Color IconColor = Color.white;
                    var roleColor = UtilsRoleText.GetRoleColor(cRole);

                    button.FileImage.color = roleColor;
                    button.RolloverHandler.OutColor = roleColor;
                    button.RolloverHandler.OverColor = new Color(roleColor.r * 0.5f, roleColor.g * 0.5f, roleColor.b * 0.5f);
                }
            }
        }
    }

    [HarmonyPatch(typeof(TaskAddButton), nameof(TaskAddButton.Update))]
    class TaskAddButtonUpdatePatch
    {
        public static bool Prefix(TaskAddButton __instance)
        {
            try
            {
                if ((int)__instance.Role.Role >= 1000)
                {
                    var PlayerCustomRole = PlayerControl.LocalPlayer.GetCustomRole();
                    CustomRoles FileCustomRole = (CustomRoles)__instance.Role.Role - 1000;
                    ((Renderer)__instance.Overlay).enabled = PlayerCustomRole == FileCustomRole;
                }
            }
            catch (System.Exception ex)
            {
                Logger.Exception(ex, "TaskAddButtonUpdatePatch");
            }
            return true;
        }
    }
    [HarmonyPatch(typeof(TaskAddButton), nameof(TaskAddButton.AddTask))]
    class AddTaskButtonPatch
    {
        public static bool Prefix(TaskAddButton __instance)
        {
            try
            {
                if ((int)__instance.Role.Role >= 1000)
                {
                    CustomRoles FileCustomRole = (CustomRoles)__instance.Role.Role - 1000;
                    PlayerControl.LocalPlayer.RpcSetCustomRole(FileCustomRole);
                    PlayerControl.LocalPlayer.RpcSetRole(FileCustomRole.GetRoleTypes());
                    return false;
                }
            }
            catch (System.Exception ex)
            {
                Logger.Exception(ex, "AddTaskButtonPatch");
            }
            return true;
        }
    }
}