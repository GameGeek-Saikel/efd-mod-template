using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Duckov.Modding;
using EfdModTemplate.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace EfdModTemplate.Dependencies;

/// <summary>
///     缺失依赖时显示的全屏提示界面。
/// </summary>
/// <remarks>
///     界面沿用游戏原版 Mods 页面的样式：半透明黑底、左上角圆形返回按钮、居中大号标题与深色圆角面板。
///     必选与可选依赖各占一个面板，列表使用原版的圆角遮罩和上下描边淡出效果。
///     卡片沿用原版青色圆角卡片、预览图、白色文字和底部提示条的排版。
///     未启用的依赖点击后直接启用；未安装的依赖点击后通过 Steam API 打开创意工坊页面。
///     没有创意工坊 ID 的依赖用系统默认浏览器打开声明中的模组网页。
///     标题、描述和预览图从 Steam UGC 查询获取，查询失败时回退到声明里的名称和已安装模组的信息。
///     必选依赖全部启用后重新启用所属模组；未满足时关闭窗口会保持所属模组停用。
/// </remarks>
internal sealed class DependencyWindow : MonoBehaviour
{
    private const float ReferenceWidth = 1920f;
    private const float ReferenceHeight = 1080f;
    private const float CanvasScanInterval = 0.2f;

    // 面板区域与内部排版，参考 1920×1080 下原版 Mods 页面的尺寸和边距。
    private const float TitleTop = 42f;
    private const float TitleHeight = 74f;
    private const float SummaryTop = 114f;
    private const float SummaryHeight = 40f;
    private const float PanelTop = 190f;
    private const float PanelBottom = 109f;
    private const float PanelWidthDouble = 780f;
    private const float PanelWidthSingle = 900f;
    private const float PanelGap = 40f;
    private const float PanelPaddingLeft = 28f;
    private const float PanelPaddingRight = 22f;
    private const float PanelHeaderTop = 18f;
    private const float PanelHeaderHeight = 72f;
    private const float PanelListTop = 100f;
    private const float PanelListBottom = 22f;
    private const float EntryHeight = 144f;
    private const float EntrySpacing = 24f;
    private const float EntryPadding = 16f;
    private const float PreviewSize = 128f;
    private const float PreviewInset = 6f;
    private const float StatusBadgeWidth = 168f;
    private const float StatusBadgeHeight = 33f;
    private const float HintHeight = 72.4f;
    private const float HintGap = 18f;
    private const float BackButtonSize = 90f;

    private const float BackButtonLeft = 118f;

    // 按钮圆心对齐标题与摘要组成的头部区域中心。
    private const float BackButtonTop = (TitleTop + SummaryTop + SummaryHeight) * 0.5f - BackButtonSize * 0.5f;

    // 原版 ScrollViewBorderFrame 的上下圆角描边与淡入参数。
    private const float ScrollFrameHeight = 46.5f;
    private const float ScrollFrameMaxAlpha = 0.75f;
    private const float ScrollFrameExtendThreshold = 100f;
    private const float ScrollFrameExtendOffset = -16f;

    // 颜色取自游戏原版 Mods 页面。
    private static readonly Color BackdropColor = new(0f, 0f, 0f, 0.5f);
    private static readonly Color PanelColor = new(0f, 0f, 0f, 0.5f);
    private static readonly Color CardColor = new(0.380f, 0.792f, 0.976f, 1f);
    private static readonly Color CardTextColor = new(1f, 1f, 1f, 1f);
    private static readonly Color CardSecondaryColor = new(1f, 1f, 1f, 0.86f);
    private static readonly Color CardDescriptionColor = new(1f, 1f, 1f, 0.95f);
    private static readonly Color CardShadowColor = new(0f, 0f, 0f, 0.32f);
    private static readonly Color HeaderTextColor = new(0.9725f, 0.9490f, 0.9176f, 1f);
    private static readonly Color HeaderHintColor = new(0.9725f, 0.9490f, 0.9176f, 0.65f);
    private static readonly Color BackButtonColor = new(0.133f, 0.627f, 0.765f, 1f);
    private static readonly Color PreviewColor = new(0.016f, 0.082f, 0.157f, 1f);
    private static readonly Color LoadedColor = new(0.478f, 0.896f, 0.561f, 1f);
    private static readonly Color DisabledColor = new(1f, 0.78f, 0.34f, 1f);
    private static readonly Color MissingColor = new(0.9725f, 0.3333f, 0.4f, 1f);
    private static readonly Color DarkTextColor = new(0.02f, 0.09f, 0.165f, 1f);
    private static readonly Color RequiredAccentColor = new(0.9725f, 0.3333f, 0.4f, 1f);
    private static readonly Color OptionalAccentColor = new(0.380f, 0.792f, 0.976f, 1f);

    private static DependencyWindow _instance;

    private readonly Dictionary<DependencyState, CardView> _cards = [];
    private readonly List<Sprite> _generatedSprites = [];
    private readonly List<Texture2D> _generatedTextures = [];
    private readonly List<Canvas> _hiddenCanvases = [];
    private Sprite _arrowSprite;
    private Sprite _badgeSprite;
    private Sprite _barSprite;
    private Sprite _circleSprite;
    private Sprite _downFrameSprite;
    private TMP_FontAsset _font;
    private ModInfo? _owner;
    private Sprite _previewFrameSprite;
    private Sprite _previewInnerSprite;
    private Sprite _roundedSprite;
    private IReadOnlyList<DependencyState> _states;
    private TextMeshProUGUI _summary;
    private Sprite _upFrameSprite;

    private void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
        }

        ModManager.OnScan -= OnModsScanned;
        StopAllCoroutines();
        foreach (Canvas canvas in _hiddenCanvases)
        {
            if (canvas != null)
            {
                canvas.enabled = true;
            }
        }

        _hiddenCanvases.Clear();
        foreach (Sprite sprite in _generatedSprites)
        {
            if (sprite != null)
            {
                Destroy(sprite);
            }
        }

        foreach (Texture2D texture in _generatedTextures)
        {
            if (texture != null)
            {
                Destroy(texture);
            }
        }

        _generatedSprites.Clear();
        _generatedTextures.Clear();
    }

    /// <summary>
    ///     创建并显示依赖窗口；已有窗口时忽略重复调用。
    /// </summary>
    /// <param name="resolution">本次依赖解析结果。</param>
    /// <param name="owner">需要重新启用的所属模组。</param>
    internal static void Show(DependencyResolution resolution, ModInfo owner)
    {
        if (_instance != null)
        {
            return;
        }

        GameObject root = null;
        try
        {
            root = new GameObject("EfdModTemplate.DependencyWindow", typeof(RectTransform));
            DontDestroyOnLoad(root);
            DependencyWindow window = root.AddComponent<DependencyWindow>();
            _instance = window;
            window._owner = owner;
            window.Initialize(resolution);
        }
        catch (Exception e)
        {
            _instance = null;
            if (root != null)
            {
                Destroy(root);
            }

            Debug.LogException(e);
        }
    }

    private void Initialize(DependencyResolution resolution)
    {
        _states = resolution.States;
        foreach (DependencyState state in _states)
        {
            if (!TryGetLocalMod(state, out ModInfo info))
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(info.displayName))
            {
                state.DisplayName = info.displayName;
            }

            if (!string.IsNullOrWhiteSpace(info.description))
            {
                state.Description = info.description;
            }

            if (info.preview != null)
            {
                state.Preview = info.preview;
            }
        }

        _font = FindFont();
        _roundedSprite = CreateRoundedRectSprite(64, 16);
        _previewFrameSprite = CreateRoundedRectSprite(64, 12);
        _previewInnerSprite = CreateRoundedRectSprite(64, 8);
        _badgeSprite = CreateRoundedRectSprite(16, 4);
        _barSprite = CreateRoundedBarSprite(8, 60, 4f);
        _circleSprite = CreateCircleSprite(128);
        _arrowSprite = CreateArrowSprite(64);
        CreateScrollFrameSprites();
        Build();
        HideOtherCanvases();
        ModManager.OnScan += OnModsScanned;
        StartCoroutine(HideOtherCanvasesLoop());
        Canvas.ForceUpdateCanvases();
        UpdateSummary();
        StartCoroutine(LoadWorkshopMetadata());
    }

    private void Build()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30000;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
        scaler.matchWidthOrHeight = 0.5f;

        gameObject.AddComponent<GraphicRaycaster>();
        EnsureEventSystem();

        Image backdrop = CreateImage("Backdrop", transform, BackdropColor);
        backdrop.raycastTarget = true;
        Stretch(backdrop.rectTransform);

        BuildBackButton(backdrop.transform);
        BuildTitle(backdrop.transform);
        BuildPanels(backdrop.transform);
        BuildFooter(backdrop.transform, GetPanelRowWidth());
    }

    // 原版 Mods 页面打开时会隐藏其他 UI，这里暂时停用场景中的其他 Canvas，关闭窗口时恢复。
    private void HideOtherCanvases()
    {
        foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            if (canvas == null ||
                !canvas.enabled ||
                canvas.gameObject == gameObject ||
                canvas.transform.IsChildOf(transform))
            {
                continue;
            }

            canvas.enabled = false;
            if (!_hiddenCanvases.Contains(canvas))
            {
                _hiddenCanvases.Add(canvas);
            }
        }
    }

    // 主菜单场景加载过程中还会启用新的 Canvas，周期性扫描并隐藏新出现的其他 UI，避免每帧扫描 Canvas。
    private IEnumerator HideOtherCanvasesLoop()
    {
        while (isActiveAndEnabled)
        {
            yield return new WaitForSecondsRealtime(CanvasScanInterval);
            HideOtherCanvases();
        }
    }

    private void BuildBackButton(Transform parent)
    {
        Image circle = CreateImage("BackButton", parent, BackButtonColor, _circleSprite);
        circle.type = Image.Type.Simple;
        circle.raycastTarget = true;
        RectTransform circleRect = circle.rectTransform;
        circleRect.anchorMin = new Vector2(0f, 1f);
        circleRect.anchorMax = new Vector2(0f, 1f);
        circleRect.pivot = new Vector2(0f, 1f);
        circleRect.sizeDelta = new Vector2(BackButtonSize, BackButtonSize);
        circleRect.anchoredPosition = new Vector2(BackButtonLeft, -BackButtonTop);

        Button button = circle.gameObject.AddComponent<Button>();
        button.targetGraphic = circle;
        button.transition = Selectable.Transition.ColorTint;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
        colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        colors.selectedColor = Color.white;
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.onClick.AddListener(Close);

        Image arrow = CreateImage("Arrow", circle.transform, Color.white, _arrowSprite);
        arrow.type = Image.Type.Simple;
        arrow.raycastTarget = false;
        RectTransform arrowRect = arrow.rectTransform;
        arrowRect.anchorMin = new Vector2(0.5f, 0.5f);
        arrowRect.anchorMax = new Vector2(0.5f, 0.5f);
        arrowRect.pivot = new Vector2(0.5f, 0.5f);
        arrowRect.sizeDelta = new Vector2(48f, 48f);
        arrowRect.anchoredPosition = Vector2.zero;
    }

    private void BuildTitle(Transform parent)
    {
        TextMeshProUGUI title =
            CreateText("Title", parent, Notices.Dependencies.WindowTitle, 50f, HeaderTextColor);
        title.fontStyle = FontStyles.Bold;
        title.enableWordWrapping = false;
        title.overflowMode = TextOverflowModes.Ellipsis;
        title.alignment = TextAlignmentOptions.Center;
        SetTopStretch(title.rectTransform, 0f, 0f, TitleTop, TitleHeight);

        _summary = CreateText("Summary", parent, string.Empty, 24f, HeaderTextColor);
        _summary.fontStyle = FontStyles.Bold;
        _summary.enableWordWrapping = false;
        _summary.overflowMode = TextOverflowModes.Ellipsis;
        _summary.alignment = TextAlignmentOptions.Center;
        _summary.enableAutoSizing = true;
        _summary.fontSizeMin = 12f;
        _summary.fontSizeMax = 24f;
        SetTopStretch(_summary.rectTransform, 240f, 240f, SummaryTop, SummaryHeight);
    }

    private void UpdateSummary()
    {
        if (_summary == null)
        {
            return;
        }

        int missing = MissingRequiredCount();
        _summary.text = missing > 0
            ? Notices.Dependencies.Summary(missing)
            : Notices.Dependencies.ReadySummary;
    }

    private int MissingRequiredCount()
    {
        return _states.Count(state => state.Definition.Required && state.Status != DependencyStatus.Loaded);
    }

    private bool HasTwoPanels()
    {
        return _states.Any(state => state.Definition.Required) && _states.Any(state => !state.Definition.Required);
    }

    private float GetPanelRowWidth()
    {
        return HasTwoPanels() ? PanelWidthDouble * 2f + PanelGap : PanelWidthSingle;
    }

    private void BuildPanels(Transform parent)
    {
        var required = _states.Where(state => state.Definition.Required).ToList();
        var optional = _states.Where(state => !state.Definition.Required).ToList();
        bool twoPanels = required.Count > 0 && optional.Count > 0;
        float width = twoPanels ? PanelWidthDouble : PanelWidthSingle;

        if (required.Count > 0)
        {
            float offset = twoPanels ? -(PanelWidthDouble + PanelGap) * 0.5f : 0f;
            BuildPanel(
                parent,
                "RequiredPanel",
                required,
                Notices.Dependencies.RequiredSection,
                Notices.Dependencies.RequiredHint,
                RequiredAccentColor,
                width,
                offset);
        }

        if (optional.Count > 0)
        {
            float offset = twoPanels ? (PanelWidthDouble + PanelGap) * 0.5f : 0f;
            BuildPanel(
                parent,
                "OptionalPanel",
                optional,
                Notices.Dependencies.OptionalSection,
                Notices.Dependencies.OptionalHint,
                OptionalAccentColor,
                width,
                offset);
        }
    }

    private void BuildPanel(
        Transform parent,
        string panelName,
        IReadOnlyList<DependencyState> states,
        string title,
        string hint,
        Color accentColor,
        float width,
        float horizontalOffset)
    {
        Image surface = CreateImage(panelName, parent, PanelColor, _roundedSprite);
        surface.raycastTarget = true;
        RectTransform panelRect = surface.rectTransform;
        panelRect.anchorMin = new Vector2(0.5f, 0f);
        panelRect.anchorMax = new Vector2(0.5f, 1f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(width, -(PanelTop + PanelBottom));
        panelRect.anchoredPosition = new Vector2(horizontalOffset, (PanelBottom - PanelTop) * 0.5f);

        BuildPanelHeader(surface.transform, title, hint, accentColor);

        var scrollObject = new GameObject("List", typeof(RectTransform), typeof(ScrollRect));
        var listRect = (RectTransform)scrollObject.transform;
        listRect.SetParent(surface.transform, false);
        SetStretch(listRect, PanelPaddingLeft, PanelPaddingRight, PanelListTop, PanelListBottom);

        Image viewport = CreateImage("Viewport", listRect, Color.white, _roundedSprite);
        viewport.raycastTarget = true;
        RectTransform viewportRect = viewport.rectTransform;
        Stretch(viewportRect);
        Mask viewportMask = viewport.gameObject.AddComponent<Mask>();
        viewportMask.showMaskGraphic = false;

        RectTransform content = CreateRect("Content", viewportRect);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;

        VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(0, 0, 10, 10);
        layout.spacing = EntrySpacing;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect scrollRect = scrollObject.GetComponent<ScrollRect>();
        scrollRect.content = content;
        scrollRect.viewport = viewportRect;
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Elastic;
        scrollRect.inertia = true;
        scrollRect.decelerationRate = 0.135f;
        scrollRect.scrollSensitivity = 1f;

        Image upFrame = CreateImage("UpFrame", listRect, new Color(1f, 1f, 1f, 0f), _upFrameSprite);
        upFrame.raycastTarget = false;
        SetTopStretch(upFrame.rectTransform, 0f, 0f, 0f, ScrollFrameHeight);
        Image downFrame = CreateImage("DownFrame", listRect, new Color(1f, 1f, 1f, 0f), _downFrameSprite);
        downFrame.raycastTarget = false;
        SetBottomStretch(downFrame.rectTransform, 0f, 0f, 0f, ScrollFrameHeight);
        ScrollFrameFader frameFader = scrollObject.AddComponent<ScrollFrameFader>();
        frameFader.Initialize(scrollRect, upFrame, downFrame);

        foreach (DependencyState state in states)
        {
            AddCard(content, state);
        }
    }

    private void BuildPanelHeader(Transform panel, string title, string hint, Color accentColor)
    {
        RectTransform header = CreateRect("Header", panel);
        SetTopStretch(header, PanelPaddingLeft, PanelPaddingRight, PanelHeaderTop, PanelHeaderHeight);

        Image accent = CreateImage("Accent", header, accentColor, _barSprite);
        accent.type = Image.Type.Simple;
        RectTransform accentRect = accent.rectTransform;
        accentRect.anchorMin = new Vector2(0f, 1f);
        accentRect.anchorMax = new Vector2(0f, 1f);
        accentRect.pivot = new Vector2(0f, 1f);
        accentRect.anchoredPosition = new Vector2(0f, -8f);
        accentRect.sizeDelta = new Vector2(4f, 30f);

        TextMeshProUGUI titleLabel = CreateText("Title", header, title, 30f, HeaderTextColor);
        titleLabel.fontStyle = FontStyles.Bold;
        titleLabel.enableWordWrapping = false;
        titleLabel.overflowMode = TextOverflowModes.Ellipsis;
        titleLabel.alignment = TextAlignmentOptions.MidlineLeft;
        SetTopStretch(titleLabel.rectTransform, 14f, 0f, 0f, 46f);

        if (string.IsNullOrEmpty(hint))
        {
            return;
        }

        TextMeshProUGUI hintLabel = CreateText("Hint", header, hint, 15f, HeaderHintColor);
        hintLabel.enableWordWrapping = false;
        hintLabel.overflowMode = TextOverflowModes.Ellipsis;
        hintLabel.alignment = TextAlignmentOptions.MidlineLeft;
        hintLabel.enableAutoSizing = true;
        hintLabel.fontSizeMin = 11f;
        hintLabel.fontSizeMax = 15f;
        SetTopStretch(hintLabel.rectTransform, 14f, 0f, 48f, 24f);
    }

    // 文本规格与原版 Mods 页的 NeedRebootIndicator 一致：24 号加粗、米白色，水平居中，
    // 与面板底边保留 18 像素空隙。
    private void BuildFooter(Transform parent, float rowWidth)
    {
        TextMeshProUGUI hint = CreateText(
            "Hint",
            parent,
            Notices.Dependencies.Hint,
            24f,
            HeaderTextColor);
        hint.fontStyle = FontStyles.Bold;
        hint.alignment = TextAlignmentOptions.Top;
        hint.enableWordWrapping = true;
        hint.overflowMode = TextOverflowModes.Overflow;
        RectTransform hintRect = hint.rectTransform;
        hintRect.anchorMin = new Vector2(0.5f, 0f);
        hintRect.anchorMax = new Vector2(0.5f, 0f);
        hintRect.pivot = new Vector2(0.5f, 0f);
        hintRect.sizeDelta = new Vector2(rowWidth, HintHeight);
        hintRect.anchoredPosition = new Vector2(0f, PanelBottom - HintGap - HintHeight);
    }

    private void AddCard(RectTransform content, DependencyState state)
    {
        RectTransform root = CreateRect("Dependency", content);
        LayoutElement rootElement = root.gameObject.AddComponent<LayoutElement>();
        rootElement.preferredHeight = EntryHeight;
        rootElement.flexibleWidth = 1f;

        Image shadow = CreateImage("Shadow", root, CardShadowColor, _roundedSprite);
        SetStretch(shadow.rectTransform, 0f, 0f, 0f, -5f);

        Image background = CreateImage("Background", root, CardColor, _roundedSprite);
        background.raycastTarget = true;
        Stretch(background.rectTransform);

        Image frame = CreateImage("Preview", background.transform, CardColor, _previewFrameSprite);
        RectTransform frameRect = frame.rectTransform;
        frameRect.anchorMin = new Vector2(0f, 1f);
        frameRect.anchorMax = new Vector2(0f, 1f);
        frameRect.pivot = new Vector2(0f, 1f);
        frameRect.sizeDelta = new Vector2(PreviewSize, PreviewSize);
        frameRect.anchoredPosition = new Vector2(EntryPadding, -(EntryHeight - PreviewSize) * 0.5f);

        Image clip = CreateImage("PreviewClip", frame.transform, PreviewColor, _previewInnerSprite);
        SetStretch(clip.rectTransform, PreviewInset, PreviewInset, PreviewInset, PreviewInset);
        Mask mask = clip.gameObject.AddComponent<Mask>();
        mask.showMaskGraphic = true;

        var previewObject = new GameObject("Texture", typeof(RectTransform), typeof(RawImage));
        previewObject.transform.SetParent(clip.transform, false);
        RawImage preview = previewObject.GetComponent<RawImage>();
        preview.raycastTarget = false;
        Stretch(preview.rectTransform);

        TextMeshProUGUI placeholder = CreateText("Placeholder", clip.transform, "?", 48f, new Color(1f, 1f, 1f, 0.85f));
        Stretch(placeholder.rectTransform);
        placeholder.alignment = TextAlignmentOptions.Center;
        placeholder.fontStyle = FontStyles.Bold;

        RectTransform textColumn = CreateRect("Text", background.transform);
        SetStretch(textColumn, EntryPadding + PreviewSize + 16f, 18f, 8f, 8f);

        RectTransform titleRow = CreateRect("Title", textColumn);
        SetTopStretch(titleRow, 0f, 0f, 0f, 36f);

        TextMeshProUGUI nameLabel = CreateText("Name", titleRow, state.DisplayName, 24f, CardTextColor);
        nameLabel.fontStyle = FontStyles.Bold;
        nameLabel.alignment = TextAlignmentOptions.MidlineLeft;
        nameLabel.enableWordWrapping = false;
        nameLabel.overflowMode = TextOverflowModes.Ellipsis;
        SetStretch(nameLabel.rectTransform, 0f, StatusBadgeWidth + 12f, 0f, 0f);

        Image statusBadge = CreateImage("StatusBadge", titleRow, MissingColor, _badgeSprite);
        RectTransform statusBadgeRect = statusBadge.rectTransform;
        statusBadgeRect.anchorMin = new Vector2(1f, 0.5f);
        statusBadgeRect.anchorMax = new Vector2(1f, 0.5f);
        statusBadgeRect.pivot = new Vector2(1f, 0.5f);
        statusBadgeRect.sizeDelta = new Vector2(StatusBadgeWidth, StatusBadgeHeight);
        statusBadgeRect.anchoredPosition = Vector2.zero;

        TextMeshProUGUI status = CreateText("Status", statusBadge.transform, string.Empty, 18f, Color.white);
        status.fontStyle = FontStyles.Bold;
        status.enableWordWrapping = false;
        status.overflowMode = TextOverflowModes.Ellipsis;
        status.enableAutoSizing = true;
        status.fontSizeMin = 12f;
        status.fontSizeMax = 18f;
        status.alignment = TextAlignmentOptions.Center;
        Stretch(status.rectTransform);
        status.rectTransform.offsetMin = new Vector2(10f, 0f);
        status.rectTransform.offsetMax = new Vector2(-10f, 0f);

        TextMeshProUGUI secondary = CreateText(
            "Assembly",
            textColumn,
            state.Definition.AssemblyName,
            12f,
            CardSecondaryColor);
        secondary.alignment = TextAlignmentOptions.MidlineLeft;
        secondary.enableWordWrapping = false;
        secondary.overflowMode = TextOverflowModes.Ellipsis;
        SetTopStretch(secondary.rectTransform, 0f, 0f, 36f, 20f);

        TextMeshProUGUI description = CreateText(
            "Description",
            textColumn,
            Notices.Dependencies.NoDescription,
            12f,
            CardDescriptionColor);
        description.alignment = TextAlignmentOptions.TopLeft;
        description.enableWordWrapping = true;
        description.overflowMode = TextOverflowModes.Ellipsis;
        description.maxVisibleLines = 4;
        SetStretch(description.rectTransform, 0f, 0f, 56f, 0f);

        Button button = background.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        button.transition = Selectable.Transition.ColorTint;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
        colors.pressedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.onClick.AddListener(() => OnCardClicked(state));

        var card = new CardView(state, nameLabel, description, status, statusBadge, preview, placeholder);
        _cards[state] = card;
        card.Refresh();
    }

    private void OnCardClicked(DependencyState state)
    {
        if (state.Status == DependencyStatus.Disabled && TryEnableDependency(state))
        {
            return;
        }

        OpenDependencyPage(state.Definition);
    }

    // 创意工坊依赖优先用 Steam 覆层打开；没有工坊 ID 时用系统浏览器打开声明的模组网页。
    private static void OpenDependencyPage(ModDependencyDefinition definition)
    {
        if (definition.WorkshopId != 0)
        {
            SteamWorkshopLauncher.Open(definition.WorkshopId);
            return;
        }

        if (!string.IsNullOrWhiteSpace(definition.WebUrl))
        {
            SteamWorkshopLauncher.OpenWeb(definition.WebUrl);
            return;
        }

        Debug.LogWarning($"[EfdModTemplate] 依赖 {definition.DisplayName} 没有配置创意工坊 ID 或网页链接。");
    }

    private bool TryEnableDependency(DependencyState state)
    {
        if (!state.InstalledMod.HasValue || ModManager.Instance == null)
        {
            return false;
        }

        Duckov.Modding.ModBehaviour behaviour = ModManager.Instance.ActivateMod(state.InstalledMod.Value);
        if (behaviour == null)
        {
            Debug.LogWarning($"[EfdModTemplate] 无法启用依赖 {state.DisplayName}，改为打开依赖页面。");
            return false;
        }

        Assembly assembly = AppDomain.CurrentDomain.GetAssemblies()
            .FirstOrDefault(candidate =>
                string.Equals(candidate.GetName().Name, state.Definition.AssemblyName, StringComparison.Ordinal));
        if (assembly == null)
        {
            Debug.LogWarning($"[EfdModTemplate] 已启用 {state.DisplayName}，但未找到程序集 {state.Definition.AssemblyName}。");
            return false;
        }

        state.MarkLoaded(assembly);
        UpdateSummary();
        if (_cards.TryGetValue(state, out CardView card))
        {
            card.Refresh();
        }

        if (MissingRequiredCount() == 0)
        {
            ActivateOwner();
        }

        return true;
    }

    // 必选依赖全部就绪后重新启用所属模组，使其在模组菜单中保持已勾选并在下次启动时直接加载。
    private void ActivateOwner()
    {
        if (!_owner.HasValue || ModManager.Instance == null)
        {
            return;
        }

        if (ModManager.IsModActive(_owner.Value, out _))
        {
            return;
        }

        if (ModManager.Instance.ActivateMod(_owner.Value) == null)
        {
            Debug.LogWarning("[EfdModTemplate] 必选依赖已就绪，但无法重新启用本模组。");
        }
    }

    private IEnumerator LoadWorkshopMetadata()
    {
        ulong[] ids = _states
            .Select(state => state.Definition.WorkshopId)
            .Where(id => id != 0)
            .Distinct()
            .ToArray();
        if (ids.Length == 0)
        {
            yield break;
        }

        yield return SteamWorkshopMetadata.Query(
            ids,
            (id, metadata) =>
            {
                foreach (DependencyState state in _states)
                {
                    if (state.Definition.WorkshopId != id)
                    {
                        continue;
                    }

                    if (!string.IsNullOrWhiteSpace(metadata.Title))
                    {
                        state.DisplayName = metadata.Title;
                    }

                    if (!string.IsNullOrWhiteSpace(metadata.Description))
                    {
                        state.Description = metadata.Description;
                    }

                    if (_cards.TryGetValue(state, out CardView card))
                    {
                        card.Refresh();
                    }

                    if (state.Preview == null && !string.IsNullOrWhiteSpace(metadata.PreviewUrl))
                    {
                        StartCoroutine(LoadPreview(state, metadata.PreviewUrl));
                    }
                }
            },
            null);
    }

    private IEnumerator LoadPreview(DependencyState state, string url)
    {
        using UnityWebRequest request = UnityWebRequestTexture.GetTexture(url);
        yield return request.SendWebRequest();
        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogWarning($"[EfdModTemplate] 无法加载依赖 {state.DisplayName} 的预览图：{request.error}");
            yield break;
        }

        Texture2D texture = DownloadHandlerTexture.GetContent(request);
        if (texture == null)
        {
            yield break;
        }

        texture.name = "EfdModTemplate.Preview." + state.Definition.AssemblyName;
        _generatedTextures.Add(texture);
        state.Preview = texture;
        if (_cards.TryGetValue(state, out CardView card))
        {
            card.Refresh();
        }
    }

    private void Close()
    {
        if (MissingRequiredCount() == 0)
        {
            ActivateOwner();
        }

        Destroy(gameObject);
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null || FindFirstObjectByType<EventSystem>() != null)
        {
            return;
        }

        var eventSystem = new GameObject(
            "EfdModTemplate.EventSystem",
            typeof(EventSystem),
            typeof(StandaloneInputModule));
        DontDestroyOnLoad(eventSystem);
        Debug.LogWarning("[EfdModTemplate] 场景中没有 EventSystem，已创建临时 EventSystem。");
    }

    private static Image CreateImage(string objectName, Transform parent, Color color, Sprite sprite = null)
    {
        var imageObject = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        var rect = (RectTransform)imageObject.transform;
        rect.SetParent(parent, false);

        Image image = imageObject.GetComponent<Image>();
        image.color = color;
        image.sprite = sprite;
        image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        image.raycastTarget = false;
        return image;
    }

    private TextMeshProUGUI CreateText(
        string objectName,
        Transform parent,
        string text,
        float fontSize,
        Color color)
    {
        var textObject = new GameObject(objectName, typeof(RectTransform));
        textObject.transform.SetParent(parent, false);

        TextMeshProUGUI label = textObject.AddComponent<TextMeshProUGUI>();
        label.font = _font;
        label.text = text;
        label.fontSize = fontSize;
        label.color = color;
        label.alignment = TextAlignmentOptions.TopLeft;
        label.enableWordWrapping = true;
        label.raycastTarget = false;
        return label;
    }

    private Sprite CreateCircleSprite(int size)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "EfdModTemplate.Circle" };
        float radius = (size - 1) / 2f;
        var center = new Vector2(radius, radius);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center);
                float alpha = Mathf.Clamp01(radius - distance + 0.5f);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        texture.Apply();
        _generatedTextures.Add(texture);
        var sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
        _generatedSprites.Add(sprite);
        return sprite;
    }

    private Sprite CreateArrowSprite(int size)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "EfdModTemplate.BackArrow" };
        var apex = new Vector2(14f, 32f);
        var shaftEnd = new Vector2(52f, 32f);
        var upperEnd = new Vector2(32f, 14f);
        var lowerEnd = new Vector2(32f, 50f);
        const float halfWidth = 2.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                var point = new Vector2(x + 0.5f, y + 0.5f);
                float distance = Mathf.Min(
                    DistanceToSegment(point, apex, shaftEnd),
                    Mathf.Min(
                        DistanceToSegment(point, apex, upperEnd),
                        DistanceToSegment(point, apex, lowerEnd)));
                float alpha = Mathf.Clamp01(halfWidth + 0.5f - distance);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        texture.Apply();
        _generatedTextures.Add(texture);
        var sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
        _generatedSprites.Add(sprite);
        return sprite;
    }

    // 生成宽度 8、高度 60 的圆角竖条纹理，按 4×30 显示；Simple 模式避免九宫格边框宽于目标尺寸时被压扁。
    private Sprite CreateRoundedBarSprite(int width, int height, float radius)
    {
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            name = "EfdModTemplate.RoundedBar", wrapMode = TextureWrapMode.Clamp
        };
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float px = x + 0.5f;
                float py = y + 0.5f;
                float dx = Mathf.Max(radius - px, 0f) + Mathf.Max(px - (width - radius), 0f);
                float dy = Mathf.Max(radius - py, 0f) + Mathf.Max(py - (height - radius), 0f);
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(radius - distance + 0.5f);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        texture.Apply();
        _generatedTextures.Add(texture);
        var sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f));
        _generatedSprites.Add(sprite);
        return sprite;
    }

    private static float DistanceToSegment(Vector2 point, Vector2 start, Vector2 end)
    {
        Vector2 segment = end - start;
        float lengthSquared = segment.sqrMagnitude;
        if (lengthSquared <= 0f)
        {
            return Vector2.Distance(point, start);
        }

        float t = Mathf.Clamp01(Vector2.Dot(point - start, segment) / lengthSquared);
        return Vector2.Distance(point, start + segment * t);
    }

    private Sprite CreateRoundedRectSprite(int size, int radius)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "EfdModTemplate.RoundedRect", wrapMode = TextureWrapMode.Clamp
        };
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f;
                float py = y + 0.5f;
                float dx = Mathf.Max(radius - px, 0f) + Mathf.Max(px - (size - radius), 0f);
                float dy = Mathf.Max(radius - py, 0f) + Mathf.Max(py - (size - radius), 0f);
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(radius - distance + 0.5f);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        texture.Apply();
        _generatedTextures.Add(texture);
        var sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            new Vector4(radius, radius, radius, radius));
        _generatedSprites.Add(sprite);
        return sprite;
    }

    // 生成原版 VerticalFrameMask_16 同款的圆角描边纹理，再截取上下两条切片做滚动边缘的发光淡出。
    private void CreateScrollFrameSprites()
    {
        const int size = 128;
        const int stripHeight = 11;
        const float radius = 16f;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "EfdModTemplate.ScrollFrameMask", wrapMode = TextureWrapMode.Clamp
        };
        var half = new Vector2(size * 0.5f, size * 0.5f);
        var inner = new Vector2(size * 0.5f - radius, size * 0.5f - radius);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 offset = new Vector2(Mathf.Abs(x + 0.5f - half.x), Mathf.Abs(y + 0.5f - half.y)) - inner;
                float outside = new Vector2(Mathf.Max(offset.x, 0f), Mathf.Max(offset.y, 0f)).magnitude;
                float distance = outside + Mathf.Min(Mathf.Max(offset.x, offset.y), 0f) - radius;
                float depth = -distance;
                float alpha = depth > 0f ? Mathf.Clamp01(1.5f - depth) : 0f;
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        texture.Apply();
        _generatedTextures.Add(texture);
        _upFrameSprite = Sprite.Create(
            texture,
            new Rect(1f, size - stripHeight, size - 2f, stripHeight),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            new Vector4(18f, 0f, 18f, stripHeight));
        _downFrameSprite = Sprite.Create(
            texture,
            new Rect(1f, 0f, size - 2f, stripHeight),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            new Vector4(18f, stripHeight, 18f, 0f));
        _generatedSprites.Add(_upFrameSprite);
        _generatedSprites.Add(_downFrameSprite);
    }

    private static RectTransform CreateRect(string objectName, Transform parent)
    {
        var rectObject = new GameObject(objectName, typeof(RectTransform));
        var rect = (RectTransform)rectObject.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void SetStretch(RectTransform rect, float left, float right, float top, float bottom)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }

    private static void SetTopStretch(RectTransform rect, float left, float right, float top, float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(left, -(top + height));
        rect.offsetMax = new Vector2(-right, -top);
    }

    private static void SetBottomStretch(RectTransform rect, float left, float right, float bottom, float height)
    {
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, bottom + height);
    }

    private static TMP_FontAsset FindFont()
    {
        TextMeshProUGUI sample = FindFirstObjectByType<TextMeshProUGUI>();
        if (sample != null && sample.font != null)
        {
            return sample.font;
        }

        return TMP_Settings.defaultFontAsset;
    }

    private static bool TryGetLocalMod(DependencyState state, out ModInfo info)
    {
        if (state.InstalledMod.HasValue)
        {
            info = state.InstalledMod.Value;
            return true;
        }

        if (state.Definition.WorkshopId != 0)
        {
            foreach (ModInfo candidate in ModManager.modInfos)
            {
                if (candidate.publishedFileId == state.Definition.WorkshopId)
                {
                    info = candidate;
                    return true;
                }
            }
        }

        foreach (ModInfo candidate in ModManager.modInfos)
        {
            if (string.Equals(candidate.name, state.Definition.AssemblyName, StringComparison.Ordinal))
            {
                info = candidate;
                return true;
            }
        }

        info = default;
        return false;
    }

    private void OnModsScanned(List<ModInfo> _)
    {
        foreach (DependencyState state in _states)
        {
            if (!TryGetLocalMod(state, out ModInfo info) || info.preview == null || state.Preview == info.preview)
            {
                continue;
            }

            state.Preview = info.preview;
            if (_cards.TryGetValue(state, out CardView card))
            {
                card.Refresh();
            }
        }
    }

    /// <summary>
    ///     复刻原版 ScrollViewBorderFrame：按内容在上下方向的溢出量控制圆角描边的透明度。
    /// </summary>
    private sealed class ScrollFrameFader : MonoBehaviour
    {
        private Graphic _downFrame;
        private ScrollRect _scrollRect;
        private Graphic _upFrame;

        private void LateUpdate()
        {
            Refresh();
        }

        internal void Initialize(ScrollRect scrollRect, Graphic upFrame, Graphic downFrame)
        {
            _scrollRect = scrollRect;
            _upFrame = upFrame;
            _downFrame = downFrame;
            Refresh();
        }

        private void Refresh()
        {
            if (_scrollRect == null || _scrollRect.viewport == null || _scrollRect.content == null)
            {
                return;
            }

            Rect viewRect = _scrollRect.viewport.rect;
            Bounds contentBounds =
                RectTransformUtility.CalculateRelativeRectTransformBounds(_scrollRect.viewport, _scrollRect.content);
            float upOverflow = contentBounds.max.y - viewRect.yMax + ScrollFrameExtendOffset;
            float downOverflow = viewRect.yMin - contentBounds.min.y + ScrollFrameExtendOffset;
            SetAlpha(_upFrame, Mathf.Clamp01(upOverflow / ScrollFrameExtendThreshold) * ScrollFrameMaxAlpha);
            SetAlpha(_downFrame, Mathf.Clamp01(downOverflow / ScrollFrameExtendThreshold) * ScrollFrameMaxAlpha);
        }

        private static void SetAlpha(Graphic graphic, float alpha)
        {
            if (graphic == null)
            {
                return;
            }

            Color color = graphic.color;
            color.a = alpha;
            graphic.color = color;
        }
    }

    /// <summary>
    ///     一张依赖卡片的视图引用。
    /// </summary>
    private sealed class CardView
    {
        private readonly TextMeshProUGUI _description;
        private readonly TextMeshProUGUI _name;
        private readonly TextMeshProUGUI _placeholder;
        private readonly RawImage _preview;
        private readonly DependencyState _state;
        private readonly TextMeshProUGUI _status;
        private readonly Image _statusBadge;

        internal CardView(
            DependencyState state,
            TextMeshProUGUI nameLabel,
            TextMeshProUGUI description,
            TextMeshProUGUI status,
            Image statusBadge,
            RawImage preview,
            TextMeshProUGUI placeholder)
        {
            _state = state;
            _name = nameLabel;
            _description = description;
            _status = status;
            _statusBadge = statusBadge;
            _preview = preview;
            _placeholder = placeholder;
        }

        internal void Refresh()
        {
            _name.text = _state.DisplayName;
            _description.text = string.IsNullOrWhiteSpace(_state.Description)
                ? Notices.Dependencies.NoDescription
                : _state.Description;

            switch (_state.Status)
            {
                case DependencyStatus.Loaded:
                    _status.text = Notices.Dependencies.StatusLoaded;
                    _status.color = DarkTextColor;
                    _statusBadge.color = LoadedColor;
                    break;
                case DependencyStatus.Disabled:
                    _status.text = Notices.Dependencies.StatusDisabled;
                    _status.color = DarkTextColor;
                    _statusBadge.color = DisabledColor;
                    break;
                default:
                    _status.text = Notices.Dependencies.StatusMissing;
                    _status.color = Color.white;
                    _statusBadge.color = MissingColor;
                    break;
            }

            Texture2D texture = _state.Preview;
            _preview.gameObject.SetActive(texture != null);
            _placeholder.gameObject.SetActive(texture == null);
            if (texture != null)
            {
                _preview.texture = texture;
                return;
            }

            _placeholder.text = string.IsNullOrEmpty(_state.DisplayName)
                ? "?"
                : _state.DisplayName.Substring(0, 1).ToUpperInvariant();
        }
    }
}
