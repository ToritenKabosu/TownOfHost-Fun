using System;
using System.Collections;
using System.Runtime.CompilerServices;

namespace TownOfHost.Modules.Extensions;
public static class CoroutineExtensions
{
    /// <summary>
    /// コルーチンを、例外発生時ログに出力し、コルーチンを終了するように ラップするメソッド。<br/>
    /// ただし、使用時は必ず<code>WrapToIl2Cpp()</code>の直前に配置すること。<br/>
    /// </summary>
    /// <param name="coroutine"></param>
    /// <returns></returns>
    public static IEnumerator SafeWrap(this IEnumerator coroutine,
        [CallerMemberName] string callerMember = "",
        [CallerFilePath] string callerFile = "",
        [CallerLineNumber] int callerLine = 0)
    {
        try
        {
            while (true)
            {
                object current;
                try
                {
                    if (!coroutine.MoveNext()) yield break;
                    current = coroutine.Current;
                }
                catch (Exception ex)
                {
                    Logger.Exception(ex, $"{callerMember}(SafeWrap)", lineNumber: callerLine, fileName: callerFile);
                    yield break;
                }

                yield return current;
            }
        }
        finally
        {
            if (coroutine is IDisposable dis)
            {
                try
                {
                    dis.Dispose();
                }
                catch (Exception ex)
                {
                    Logger.Exception(ex, $"{callerMember}(SafeWrap.Dispose)", lineNumber: callerLine, fileName: callerFile);
                }
            }
        }
    }
}
