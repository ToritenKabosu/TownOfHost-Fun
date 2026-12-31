using System.Collections.Concurrent;
using UnityEngine;

namespace TownOfHost;

public static class SharedVector
{
    // 置き換えに当たらないように単純化はしない
    /// <summary>Vector2(999f, 999f)</summary>
    public static readonly Vector2 offMap = new(999f, 999f);
    /// <summary>Vector3(999f, 999f, 0f)</summary>
    public static readonly Vector3 offMap3 = new(999f, 999f, 0f);
    /// <summary>Vector2(9999f, 9999f)</summary>
    public static readonly Vector2 offMap_ = new(9999f, 9999f);
    /// <summary>Vector3(9999f, 9999f, 0f)</summary>
    public static readonly Vector3 offMap3_ = new(9999f, 9999f, 0f);
    /// <summary>Vector2(7.76f, 8.56f) Airshipの昇降機の座標</summary>
    public static readonly Vector2 airshipLiftPosition = new(7.76f, 8.56f);
    /// <summary>Vector2(0f, 0.1f) ベント脱出時の位置補正</summary>
    public static readonly Vector2 ventExitOffset = new(0f, 0.1f);
}
