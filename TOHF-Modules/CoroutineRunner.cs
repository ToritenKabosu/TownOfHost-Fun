using System;
using UnityEngine;

namespace TownOfHost.Modules;

public class CoroutineRunner : MonoBehaviour
{
    public CoroutineRunner(IntPtr ptr) : base(ptr) { }

    private static CoroutineRunner _instance;
    public static CoroutineRunner Instance
    {
        get
        {
            if (_instance == null)
            {
                var obj = new GameObject("TOHF_CoroutineRunner");
                UnityEngine.Object.DontDestroyOnLoad(obj);
                _instance = obj.AddComponent<CoroutineRunner>();
            }
            return _instance;
        }
    }
}