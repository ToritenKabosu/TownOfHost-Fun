using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TownOfHost.Modules;
using TownOfHost.Patches;

namespace TownOfHost.Attributes;

[AttributeUsage(AttributeTargets.Method)]
public abstract class InitializerAttribute<T> : Attribute
{
    /// <summary>全初期化メソッド</summary>
    private static MethodInfo[] allInitializers = null;
    private static LogHandler logger = Logger.Handler(nameof(InitializerAttribute<T>));

    public InitializerAttribute() : this(InitializePriority.Normal) { }
    public InitializerAttribute(InitializePriority priority)
    {
        this.priority = priority;
    }

    private readonly InitializePriority priority = InitializePriority.Normal;
    /// <summary>初期化時に呼び出されるメソッド</summary>
    private MethodInfo targetMethod;

    private static void FindInitializers()
    {
        var initializers = new HashSet<InitializerAttribute<T>>(32);

        // TownOfHost.dll内の全クラス内の
        var types = ModAssemblyInfo.AllTypes;
        foreach (var type in types)
        {
            // 全メソッドについて
            var methods = type.GetMethods();
            foreach (var method in methods)
            {
                // InitializerAttributeを取得
                var attribute = method.GetCustomAttribute<InitializerAttribute<T>>();
                if (attribute != null)
                {
                    // 取得できたら登録
                    attribute.targetMethod = method;
                    initializers.Add(attribute);
                }
            }
        }
        // 見つかった初期化メソッドをpriority順に並べ替えて配列に変換
        // 同一priorityの相対順はHashSetの反復順(プロセス毎に変わりうる)に依存しないよう、
        // 型の完全名とMetadataTokenで決定的に並べ替える
        allInitializers = initializers
            .OrderBy(initializer => initializer.priority)
            .ThenBy(initializer => initializer.targetMethod.DeclaringType.FullName, StringComparer.Ordinal)
            .ThenBy(initializer => initializer.targetMethod.MetadataToken)
            .Select(initializer => initializer.targetMethod).ToArray();
    }
    /// <summary>初期化メソッドの探索だけを先行して行う(実行はしない)</summary>
    public static void Prepare()
    {
        // 初回の初期化時に初期化メソッドを探す
        if (allInitializers == null)
        {
            FindInitializers();
        }
    }
    public static void InitializeAll(bool Log = false)
    {
        Prepare();
        var failed = new List<string>();
        foreach (var initializer in allInitializers)
        {
            if (/*Log && */initializer.Name is not "Load") logger.Info($"初期化: {initializer.DeclaringType.Name}.{initializer.Name}");
#if DEBUG
            else logger.Info($"初期化: {initializer.DeclaringType.Name}.{initializer.Name}");
#endif
            // 1つの初期化子の例外で後続の初期化やLoad自体が中断されないようにする
            try
            {
                initializer.Invoke(null, null);
            }
            catch (Exception ex)
            {
                logger.Error($"初期化に失敗: {initializer.DeclaringType.Name}.{initializer.Name}\n{ex}");
                failed.Add(initializer.DeclaringType.Name);
            }
        }
        if (0 < failed.Count)
            logger.Warn($"{failed.Count}個の初期化に失敗しました: {string.Join(", ", failed)}");
    }

    public static System.Collections.IEnumerator InitializeAllEnumerator(bool Log = false)
    {
        Prepare();

        var count = 0;
        var failed = new List<string>();
        foreach (var initializer in allInitializers)
        {
            if (/*Log && */initializer.Name is not "Load") logger.Info($"初期化: {initializer.DeclaringType.Name}.{initializer.Name}");
#if DEBUG
            else logger.Info($"初期化: {initializer.DeclaringType.Name}.{initializer.Name}");
#endif
            // 1つの初期化子の例外で後続の初期化が中断されないようにする
            try
            {
                initializer.Invoke(null, null);
            }
            catch (Exception ex)
            {
                logger.Error($"初期化に失敗: {initializer.DeclaringType.Name}.{initializer.Name}\n{ex}");
                failed.Add(initializer.DeclaringType.Name);
            }

            if (++count % 10 == 0) yield return null;
        }
        if (0 < failed.Count)
            logger.Warn($"{failed.Count}個の初期化に失敗しました: {string.Join(", ", failed)}");

        yield break;
    }

    public static System.Collections.IEnumerator InitializeAllForLoad(bool Log = false)
    {
        Prepare();

        var count = 0;
        var failed = new List<string>();
        foreach (var initializer in allInitializers)
        {
            if (/*Log && */initializer.Name is not "Load") logger.Info($"初期化: {initializer.DeclaringType.Name}.{initializer.Name}");
#if DEBUG
            else logger.Info($"初期化: {initializer.DeclaringType.Name}.{initializer.Name}");
#endif
            // 1つの初期化子の例外で後続の初期化(起動処理)やロード画面が中断されないようにする
            try
            {
                initializer.Invoke(null, null);
            }
            catch (Exception ex)
            {
                logger.Error($"初期化に失敗: {initializer.DeclaringType.Name}.{initializer.Name}\n{ex}");
                failed.Add(initializer.DeclaringType.Name);
            }

            GameLoadPatch.CurrentLoadingText = "ApplyingAttributes".GetGLString() + $"({++count}/{allInitializers.Length})";
            yield return null;
        }
        if (0 < failed.Count)
            logger.Warn($"{failed.Count}個の初期化に失敗しました: {string.Join(", ", failed)}");

        yield break;
    }
}

public enum InitializePriority
{
    /// <summary>一番最初に実行される</summary>
    VeryHigh,
    /// <summary>既定値より前に実行される</summary>
    High,
    /// <summary>既定値</summary>
    Normal,
    /// <summary>既定値より後に実行される</summary>
    Low,
    /// <summary>一番最後に実行される</summary>
    VeryLow,
}
