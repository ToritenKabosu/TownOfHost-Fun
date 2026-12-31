using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace TownOfHost;

public static class ModAssemblyInfo
{
    private static readonly BepInEx.Logging.ManualLogSource logger
        = BepInEx.Logging.Logger.CreateLogSource(nameof(ModAssemblyInfo));
    public static readonly Assembly ModAssembly = Assembly.GetExecutingAssembly();
    public static readonly Type[] AllTypes = GetAllTypes(ModAssembly);
    public static readonly HashSet<string> ManifestResourceNames = new(
        ModAssembly.GetManifestResourceNames(),
        StringComparer.Ordinal);

    // 1つの型のロード失敗(依存DLLの差異など)で起動全体が止まらないよう、
    // ReflectionTypeLoadExceptionからロード可能な型のみを使用する
    private static Type[] GetAllTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            var types = ex.Types.Where(t => t != null).ToArray();
            logger.LogWarning($"{ex.LoaderExceptions.Length}個の型のロードに失敗しました。ロード可能な{types.Length}個の型のみを使用します。\n{ex}");
            return types;
        }
    }
}
