
using System.Collections;
using System.Linq;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using TMPro;
using TownOfHost.Modules.ClientOptions;
using TownOfHost.Modules.Extensions;
using TownOfHost.Templates;
using UnityEngine;

namespace TownOfHost;

class ToolTip
{
    public static SimpleButton button = null;
    public static SimpleButton button2 = null;
    public static SimpleButton buttonC = null;
    public static MonoBehaviour obj;
    public static MonoBehaviour obj2;
    public static MonoBehaviour objC;
    public static Coroutine coTimer;
    public static Coroutine coTimer2;
    public static Coroutine coTimerC;
    public static Sprite Sprite;

    public static GameObject PanelSprite;

    public static void Setup()
    {
        if (button?.Button?.IsDestroyedOrNull() == false) return;
        if (PanelSprite == null || PanelSprite.IsDestroyedOrNull())
        {
            PanelSprite = GameObject.Find("Main Camera/PlayerOptionsMenu(Clone)/PanelSprite");
        }
        button = SimpleButton.Create(PanelSprite.transform, "ToolTip", Vector3.zero, new(0, 0, 0, 200), Color.black, () => { }, string.Empty, true);

        button.Button.gameObject.layer = LayerMask.NameToLayer("UI");
        button.NormalSprite.gameObject.layer = LayerMask.NameToLayer("UI");

        button.Button.ClickSound = null;
        button.Button.transform.localScale = new Vector3(0.8f, 0.8f, 1);
        button.Label.alignment = TMPro.TextAlignmentOptions.Left;
        if (Sprite == null)
        {
            var originalSprite = button.NormalSprite.sprite;
            Sprite = Sprite.Create(originalSprite.texture, originalSprite.rect, new Vector2(0, 1), originalSprite.pixelsPerUnit, 0, SpriteMeshType.Tight, originalSprite.border);
        }
        button.NormalSprite.sprite = Sprite;
        GameObject.Destroy(button.HoverSprite.gameObject);

        foreach (var collider in button.Button.Colliders)
            GameObject.Destroy(collider);
        GameObject.DontDestroyOnLoad(button.Button);
        button.Button.gameObject.SetActive(false);
    }
    public static void Setup2()
    {
        if (button2?.Button?.IsDestroyedOrNull() == false) return;
        button2 = SimpleButton.Create(ClientActionItem.CustomBackground.transform, "ToolTip2", Vector3.zero, new(0, 0, 0, 200), Color.black, () => { }, string.Empty, true);

        button2.Button.gameObject.layer = LayerMask.NameToLayer("UI");
        button2.NormalSprite.gameObject.layer = LayerMask.NameToLayer("UI");

        button2.Button.ClickSound = null;
        button2.Button.transform.localScale = new Vector3(0.5f, 0.5f, 1);
        button2.Label.alignment = TMPro.TextAlignmentOptions.Left;
        button2.NormalSprite.sprite = button2.HoverSprite.sprite;
        GameObject.Destroy(button2.HoverSprite.gameObject);

        foreach (var collider in button2.Button.Colliders)
            GameObject.Destroy(collider);
        GameObject.DontDestroyOnLoad(button2.Button);
        button2.Button.gameObject.SetActive(false);
    }
    public static void SetupC(Transform parent)
    {
        if (buttonC?.Button?.IsDestroyedOrNull() == false) return;
        buttonC = SimpleButton.Create(parent, "ToolTipC", Vector3.zero, new(0, 0, 0, 200), Color.black, () => { }, string.Empty, true);

        buttonC.Button.gameObject.layer = LayerMask.NameToLayer("UI");
        buttonC.NormalSprite.gameObject.layer = LayerMask.NameToLayer("UI");

        buttonC.Button.ClickSound = null;
        buttonC.Button.transform.localScale = new Vector3(0.5f, 0.5f, 1);
        buttonC.Label.alignment = TMPro.TextAlignmentOptions.Left;
        buttonC.NormalSprite.sprite = buttonC.HoverSprite.sprite;
        GameObject.Destroy(buttonC.HoverSprite.gameObject);

        foreach (var collider in buttonC.Button.Colliders)
            GameObject.Destroy(collider);
        GameObject.DontDestroyOnLoad(buttonC.Button);
        buttonC.Button.gameObject.SetActive(false);
    }

    /// <summary>
    /// ツールチップを表示します
    /// </summary>
    /// <param name="mono">ツールチップを呼び出したオブジェクト</param>
    /// <param name="text">表示させたいテキスト</param>
    /// <param name="pos">表示させたい場所 / nullでマウスの場所をベースに<c>mono</c>の少し下に召喚されます </param>
    public static void Show(MonoBehaviour mono, string text, Vector3? pos, float delay = -1)
    {
        Setup();
        Hide();

        obj = mono;
        coTimer = obj.StartCoroutine(CoShow(text, pos, delay).SafeWrap().WrapToIl2Cpp());
    }
    public static void Show2(MonoBehaviour mono, string text, Vector3? pos, float delay = -1)
    {
        Setup2();
        Hide2();
        obj2 = mono;
        coTimer2 = obj2.StartCoroutine(CoShow2(text, pos, delay).SafeWrap().WrapToIl2Cpp());
    }
    public static void CustomShow(MonoBehaviour mono, string text, Vector3? pos, Transform parent, Vector2? pivot = null, float delay = -1)
    {
        SetupC(parent);
        HideC();
        objC = mono;
        coTimerC = objC.StartCoroutine(CoShowC(text, pos, delay, pivot).SafeWrap().WrapToIl2Cpp());
    }

    private static IEnumerator CoShow(string text, Vector3? pos, float delay)
    {
        if (delay > 0) yield return new WaitForSeconds(delay);

        if (GameStates.IsNotJoined is false && DestroyableSingleton<HudManager>.Instance?.TaskPanel?.taskText?.font is not null)
        {
            button.Label.font = DestroyableSingleton<HudManager>.Instance.TaskPanel.taskText.font;
        }
        button.Label.text = text;
        button.Label.alignment = TMPro.TextAlignmentOptions.TopLeft;
        button.Label.ForceMeshUpdate(true);

        var objpos = obj.transform.position;
        var textBounds = GetRenderedValuesEx(button.Label, true);

        pos ??= GetMoucePos(new Vector3(0, -(textBounds.y / (text.Count(s => s == '\n') + 1)), obj.transform.position.z - 5f));
        button.Button.transform.position = pos.Value;
        button.NormalSprite.size = textBounds + new Vector2(0.1f, 0.1f);
        button.NormalSprite.transform.localPosition = new Vector3(-0.8f, 0.3f, -305f);
        button.Label.rectTransform.pivot = new Vector2(0.58f, 0.5f);
        button.Label.rectTransform.localPosition = new(0f, 0f, -306f);
        button.Button.gameObject.SetActive(true);
        button.Button.StartCoroutine(CoCheckObject().SafeWrap().WrapToIl2Cpp());
        coTimer = null;
    }
    private static IEnumerator CoShow2(string text, Vector3? pos, float delay)
    {
        if (delay > 0) yield return new WaitForSeconds(delay);

        button2.Label.text = text;
        button2.Label.ForceMeshUpdate(true);
        var textBounds = GetRenderedValuesEx(button2.Label, true);

        pos ??= GetMoucePos(new Vector3(0, -(textBounds.y / 2), obj2.transform.position.z - 5f));
        button2.Button.transform.position = pos.Value;
        button2.NormalSprite.size = textBounds + new Vector2(0.1f, 0.1f);
        button2.Label.rectTransform.pivot = new((textBounds.x - 1.1f) / 2, 0.5f);

        button2.Button.gameObject.SetActive(true);
        button2.Button.StartCoroutine(CoCheckObject2().SafeWrap().WrapToIl2Cpp());
        coTimer2 = null;
    }
    private static IEnumerator CoShowC(string text, Vector3? pos, float delay, Vector2? pivot)
    {
        if (delay > 0) yield return new WaitForSeconds(delay);

        buttonC.Label.text = text;
        buttonC.Label.ForceMeshUpdate(true);
        var textBounds = GetRenderedValuesEx(buttonC.Label, true);

        pos ??= GetMoucePos(new Vector3(0, -(textBounds.y / 2), objC.transform.position.z - 5f));
        buttonC.Button.transform.position = pos.Value;
        buttonC.NormalSprite.size = textBounds + new Vector2(0.1f, 0.1f);
        buttonC.Label.rectTransform.pivot = pivot ?? new((textBounds.x - 1.1f) / 2, 0.5f);

        buttonC.Button.gameObject.SetActive(true);
        buttonC.Button.StartCoroutine(CoCheckObject2().SafeWrap().WrapToIl2Cpp());
        coTimerC = null;
    }

    private static Vector2 GetRenderedValuesEx(TextMeshPro tmp, bool onlyVisibleCharacters)
    {
        var values = tmp.GetRenderedValues(onlyVisibleCharacters);
        var japaneseCommaPeriodCount = tmp.text.Count(c => c is '。' or '、');
        values = new(values.x - (0.35f * japaneseCommaPeriodCount), values.y);
        return values;
    }

    private static IEnumerator CoCheckObject()
    {
        while (true)
        {
            if (obj.IsDestroyedOrNull() || !obj.gameObject.activeInHierarchy)
            {
                coTimer = null;
                Hide();
                yield break;
            }
            yield return null;
        }
    }
    private static IEnumerator CoCheckObject2()
    {
        while (true)
        {
            if (obj2.IsDestroyedOrNull() || !obj2.gameObject.activeInHierarchy)
            {
                coTimer2 = null;
                Hide();
                yield break;
            }
            yield return null;
        }
    }

    /// <summary>Showを呼び出した後は必ず呼ぶように / monoが非表示orDestorydになった場合はダイジョブ</summary>
    public static void Hide()
    {
        button?.Button?.StopAllCoroutines();
        button?.Button?.gameObject?.SetActive(false);

        if (coTimer != null) obj?.StopCoroutine(coTimer);
        coTimer = null;
        button?.Button?.gameObject?.SetActive(false); //念のため
    }
    public static void Hide2()
    {
        button2?.Button?.StopAllCoroutines();
        button2?.Button?.gameObject?.SetActive(false);

        if (coTimer2 != null) obj2?.StopCoroutine(coTimer2);
        coTimer2 = null;
        button2?.Button?.gameObject?.SetActive(false); //念のため
    }
    public static void HideC()
    {
        buttonC?.Button?.StopAllCoroutines();
        buttonC?.Button?.gameObject?.SetActive(false);

        if (coTimerC != null) objC?.StopCoroutine(coTimerC);
        coTimerC = null;
        buttonC?.Button?.gameObject?.SetActive(false); //念のため
    }

    public static Vector3 GetMoucePos(Vector3 offset = default)
    {
        Vector3 mousePos = Input.mousePosition;
        var pos = Camera.main.ScreenToWorldPoint(mousePos);
        pos.z = 0;
        pos += offset;
        return pos;
    }
}