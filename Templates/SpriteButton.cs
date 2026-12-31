using System;
using System.Collections;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TownOfHost.Templates;

public class SpriteButton
{
    // SimpleButton空コードを持ってきて、少し改変したもの
    private SpriteButton() { }

    #region Create
    /// <summary>新しいボタンを作成する</summary>
    /// <param name="parent">親オブジェクト</param>
    /// <param name="name">オブジェクト名</param>
    /// <param name="normalSprite">通常時のボタン画像</param>
    /// <param name="hoverSprite">マウスホバー時のボタン画像</param>
    /// <param name="action">クリック時に発火するアクション</param>
    /// <param name="label">ボタンのラベル</param>
    /// <param name="isActive">初期状態でアクティブにするかどうか(デフォルトtrue)</param>
    public static SpriteButton Create(
        Transform parent,
        string name,
        Vector3 localPosition,
        Sprite normalSprite,
        Sprite hoverSprite,
        Action action,
        string label,
        bool isActive = true,
        PassiveButton @base = null)
    {
        if (baseButton == null) throw new InvalidOperationException("baseButtonが未設定");

        var button = new SpriteButton
        {
            Button = Object.Instantiate(@base == null ? baseButton : @base, parent)
        };
        button.Label = button.Button.transform.Find("FontPlacer/Text_TMP").GetComponent<TextMeshPro>();
        button.NormalSprite = button.Button.inactiveSprites.GetComponent<SpriteRenderer>();
        button.HoverSprite = button.Button.activeSprites.GetComponent<SpriteRenderer>();
        button.buttonCollider = button.Button.GetComponent<BoxCollider2D>();

        // ラベルをセンタリング
        var container = button.Label.transform.parent;
        var aspect = button.Label.GetComponent<AspectPosition>();
        if (aspect != null) aspect.enabled = false;
        container.SetLocalX(0f);
        container.SetLocalY(-0.2f);
        button.Label.transform.SetLocalX(0f);
        button.Label.transform.SetLocalY(-0.2f);
        button.Label.horizontalAlignment = HorizontalAlignmentOptions.Center;

        button.Button.name = name;
        button.Button.transform.localPosition = localPosition;
        button.NormalSprite.sprite = normalSprite;
        button.HoverSprite.sprite = hoverSprite;
        button.Button.OnClick.AddListener(action);
        button.Label.text = label;
        button.Button.gameObject.SetActive(isActive);

        return button;
    }

    /// <summary>新しいボタンを非同期で作成する<br/>通常より処理軽め<br/>所要フレーム: 1フレーム</summary>
    /// <param name="parent">親オブジェクト</param>
    /// <param name="name">オブジェクト名</param>
    /// <param name="normalSprite">通常時のボタン画像</param>
    /// <param name="hoverSprite">マウスホバー時のボタン画像</param>
    /// <param name="action">クリック時に発火するアクション</param>
    /// <param name="label">ボタンのラベル</param>
    /// <param name="callback">ボタン作成が終わった時の処理</param>
    /// <param name="isActive">初期状態でアクティブにするかどうか(デフォルトtrue)</param>
    public static IEnumerator Create(
        Transform parent,
        string name,
        Vector3 localPosition,
        Sprite normalSprite,
        Sprite hoverSprite,
        Action action,
        string label,
        Action<SpriteButton> callback,
        bool isActive = true,
        PassiveButton @base = null)
    {
        if (baseButton == null) throw new InvalidOperationException("baseButtonが未設定");

        var button = new SpriteButton
        {
            Button = Object.Instantiate(@base == null ? baseButton : @base, parent)
        };
        button.Label = button.Button.transform.Find("FontPlacer/Text_TMP").GetComponent<TextMeshPro>();
        button.NormalSprite = button.Button.inactiveSprites.GetComponent<SpriteRenderer>();
        button.HoverSprite = button.Button.activeSprites.GetComponent<SpriteRenderer>();
        button.buttonCollider = button.Button.GetComponent<BoxCollider2D>();
        button.Button.gameObject.SetActive(false);
        yield return null;

        // ラベルをセンタリング
        var container = button.Label.transform.parent;
        var aspect = button.Label.GetComponent<AspectPosition>();
        if (aspect != null) aspect.enabled = false;
        container.SetLocalX(0f);
        container.SetLocalY(-0.2f);
        button.Label.transform.SetLocalX(0f);
        button.Label.transform.SetLocalY(-0.2f);
        button.Label.horizontalAlignment = HorizontalAlignmentOptions.Center;

        button.Button.name = name;
        button.Button.transform.localPosition = localPosition;
        button.NormalSprite.sprite = normalSprite;
        button.HoverSprite.sprite = hoverSprite;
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
        set
        {
            _scale = value;
            NormalSprite.size = value;
            HoverSprite.size = value;
            buttonCollider.size = value;
        }
    }

    private float _fontSize;
    public float FontSize
    {
        get => _fontSize;
        set
        {
            _fontSize = value;
            Label.fontSize = value;
            Label.fontSizeMin = value;
            Label.fontSizeMax = value;
        }
    }

    private static PassiveButton baseButton;
    public static void CreateBase()
    {
        if (baseButton != null) return;
        // 複製
        baseButton = Object.Instantiate(SimpleButton.baseButton);
        // シーン切替時に破棄されないようにする
        Object.DontDestroyOnLoad(baseButton);
        baseButton.name = "TOH_SpriteButtonBase";
    }
    public static bool IsNullOrDestroyed(SpriteButton button) => button == null || button.Button == null;
}