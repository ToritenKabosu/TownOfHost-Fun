using System;
using System.Collections;
using Newtonsoft.Json.Linq;
using UnityEngine.Networking;

namespace TownOfHost.Modules;

public static class JsonLoader
{
    public static IEnumerator LoadJsonFromGitHubRawFile(string rawFileUrl, Action<JObject> callback, Action<string> onError = null, int timeoutSeconds = 0)
    {
        var request = UnityWebRequest.Get(rawFileUrl);
        if (timeoutSeconds > 0)
        {
            request.timeout = timeoutSeconds;
        }
        yield return request.SendWebRequest();
        if (request.isNetworkError || request.isHttpError)
        {
            Logger.Info($"{rawFileUrl} Fetch Failed:" + request.responseCode.ToString(), "LoadJsonFromGitHubRawFile");
            if (onError != null) onError.Invoke(request.error);
            yield break;
        }
        try
        {
            var json = JObject.Parse(request.downloadHandler.text);
            callback.Invoke(json);
        }
        catch (Exception ex)
        {
            Logger.Warn($"{rawFileUrl} Parse Failed: {ex.Message}", "LoadJsonFromGitHubRawFile");
            onError?.Invoke(ex.Message);
        }
    }
}
