using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class CS_ExhibitUIController : MonoBehaviour
{
    private enum CS_ExhibitModalState
    {
        None = 0,
        ArtworkDetail = 1,
        CuratorCaption = 2,
        Comparison = 3,
        Ending = 4
    }

    [Header("Controller References")]
    [SerializeField] private CS_PlayerController playerController;
    [SerializeField] private CS_ExhibitFlowController flowController;

    [Header("Prompt UI")]
    [SerializeField] private GameObject interactionPromptRoot;
    [SerializeField] private Component interactionCaptionText;
    [SerializeField] private Component interactionPromptText;

    [Header("Artwork Detail UI")]
    [SerializeField] private GameObject artworkDetailRoot;
    [SerializeField] private Component artworkTitleText;
    [SerializeField] private Component artworkArtistText;
    [SerializeField] private Component artworkYearText;
    [SerializeField] private Component artworkSummaryText;
    [SerializeField] private Button artworkCloseButton;

    [Header("Curator Caption UI")]
    [SerializeField] private GameObject curatorCaptionRoot;
    [SerializeField] private Component curatorCaptionText;
    [SerializeField] private Button curatorCloseButton;

    [Header("Comparison UI")]
    [SerializeField] private GameObject comparisonRoot;
    [SerializeField] private Component comparisonHeaderText;
    [SerializeField] private Component leftComparisonTitleText;
    [SerializeField] private Component leftComparisonCompositionText;
    [SerializeField] private Component leftComparisonEmotionText;
    [SerializeField] private Component leftComparisonKeywordText;
    [SerializeField] private Component rightComparisonTitleText;
    [SerializeField] private Component rightComparisonCompositionText;
    [SerializeField] private Component rightComparisonEmotionText;
    [SerializeField] private Component rightComparisonKeywordText;
    [SerializeField] private Button comparisonCloseButton;

    [Header("Guidance UI")]
    [SerializeField] private GameObject guidanceRoot;
    [SerializeField] private Component guidanceText;
    [SerializeField] private float guidanceVisibleSeconds = 5f;

    [Header("Ending Card UI")]
    [SerializeField] private GameObject endingCardRoot;
    [SerializeField] private RectTransform endingCardRect;
    [SerializeField] private Component endingTitleText;
    [SerializeField] private Component endingBodyText;
    [SerializeField] private Button replayButton;
    [SerializeField] private Button endingCloseButton;

    [Header("Runtime Fallback")]
    [SerializeField] private bool createRuntimeUiWhenMissing = true;

    [Header("Card Hover")]
    [SerializeField] private float cardHoverTilt = 7f;
    [SerializeField] private float cardTiltSmooth = 10f;

    [Header("Debug")]
    [SerializeField] private bool enableDebugLogs = true;

    private CS_ExhibitModalState currentModalState = CS_ExhibitModalState.None;
    private Quaternion endingCardBaseRotation = Quaternion.identity;
    private float guidanceHideTime = -1f;
    private GameObject runtimeCanvasRoot;
    private Font runtimeFont;

    public bool IsModalOpen => currentModalState != CS_ExhibitModalState.None;
    public bool IsInteractionPromptVisible =>
        interactionPromptRoot != null && interactionPromptRoot.activeInHierarchy;

    private void Awake()
    {
        TryAssignReferences();
        EnsureEventSystem();
        BuildRuntimeUiIfNeeded();
        CacheEndingCardState();
        BindButtons();
        HideAllUiImmediately();
    }

    private void OnEnable()
    {
        BindButtons();
    }

    private void Update()
    {
        TryAssignReferences();
        HandleModalCloseShortcut();
        HandleModalBackdropClick();
        UpdateGuidanceVisibility();
        UpdateEndingCardHover();
    }

    public void ShowInteractionPrompt(string promptMessage)
    {
        ShowInteractionPrompt(string.Empty, promptMessage);
    }

    public void ShowInteractionPrompt(string artworkTitle, string promptMessage)
    {
        BuildRuntimeUiIfNeeded();
        ConfigureInteractionPromptUi();

        string safeCaption = string.IsNullOrWhiteSpace(artworkTitle) ? "Nearby Artwork" : artworkTitle;
        string safePrompt = BuildInteractionPromptMessage(promptMessage);
        SetGameObjectActive(interactionPromptRoot, true);
        SetTextValue(interactionCaptionText, safeCaption, nameof(interactionCaptionText));
        SetTextValue(interactionPromptText, safePrompt, nameof(interactionPromptText));
        LogDebug($"Prompt shown: {safeCaption} | {safePrompt}");
    }

    public void HideInteractionPrompt()
    {
        SetGameObjectActive(interactionPromptRoot, false);
        LogDebug("Prompt hidden.");
    }

    public void ShowArtworkDetail(CS_ExhibitSpot spot)
    {
        BuildRuntimeUiIfNeeded();

        if (spot == null)
        {
            LogDebug("Artwork detail skipped because the spot was null.");
            return;
        }

        HideCuratorCaption();

        SetTextValue(artworkTitleText, GetFallbackText(spot.Title, "Untitled Exhibit"), nameof(artworkTitleText));
        SetTextValue(artworkArtistText, GetFallbackText(spot.Artist, "Unknown Artist"), nameof(artworkArtistText));
        SetTextValue(artworkYearText, GetFallbackText(spot.Year, "Year Unknown"), nameof(artworkYearText));
        SetTextValue(artworkSummaryText, BuildPrototypeArtworkSummary(spot), nameof(artworkSummaryText));

        ShowModal(CS_ExhibitModalState.ArtworkDetail);
        SetGameObjectActive(artworkDetailRoot, true);

        LogDebug(
            $"Artwork detail shown | SpotId: {spot.SpotId}, Title: {spot.Title}, Artist: {spot.Artist}, Year: {spot.Year}");
    }

    public void CloseArtworkDetail()
    {
        if (currentModalState == CS_ExhibitModalState.ArtworkDetail)
        {
            CloseCurrentModal();
            return;
        }

        SetGameObjectActive(artworkDetailRoot, false);
    }

    public void ShowCuratorCaption(CS_ExhibitSpot spot)
    {
        BuildRuntimeUiIfNeeded();

        if (spot == null)
        {
            LogDebug("Curator caption skipped because the spot was null.");
            return;
        }

        string caption = GetFallbackText(spot.CuratorCaptionText, BuildCuratorFallback(spot));
        ShowModal(CS_ExhibitModalState.CuratorCaption);
        SetGameObjectActive(curatorCaptionRoot, true);
        SetTextValue(curatorCaptionText, caption, nameof(curatorCaptionText));

        LogDebug($"Curator caption shown | SpotId: {spot.SpotId}, Caption: {caption}");
    }

    public void HideCuratorCaption()
    {
        if (currentModalState == CS_ExhibitModalState.CuratorCaption)
        {
            CloseCurrentModal();
            return;
        }

        SetGameObjectActive(curatorCaptionRoot, false);
    }

    public void ShowComparisonPanel(CS_ExhibitSpot leftSpot, CS_ExhibitSpot rightSpot)
    {
        BuildRuntimeUiIfNeeded();

        if (leftSpot == null || rightSpot == null)
        {
            LogDebug("Comparison skipped because one or more spots were null.");
            return;
        }

        HideCuratorCaption();

        SetTextValue(comparisonHeaderText, BuildComparisonHeader(leftSpot, rightSpot), nameof(comparisonHeaderText));
        ApplyComparisonTexts(
            leftSpot,
            leftComparisonTitleText,
            leftComparisonCompositionText,
            leftComparisonEmotionText,
            leftComparisonKeywordText);
        ApplyComparisonTexts(
            rightSpot,
            rightComparisonTitleText,
            rightComparisonCompositionText,
            rightComparisonEmotionText,
            rightComparisonKeywordText);

        ShowModal(CS_ExhibitModalState.Comparison);
        SetGameObjectActive(comparisonRoot, true);

        LogDebug(
            $"Comparison shown | Left: {leftSpot.Title}, Right: {rightSpot.Title}, Section: {leftSpot.SectionIndex}");
    }

    public void CloseComparisonPanel()
    {
        if (currentModalState == CS_ExhibitModalState.Comparison)
        {
            CloseCurrentModal();
            return;
        }

        SetGameObjectActive(comparisonRoot, false);
    }

    public void ShowGuidance(CS_ExhibitSpot objectiveSpot)
    {
        BuildRuntimeUiIfNeeded();

        string guidanceMessage = objectiveSpot != null
            ? $"다음 목적지: {GetFallbackText(objectiveSpot.Title, objectiveSpot.SpotId)}"
            : "다음 목적지를 찾는 중입니다.";

        SetGameObjectActive(guidanceRoot, true);
        SetTextValue(guidanceText, guidanceMessage, nameof(guidanceText));

        guidanceHideTime = Time.unscaledTime + Mathf.Max(0.5f, guidanceVisibleSeconds);
        LogDebug($"Guidance shown: {guidanceMessage}");
    }

    public void HideGuidance()
    {
        guidanceHideTime = -1f;
        SetGameObjectActive(guidanceRoot, false);
    }

    public void ShowEndingCard()
    {
        BuildRuntimeUiIfNeeded();

        if (flowController != null && !flowController.CanShowEnding())
        {
            LogDebug("Ending card request ignored because the ending condition is not ready.");
            return;
        }

        HideCuratorCaption();
        HideGuidance();

        SetTextValue(endingTitleText, "Classitism", nameof(endingTitleText));
        SetTextValue(
            endingBodyText,
            "전시 관람을 마쳤습니다. 로비로 돌아가 주요 작품과 비교 패널을 다시 확인할 수 있습니다.",
            nameof(endingBodyText));

        ShowModal(CS_ExhibitModalState.Ending);
        SetGameObjectActive(endingCardRoot, true);
        ResetEndingCardRotation();

        LogDebug("Ending card shown.");
    }

    public void CloseEndingCard()
    {
        if (currentModalState == CS_ExhibitModalState.Ending)
        {
            CloseCurrentModal();
            ResetEndingCardRotation();
            return;
        }

        SetGameObjectActive(endingCardRoot, false);
        ResetEndingCardRotation();
    }

    public void OnReplayButtonClicked()
    {
        if (flowController != null)
        {
            flowController.ResetProgress();
        }

        if (playerController != null)
        {
            playerController.ResetToLobbyStart();
        }

        HideInteractionPrompt();
        HideCuratorCaption();
        HideGuidance();
        CloseEndingCard();
        SetInputLocked(false);

        LogDebug("Replay requested. Flow reset and player returned to lobby start.");
    }

    private void ShowModal(CS_ExhibitModalState nextModalState)
    {
        currentModalState = nextModalState;
        HideAllModalRoots();
        HideInteractionPrompt();
        SetInputLocked(true);
    }

    private void CloseCurrentModal()
    {
        HideAllModalRoots();
        currentModalState = CS_ExhibitModalState.None;
        SetInputLocked(false);
    }

    private void HideAllUiImmediately()
    {
        HideAllModalRoots();
        SetGameObjectActive(interactionPromptRoot, false);
        SetGameObjectActive(guidanceRoot, false);
        SetInputLocked(false);
        ResetEndingCardRotation();
    }

    private void HideAllModalRoots()
    {
        SetGameObjectActive(artworkDetailRoot, false);
        SetGameObjectActive(curatorCaptionRoot, false);
        SetGameObjectActive(comparisonRoot, false);
        SetGameObjectActive(endingCardRoot, false);
    }

    private void HandleModalCloseShortcut()
    {
        if (currentModalState == CS_ExhibitModalState.None)
        {
            return;
        }

        if (!Input.GetKeyDown(KeyCode.Escape))
        {
            return;
        }

        CloseCurrentModal();
        ResetEndingCardRotation();
        LogDebug("Current modal closed with Escape.");
    }

    private void HandleModalBackdropClick()
    {
        if (!Input.GetMouseButtonDown(0))
        {
            return;
        }

        RectTransform activeContentRect = GetActiveClosableModalRect();
        if (activeContentRect == null)
        {
            return;
        }

        Camera eventCamera = GetEventCamera(activeContentRect);
        if (RectTransformUtility.RectangleContainsScreenPoint(activeContentRect, Input.mousePosition, eventCamera))
        {
            return;
        }

        CloseCurrentModal();
        ResetEndingCardRotation();
        LogDebug("Current modal closed by backdrop click.");
    }

    private void UpdateGuidanceVisibility()
    {
        if (guidanceHideTime < 0f || Time.unscaledTime < guidanceHideTime)
        {
            return;
        }

        HideGuidance();
    }

    private void UpdateEndingCardHover()
    {
        if (endingCardRect == null ||
            endingCardRoot == null ||
            currentModalState != CS_ExhibitModalState.Ending ||
            !endingCardRoot.activeInHierarchy)
        {
            return;
        }

        if (!RectTransformUtility.RectangleContainsScreenPoint(endingCardRect, Input.mousePosition, null))
        {
            endingCardRect.localRotation = Quaternion.Lerp(
                endingCardRect.localRotation,
                endingCardBaseRotation,
                Time.unscaledDeltaTime * cardTiltSmooth);
            return;
        }

        Rect rect = endingCardRect.rect;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                endingCardRect,
                Input.mousePosition,
                null,
                out Vector2 localMousePosition))
        {
            return;
        }

        float normalizedX = rect.width <= 0.001f ? 0f : Mathf.Clamp(localMousePosition.x / rect.width, -0.5f, 0.5f) * 2f;
        float normalizedY = rect.height <= 0.001f ? 0f : Mathf.Clamp(localMousePosition.y / rect.height, -0.5f, 0.5f) * 2f;
        Quaternion targetRotation =
            endingCardBaseRotation * Quaternion.Euler(-normalizedY * cardHoverTilt, normalizedX * cardHoverTilt, 0f);

        endingCardRect.localRotation = Quaternion.Lerp(
            endingCardRect.localRotation,
            targetRotation,
            Time.unscaledDeltaTime * cardTiltSmooth);
    }

    private RectTransform GetActiveClosableModalRect()
    {
        GameObject activeRoot = currentModalState switch
        {
            CS_ExhibitModalState.ArtworkDetail => artworkDetailRoot,
            CS_ExhibitModalState.CuratorCaption => curatorCaptionRoot,
            CS_ExhibitModalState.Comparison => comparisonRoot,
            _ => null
        };

        if (activeRoot == null || !activeRoot.activeInHierarchy)
        {
            return null;
        }

        RectTransform rootRect = activeRoot.GetComponent<RectTransform>();
        if (rootRect == null)
        {
            return null;
        }

        if (LooksLikeFullscreenOverlay(rootRect))
        {
            RectTransform childContentRect = GetFirstActiveChildRect(rootRect);
            if (childContentRect != null)
            {
                return childContentRect;
            }
        }

        return rootRect;
    }

    private bool LooksLikeFullscreenOverlay(RectTransform rectTransform)
    {
        Rect rect = rectTransform.rect;
        if (rect.width <= 0f || rect.height <= 0f || Screen.width <= 0 || Screen.height <= 0)
        {
            return false;
        }

        float widthRatio = rect.width / Screen.width;
        float heightRatio = rect.height / Screen.height;
        return widthRatio >= 0.85f && heightRatio >= 0.85f;
    }

    private RectTransform GetFirstActiveChildRect(RectTransform parent)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            RectTransform childRect = parent.GetChild(i) as RectTransform;
            if (childRect == null || !childRect.gameObject.activeInHierarchy)
            {
                continue;
            }

            return childRect;
        }

        return null;
    }

    private Camera GetEventCamera(RectTransform rectTransform)
    {
        Canvas canvas = rectTransform.GetComponentInParent<Canvas>();
        if (canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay)
        {
            return null;
        }

        return canvas.worldCamera;
    }

    private void ApplyComparisonTexts(
        CS_ExhibitSpot spot,
        Component titleTarget,
        Component compositionTarget,
        Component emotionTarget,
        Component keywordTarget)
    {
        SetTextValue(titleTarget, GetFallbackText(spot.ComparisonTitle, spot.Title), nameof(titleTarget));
        SetTextValue(
            compositionTarget,
            BuildComparisonLine("구도", spot.CompositionNote),
            nameof(compositionTarget));
        SetTextValue(
            emotionTarget,
            BuildComparisonLine("감정", spot.EmotionNote),
            nameof(emotionTarget));
        SetTextValue(
            keywordTarget,
            BuildComparisonLine("주제", BuildKeywordSummary(spot.ThemeKeywords)),
            nameof(keywordTarget));
    }

    private string BuildPrototypeArtworkSummary(CS_ExhibitSpot spot)
    {
        if (!string.IsNullOrWhiteSpace(spot.SummaryText))
        {
            return spot.SummaryText;
        }

        if (!string.IsNullOrWhiteSpace(spot.DetailText))
        {
            return spot.DetailText;
        }

        return "Prototype detail popup. Press Esc to return to movement.";
    }

    private string BuildInteractionPromptMessage(string promptMessage)
    {
        string safePrompt = string.IsNullOrWhiteSpace(promptMessage) ? "Interact" : promptMessage.Trim();
        return $"<size=24><b>[ E ]</b></size>  {safePrompt}";
    }

    private string BuildArtworkSummary(CS_ExhibitSpot spot)
    {
        if (!string.IsNullOrWhiteSpace(spot.SummaryText))
        {
            return spot.SummaryText;
        }

        if (!string.IsNullOrWhiteSpace(spot.DetailText))
        {
            return spot.DetailText;
        }

        return "핵심 해석 텍스트가 아직 연결되지 않았습니다.";
    }

    private string BuildComparisonHeader(CS_ExhibitSpot leftSpot, CS_ExhibitSpot rightSpot)
    {
        if (leftSpot.SectionIndex == rightSpot.SectionIndex)
        {
            return $"{leftSpot.SectionIndex}관 비교";
        }

        return $"{leftSpot.SectionIndex}관 / {rightSpot.SectionIndex}관 비교";
    }

    private string BuildComparisonLine(string label, string content)
    {
        return $"{label}: {GetFallbackText(content, "준비 중")}";
    }

    private string BuildKeywordSummary(string[] keywords)
    {
        if (keywords == null || keywords.Length == 0)
        {
            return "준비 중";
        }

        int appendedCount = 0;
        string summary = string.Empty;
        for (int i = 0; i < keywords.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(keywords[i]))
            {
                continue;
            }

            if (appendedCount > 0)
            {
                summary += ", ";
            }

            summary += keywords[i].Trim();
            appendedCount++;

            if (appendedCount >= 3)
            {
                break;
            }
        }

        return appendedCount > 0 ? summary : "준비 중";
    }

    private string BuildCuratorFallback(CS_ExhibitSpot spot)
    {
        return $"{GetFallbackText(spot.Title, "이 작품")} 해설 텍스트가 아직 연결되지 않았습니다.";
    }

    private string GetFallbackText(string value, string fallback)
    {
        return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
    }

    private void SetInputLocked(bool shouldLock)
    {
        if (playerController == null)
        {
            LogDebug($"PlayerController missing. Input lock request: {shouldLock}");
            return;
        }

        playerController.SetInputLocked(shouldLock);
    }

    private void TryAssignReferences()
    {
        if (playerController == null)
        {
            playerController = FindFirstObjectByType<CS_PlayerController>();
        }

        if (flowController == null)
        {
            flowController = FindFirstObjectByType<CS_ExhibitFlowController>();
        }

        if (endingCardRect == null && endingCardRoot != null)
        {
            endingCardRect = endingCardRoot.GetComponent<RectTransform>();
        }
    }

    private void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null)
        {
            return;
        }

        GameObject eventSystemObject = new GameObject("RuntimeEventSystem");
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<StandaloneInputModule>();
    }

    private void BuildRuntimeUiIfNeeded()
    {
        if (!createRuntimeUiWhenMissing)
        {
            return;
        }

        bool needsRuntimeUi =
            interactionPromptRoot == null ||
            interactionCaptionText == null ||
            artworkDetailRoot == null ||
            curatorCaptionRoot == null ||
            comparisonRoot == null ||
            guidanceRoot == null ||
            endingCardRoot == null;

        if (!needsRuntimeUi)
        {
            return;
        }

        EnsureRuntimeCanvas();
        EnsurePromptUi();
        EnsureArtworkDetailUi();
        EnsureCuratorUi();
        EnsureComparisonUi();
        EnsureGuidanceUi();
        EnsureEndingUi();
    }

    private void EnsureRuntimeCanvas()
    {
        if (runtimeCanvasRoot != null)
        {
            return;
        }

        runtimeFont = LoadRuntimeFont();

        runtimeCanvasRoot = new GameObject("RuntimeExhibitUI");
        Canvas canvas = runtimeCanvasRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        CanvasScaler scaler = runtimeCanvasRoot.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        runtimeCanvasRoot.AddComponent<GraphicRaycaster>();
    }

    private void EnsurePromptUi()
    {
        if (interactionPromptRoot != null &&
            interactionCaptionText != null &&
            interactionPromptText != null)
        {
            ConfigureInteractionPromptUi();
            return;
        }

        if (interactionPromptRoot == null)
        {
            interactionPromptRoot = CreatePanel(
                "InteractionPrompt",
                runtimeCanvasRoot.transform,
                new Vector2(1f, 0.5f),
                new Vector2(1f, 0.5f),
                new Vector2(-220f, 0f),
                new Vector2(360f, 110f),
                new Color(0.06f, 0.08f, 0.10f, 0.82f));
        }

        if (interactionCaptionText == null)
        {
            interactionCaptionText = CreateText(
                "CaptionText",
                interactionPromptRoot.transform,
                new Vector2(0f, 24f),
                new Vector2(300f, 36f),
                22,
                TextAnchor.MiddleCenter,
                new Color(1f, 0.95f, 0.82f, 1f));
        }

        if (interactionPromptText == null)
        {
            interactionPromptText = CreateText(
                "PromptText",
                interactionPromptRoot.transform,
                new Vector2(0f, -18f),
                new Vector2(280f, 32f),
                24,
                TextAnchor.MiddleLeft,
                Color.white);
        }

        ConfigureInteractionPromptUi();
    }

    private void ConfigureInteractionPromptUi()
    {
        if (interactionPromptRoot != null)
        {
            RectTransform promptRect = interactionPromptRoot.GetComponent<RectTransform>();
            if (promptRect != null)
            {
                promptRect.anchorMin = new Vector2(1f, 0f);
                promptRect.anchorMax = new Vector2(1f, 0f);
                promptRect.pivot = new Vector2(1f, 0f);
                promptRect.anchoredPosition = new Vector2(-48f, 48f);
                promptRect.sizeDelta = new Vector2(320f, 96f);
            }

            Image promptBackground = interactionPromptRoot.GetComponent<Image>();
            if (promptBackground != null)
            {
                promptBackground.color = new Color(0.07f, 0.09f, 0.12f, 0.92f);
            }
        }

        ConfigurePromptTextComponent(
            interactionCaptionText,
            new Vector2(0f, 20f),
            new Vector2(280f, 28f),
            24,
            TextAnchor.MiddleLeft,
            Color.white);

        ConfigurePromptTextComponent(
            interactionPromptText,
            new Vector2(0f, -18f),
            new Vector2(280f, 32f),
            24,
            TextAnchor.MiddleLeft,
            new Color(0.92f, 0.96f, 1f, 1f));
    }

    private void ConfigurePromptTextComponent(
        Component target,
        Vector2 anchoredPosition,
        Vector2 sizeDelta,
        int fontSize,
        TextAnchor alignment,
        Color color)
    {
        if (target is not Text text)
        {
            return;
        }

        RectTransform rect = text.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = sizeDelta;

        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = color;
        text.supportRichText = true;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
    }

    private void EnsureArtworkDetailUi()
    {
        if (artworkDetailRoot != null &&
            artworkTitleText != null &&
            artworkArtistText != null &&
            artworkYearText != null &&
            artworkSummaryText != null &&
            artworkCloseButton != null)
        {
            return;
        }

        if (artworkDetailRoot == null)
        {
            artworkDetailRoot = CreatePanel(
                "ArtworkDetailPanel",
                runtimeCanvasRoot.transform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(680f, 320f),
                new Color(0.08f, 0.09f, 0.12f, 0.94f));
        }

        if (artworkTitleText == null)
        {
            artworkTitleText = CreateText(
                "Title",
                artworkDetailRoot.transform,
                new Vector2(0f, 92f),
                new Vector2(1f, 0f),
                30,
                TextAnchor.MiddleCenter,
                Color.white);
        }

        if (artworkArtistText == null)
        {
            artworkArtistText = CreateText(
                "Artist",
                artworkDetailRoot.transform,
                new Vector2(0f, 40f),
                new Vector2(1f, 0f),
                24,
                TextAnchor.MiddleCenter,
                new Color(0.88f, 0.88f, 0.88f, 1f));
        }

        if (artworkYearText == null)
        {
            artworkYearText = CreateText(
                "Year",
                artworkDetailRoot.transform,
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                22,
                TextAnchor.MiddleCenter,
                new Color(0.82f, 0.82f, 0.82f, 1f));
        }

        if (artworkSummaryText == null)
        {
            artworkSummaryText = CreateText(
                "Summary",
                artworkDetailRoot.transform,
                new Vector2(0f, -70f),
                new Vector2(560f, 72f),
                18,
                TextAnchor.MiddleCenter,
                new Color(0.86f, 0.86f, 0.86f, 1f));
        }

        if (artworkCloseButton == null)
        {
            artworkCloseButton = CreateButton(
                "CloseButton",
                artworkDetailRoot.transform,
                "닫기",
                new Vector2(0f, -160f),
                new Vector2(180f, 52f));
        }
    }

    private void EnsureCuratorUi()
    {
        if (curatorCaptionRoot != null && curatorCaptionText != null && curatorCloseButton != null)
        {
            return;
        }

        if (curatorCaptionRoot == null)
        {
            curatorCaptionRoot = CreatePanel(
                "CuratorCaptionPanel",
                runtimeCanvasRoot.transform,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 120f),
                new Vector2(960f, 160f),
                new Color(0f, 0f, 0f, 0.78f));
        }

        if (curatorCaptionText == null)
        {
            curatorCaptionText = CreateText(
                "Caption",
                curatorCaptionRoot.transform,
                new Vector2(0f, 14f),
                new Vector2(880f, 88f),
                24,
                TextAnchor.MiddleCenter,
                Color.white);
        }

        if (curatorCloseButton == null)
        {
            curatorCloseButton = CreateButton(
                "CloseButton",
                curatorCaptionRoot.transform,
                "닫기",
                new Vector2(0f, -48f),
                new Vector2(160f, 42f));
        }
    }

    private void EnsureComparisonUi()
    {
        if (comparisonRoot != null &&
            comparisonHeaderText != null &&
            leftComparisonTitleText != null &&
            leftComparisonCompositionText != null &&
            leftComparisonEmotionText != null &&
            leftComparisonKeywordText != null &&
            rightComparisonTitleText != null &&
            rightComparisonCompositionText != null &&
            rightComparisonEmotionText != null &&
            rightComparisonKeywordText != null &&
            comparisonCloseButton != null)
        {
            return;
        }

        if (comparisonRoot == null)
        {
            comparisonRoot = CreatePanel(
                "ComparisonPanel",
                runtimeCanvasRoot.transform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(1040f, 520f),
                new Color(0.06f, 0.08f, 0.10f, 0.95f));
        }

        if (comparisonHeaderText == null)
        {
            comparisonHeaderText = CreateText(
                "Header",
                comparisonRoot.transform,
                new Vector2(0f, 200f),
                new Vector2(1f, 0f),
                32,
                TextAnchor.MiddleCenter,
                Color.white);
        }

        Transform leftColumn = EnsureColumn("LeftColumn", comparisonRoot.transform, new Vector2(-240f, 20f));
        Transform rightColumn = EnsureColumn("RightColumn", comparisonRoot.transform, new Vector2(240f, 20f));

        if (leftComparisonTitleText == null)
        {
            leftComparisonTitleText = CreateColumnText("Title", leftColumn, 80f, 28, TextAnchor.MiddleCenter);
        }

        if (leftComparisonCompositionText == null)
        {
            leftComparisonCompositionText = CreateColumnText("Composition", leftColumn, 24f, 22, TextAnchor.UpperLeft);
        }

        if (leftComparisonEmotionText == null)
        {
            leftComparisonEmotionText = CreateColumnText("Emotion", leftColumn, -36f, 22, TextAnchor.UpperLeft);
        }

        if (leftComparisonKeywordText == null)
        {
            leftComparisonKeywordText = CreateColumnText("Keywords", leftColumn, -96f, 22, TextAnchor.UpperLeft);
        }

        if (rightComparisonTitleText == null)
        {
            rightComparisonTitleText = CreateColumnText("Title", rightColumn, 80f, 28, TextAnchor.MiddleCenter);
        }

        if (rightComparisonCompositionText == null)
        {
            rightComparisonCompositionText = CreateColumnText("Composition", rightColumn, 24f, 22, TextAnchor.UpperLeft);
        }

        if (rightComparisonEmotionText == null)
        {
            rightComparisonEmotionText = CreateColumnText("Emotion", rightColumn, -36f, 22, TextAnchor.UpperLeft);
        }

        if (rightComparisonKeywordText == null)
        {
            rightComparisonKeywordText = CreateColumnText("Keywords", rightColumn, -96f, 22, TextAnchor.UpperLeft);
        }

        if (comparisonCloseButton == null)
        {
            comparisonCloseButton = CreateButton(
                "CloseButton",
                comparisonRoot.transform,
                "닫기",
                new Vector2(0f, -214f),
                new Vector2(180f, 50f));
        }
    }

    private void EnsureGuidanceUi()
    {
        if (guidanceRoot != null && guidanceText != null)
        {
            return;
        }

        if (guidanceRoot == null)
        {
            guidanceRoot = CreatePanel(
                "GuidancePanel",
                runtimeCanvasRoot.transform,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -54f),
                new Vector2(720f, 60f),
                new Color(0f, 0f, 0f, 0.6f));
        }

        if (guidanceText == null)
        {
            guidanceText = CreateText(
                "GuidanceText",
                guidanceRoot.transform,
                new Vector2(0f, 0f),
                new Vector2(1f, 1f),
                24,
                TextAnchor.MiddleCenter,
                Color.white);
        }
    }

    private void EnsureEndingUi()
    {
        if (endingCardRoot != null &&
            endingCardRect != null &&
            endingTitleText != null &&
            endingBodyText != null &&
            replayButton != null &&
            endingCloseButton != null)
        {
            return;
        }

        if (endingCardRoot == null)
        {
            endingCardRoot = CreatePanel(
                "EndingCard",
                runtimeCanvasRoot.transform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(760f, 420f),
                new Color(0.12f, 0.10f, 0.06f, 0.96f));
        }

        if (endingCardRect == null)
        {
            endingCardRect = endingCardRoot.GetComponent<RectTransform>();
        }

        if (endingTitleText == null)
        {
            endingTitleText = CreateText(
                "EndingTitle",
                endingCardRoot.transform,
                new Vector2(0f, 120f),
                new Vector2(1f, 0f),
                40,
                TextAnchor.MiddleCenter,
                new Color(1f, 0.94f, 0.76f, 1f));
        }

        if (endingBodyText == null)
        {
            endingBodyText = CreateText(
                "EndingBody",
                endingCardRoot.transform,
                new Vector2(0f, 16f),
                new Vector2(640f, 120f),
                24,
                TextAnchor.MiddleCenter,
                Color.white);
        }

        if (replayButton == null)
        {
            replayButton = CreateButton(
                "ReplayButton",
                endingCardRoot.transform,
                "전시 다시 관람하기",
                new Vector2(0f, -110f),
                new Vector2(280f, 54f));
        }

        if (endingCloseButton == null)
        {
            endingCloseButton = CreateButton(
                "CloseButton",
                endingCardRoot.transform,
                "닫기",
                new Vector2(0f, -176f),
                new Vector2(180f, 46f));
        }
    }

    private Transform EnsureColumn(string name, Transform parent, Vector2 anchoredPosition)
    {
        Transform column = parent.Find(name);
        if (column != null)
        {
            return column;
        }

        GameObject columnObject = new GameObject(name, typeof(RectTransform));
        columnObject.transform.SetParent(parent, false);
        RectTransform rect = columnObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = new Vector2(360f, 280f);
        return columnObject.transform;
    }

    private Component CreateColumnText(string name, Transform parent, float y, int fontSize, TextAnchor alignment)
    {
        return CreateText(name, parent, new Vector2(0f, y), new Vector2(320f, 52f), fontSize, alignment, Color.white);
    }

    private GameObject CreatePanel(
        string name,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 anchoredPosition,
        Vector2 sizeDelta,
        Color backgroundColor)
    {
        GameObject panel = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panel.transform.SetParent(parent, false);

        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = sizeDelta;

        Image image = panel.GetComponent<Image>();
        image.color = backgroundColor;

        return panel;
    }

    private Component CreateText(
        string name,
        Transform parent,
        Vector2 anchoredPosition,
        Vector2 sizeDelta,
        int fontSize,
        TextAnchor alignment,
        Color color)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        textObject.transform.SetParent(parent, false);

        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = sizeDelta;

        Text text = textObject.GetComponent<Text>();
        text.font = runtimeFont;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = color;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;

        return text;
    }

    private Button CreateButton(
        string name,
        Transform parent,
        string label,
        Vector2 anchoredPosition,
        Vector2 sizeDelta)
    {
        GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);

        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = sizeDelta;

        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.82f, 0.74f, 0.52f, 0.92f);

        Button button = buttonObject.GetComponent<Button>();

        Component labelText = CreateText("Label", buttonObject.transform, Vector2.zero, sizeDelta, 22, TextAnchor.MiddleCenter, Color.black);
        SetTextValue(labelText, label, "RuntimeButtonLabel");
        return button;
    }

    private Font LoadRuntimeFont()
    {
        Font font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        if (font != null)
        {
            return font;
        }

        return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    private void CacheEndingCardState()
    {
        if (endingCardRect == null && endingCardRoot != null)
        {
            endingCardRect = endingCardRoot.GetComponent<RectTransform>();
        }

        if (endingCardRect != null)
        {
            endingCardBaseRotation = endingCardRect.localRotation;
        }
    }

    private void ResetEndingCardRotation()
    {
        if (endingCardRect == null)
        {
            return;
        }

        endingCardRect.localRotation = endingCardBaseRotation;
    }

    private void BindButtons()
    {
        BindButton(artworkCloseButton, CloseArtworkDetail);
        BindButton(curatorCloseButton, HideCuratorCaption);
        BindButton(comparisonCloseButton, CloseComparisonPanel);
        BindButton(replayButton, OnReplayButtonClicked);
        BindButton(endingCloseButton, CloseEndingCard);
    }

    private void BindButton(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null)
        {
            return;
        }

        button.onClick.RemoveListener(action);
        button.onClick.AddListener(action);
    }

    private void SetTextValue(Component target, string value, string fieldName)
    {
        if (target == null)
        {
            LogDebug($"{fieldName} is not assigned. Fallback text: {value}");
            return;
        }

        PropertyInfo property = target.GetType().GetProperty("text", BindingFlags.Instance | BindingFlags.Public);
        if (property != null && property.CanWrite && property.PropertyType == typeof(string))
        {
            property.SetValue(target, value);
            return;
        }

        FieldInfo field = target.GetType().GetField("text", BindingFlags.Instance | BindingFlags.Public);
        if (field != null && field.FieldType == typeof(string))
        {
            field.SetValue(target, value);
            return;
        }

        LogDebug($"{fieldName} on {target.GetType().Name} does not expose a writable text string.");
    }

    private void SetGameObjectActive(GameObject target, bool shouldBeActive)
    {
        if (target == null)
        {
            return;
        }

        if (target.activeSelf == shouldBeActive)
        {
            return;
        }

        target.SetActive(shouldBeActive);
    }

    private void LogDebug(string message)
    {
        if (!enableDebugLogs)
        {
            return;
        }

        Debug.Log($"[CS_ExhibitUIController] {message}");
    }
}
