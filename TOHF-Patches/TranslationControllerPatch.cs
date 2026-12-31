using System.Reflection;
using HarmonyLib;
using TownOfHost;

[HarmonyPatch]
class TranslationControllerGetStringPatch
{
    static MethodBase TargetMethod()
    {
        return AccessTools.FirstMethod(typeof(TranslationController), m =>
        {
            if (m.Name != "GetString") return false;
            var p = m.GetParameters();
            return p.Length == 3 && p[0].ParameterType == typeof(string) && p[1].ParameterType == typeof(string);
        });
    }

    [HarmonyPrefix]
    static bool Prefix(TranslationController __instance, string id, string defaultStr, object[] parts, ref string __result)
    {
        // Overwriteキーが存在するかチェック
        string overwriteId = $"{id}Overwrite";
        if (!Translator.IsRegistered(overwriteId)) return true;

        string customTranslate = Translator.GetString(overwriteId);

        // 未登録ならバニラの処理を通す
        if (string.IsNullOrEmpty(customTranslate) || customTranslate.StartsWith("*") || customTranslate.StartsWith("<INVALID"))
            return true;

        // partsがある場合のみFormat適用（null/empty対策）
        if (parts != null && parts.Length > 0)
        {
            try
            {
                __result = string.Format(customTranslate, parts);
            }
            catch
            {
                __result = customTranslate;
            }
        }
        else
        {
            __result = customTranslate;
        }

        return false; // 本体処理をスキップ
    }
}