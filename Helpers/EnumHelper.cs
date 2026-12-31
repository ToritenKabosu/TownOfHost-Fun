using System;

namespace TownOfHost;

public static class EnumHelper
{
    /// <summary>
    /// enumのすべての値を取得します
    /// </summary>
    /// <typeparam name="T">取得したいenumの型</typeparam>
    /// <returns>Tのすべての値</returns>
    public static T[] GetAllValues<T>() where T : Enum => EnumCache<T>.Values;
    /// <summary>
    /// enumのすべての名前を取得します
    /// </summary>
    /// <typeparam name="T">取得したいenumの型</typeparam>
    /// <returns>Tのすべての値の名前</returns>
    public static string[] GetAllNames<T>() where T : Enum => EnumCache<T>.Names;

    private static class EnumCache<T> where T : Enum
    {
        public static readonly T[] Values = (T[])Enum.GetValues(typeof(T));
        public static readonly string[] Names = Enum.GetNames(typeof(T));
    }
}