using System;
using System.Collections;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TownOfHost.Templates;

public class SimpleButton
{
    private SimpleButton() { }

    #region Create
    /// <summary>新しいボタンを作成する</summary>
    /// <param name="parent">親オブジェクト</param>
    /// <param name="name">オブジェクト名</param>
    /// <param name="normalColor">通常時の背景色</param>
    /// <param name="hoverColor">マウスホバー時の背景色</param>
    /// <param name="action">クリック時に発火するアクション</param>
    /// <param name="label">ボタンのラベル</param>
    /// <param name="isActive">初期状態でアクティブにするかどうか(デフォルトtrue)</param>
    public static SimpleButton Create(
        Transform parent,
        string name,
        Vector3 localPosition,
        Color32 normalColor,
        Color32 hoverColor,
        Action action,
        string label,
        bool isActive = true)
    {
        if (baseButton == null) throw new InvalidOperationException("baseButtonが未設定");

        var button = new SimpleButton()
        {
            Button = Object.Instantiate(baseButton, parent)
        };
        button.Label = button.Button.transform.Find("FontPlacer/Text_TMP").GetComponent<TextMeshPro>();
        button.NormalSprite = button.Button.inactiveSprites.GetComponent<SpriteRenderer>();
        button.HoverSprite = button.Button.activeSprites.GetComponent<SpriteRenderer>();
        button.buttonCollider = button.Button.GetComponent<BoxCollider2D>();

        // ラベルをセンタリング
        var container = button.Label.transform.parent;
        Object.Destroy(button.Label.GetComponent<AspectPosition>());
        container.SetLocalX(0f);
        button.Label.transform.SetLocalX(0f);
        button.Label.horizontalAlignment = HorizontalAlignmentOptions.Center;

        button.Button.name = name;
        button.Button.transform.localPosition = localPosition;
        button.NormalSprite.color = normalColor;
        button.HoverSprite.color = hoverColor;
        button.Button.OnClick.AddListener(action);
        button.Label.text = label;
        button.Button.gameObject.SetActive(isActive);

        return button;
    }
    /// <summary>新しいボタンを非同期で作成する<br/>通常より処理軽め<br/>所要フレーム: 1フレーム</summary>
    /// <param name="parent">親オブジェクト</param>
    /// <param name="name">オブジェクト名</param>
    /// <param name="normalColor">通常時の背景色</param>
    /// <param name="hoverColor">マウスホバー時の背景色</param>
    /// <param name="action">クリック時に発火するアクション</param>
    /// <param name="label">ボタンのラベル</param>
    /// <param name="callback">ボタン作成が終わった時の処理</param>
    /// <param name="isActive">初期状態でアクティブにするかどうか(デフォルトtrue)</param>
    public static IEnumerator Create(
        Transform parent,
        string name,
        Vector3 localPosition,
        Color32 normalColor,
        Color32 hoverColor,
        Action action,
        string label,
        Action<SimpleButton> callback,
        bool isActive = true)
    {
        if (baseButton == null) throw new InvalidOperationException("baseButtonが未設定");

        var button = new SimpleButton()
        {
            Button = Object.Instantiate(baseButton, parent)
        };

        button.Label = button.Button.transform.Find("FontPlacer/Text_TMP").GetComponent<TextMeshPro>();
        button.NormalSprite = button.Button.inactiveSprites.GetComponent<SpriteRenderer>();
        button.HoverSprite = button.Button.activeSprites.GetComponent<SpriteRenderer>();
        button.buttonCollider = button.Button.GetComponent<BoxCollider2D>();
        yield return null;

        // ラベルをセンタリング
        var container = button.Label.transform.parent;
        Object.Destroy(button.Label.GetComponent<AspectPosition>());
        container.SetLocalX(0f);
        button.Label.transform.SetLocalX(0f);
        button.Label.horizontalAlignment = HorizontalAlignmentOptions.Center;

        button.Button.name = name;
        button.Button.transform.localPosition = localPosition;
        button.NormalSprite.color = normalColor;
        button.HoverSprite.color = hoverColor;
        button.Button.OnClick.AddListener(action);
        button.Label.text = label;
        button.Button.gameObject.SetActive(isActive);

        callback.Invoke(button);

        yield break;
    }
    #endregion
    public PassiveButton Button { get; private set; }
    public TextMeshPro Label { get; private set; }
    public SpriteRenderer NormalSprite { get; private set; }
    public SpriteRenderer HoverSprite { get; private set; }
    private BoxCollider2D buttonCollider;

    private Vector2 _scale;
    public Vector2 Scale
    {
        get => _scale;
        set => _scale = NormalSprite.size = HoverSprite.size = buttonCollider.size = value;
    }

    private float _fontSize;
    public float FontSize
    {
        get => _fontSize;
        set => _fontSize = Label.fontSize = Label.fontSizeMin = Label.fontSizeMax = value;
    }


    public static PassiveButton baseButton { get; private set; }
    public static void SetBase(PassiveButton passiveButton)
    {
        if (baseButton != null || passiveButton == null)
        {
            return;
        }
        // 複製
        baseButton = Object.Instantiate(passiveButton);
        var label = baseButton.transform.Find("FontPlacer/Text_TMP").GetComponent<TextMeshPro>();
        baseButton.gameObject.SetActive(false);
        // シーン切替時に破棄されないようにする
        Object.DontDestroyOnLoad(baseButton);
        baseButton.name = "TOH_SimpleButtonBase";
        // 不要なコンポーネントを無効化
        Object.Destroy(baseButton.GetComponent<AspectPosition>());
        label.DestroyTranslator();
        label.fontSize = label.fontSizeMax = label.fontSizeMin = 3.5f;
        label.enableWordWrapping = false;
        label.text = "TOH SIMPLE BUTTON BASE";
        // 当たり判定がズレてるのを直す
        var buttonCollider = baseButton.GetComponent<BoxCollider2D>();
        buttonCollider.offset = new(0f, 0f);
        baseButton.OnClick = new();
    }
    public static bool IsNullOrDestroyed(SimpleButton button) => button == null || button.Button == null;
}
