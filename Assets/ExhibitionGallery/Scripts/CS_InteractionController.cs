using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public class CS_InteractionController : MonoBehaviour
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
    private static readonly string[] FrontReferenceNameHints =
        { "front", "canvas", "art", "picture", "main", "quad", "plane", "frame" };

    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private CS_ExhibitFlowController flowController;
    [SerializeField] private MonoBehaviour exhibitUIController;

    [Header("Detection")]
    [SerializeField] private float interactionDistance = 5f;
    [SerializeField] private float interactionRadius = 0.2f;
    [SerializeField] private float proximityInteractionDistance = 3f;
    [SerializeField] private float proximityViewDotThreshold = -0.15f;
    [SerializeField] private float targetedArtworkInteractionRadius = 2f;
    [SerializeField] private float targetedArtworkWidthPadding = 0.75f;
    [SerializeField] private bool requireFrontSideForProximityPrompt = false;
    [SerializeField] private LayerMask interactionMask = ~0;

    [Header("Prototype Scope")]
    [SerializeField] private string[] targetedSpotIds = { "spot_a1", "spot_a2", "spot_a3" };

    [Header("Prompt Text")]
    [SerializeField] private string artworkPrompt = "Press E to view details";
    [SerializeField] private string curatorPrompt = "Press E to hear curator";
    [SerializeField] private string exitPrompt = "Press E to exit exhibition";
    [SerializeField] private string compareSuffixPrompt = " | Tab: Compare";
    [SerializeField] private string guidancePrompt = "Press Q for guidance";

    [Header("Focus Feedback")]
    [SerializeField] private float promptRefreshInterval = 0.15f;
    [SerializeField] private bool enableFocusHighlight = false;
    [SerializeField] private Color focusHighlightColor = new Color(1f, 0.92f, 0.55f, 1f);
    [SerializeField] private float focusEmissionStrength = 0.6f;

    [Header("Debug")]
    [SerializeField] private bool enableDebugLogs = true;

    private readonly List<CS_ExhibitSpot> cachedSpots = new List<CS_ExhibitSpot>();
    private readonly Dictionary<Renderer, MaterialPropertyBlock> cachedHighlightBlocks = new Dictionary<Renderer, MaterialPropertyBlock>();
    private CS_ExhibitSpot currentFocusedSpot;
    private CS_ExhibitSpot lastLoggedTargetedSpot;
    private float lastPromptRefreshTime = float.MinValue;
    private bool wasUiModalOpen;

    private void Awake()
    {
        TryAssignReferences();
        RefreshSpotCache();
    }

    private void Update()
    {
        TryAssignReferences();

        bool isUiModalOpen = IsUiModalOpen();
        if (isUiModalOpen)
        {
            TryInvokeUiMethod("HideInteractionPrompt");
            wasUiModalOpen = true;
            return;
        }

        UpdateFocusedSpot();
        RefreshFocusedFeedback();
        HandleInput();
    }

    private void OnDisable()
    {
        ClearFocusHighlight();
        TryInvokeUiMethod("HideInteractionPrompt");
        wasUiModalOpen = false;
    }

    private void UpdateFocusedSpot()
    {
        CS_ExhibitSpot nextSpot = DetectFocusedSpot();
        if (nextSpot == currentFocusedSpot)
        {
            return;
        }

        currentFocusedSpot = nextSpot;
        LogFocusChange(currentFocusedSpot);
        ApplyFocusHighlight(currentFocusedSpot);
        UpdateInteractionPrompt(true);
    }

    private void RefreshFocusedFeedback()
    {
        if (currentFocusedSpot == null)
        {
            return;
        }

        bool promptShouldRefresh = wasUiModalOpen;
        promptShouldRefresh |= Time.unscaledTime >= lastPromptRefreshTime + promptRefreshInterval;

        if (promptShouldRefresh)
        {
            UpdateInteractionPrompt(true);
        }

        wasUiModalOpen = false;
    }

    private CS_ExhibitSpot DetectFocusedSpot()
    {
        CS_ExhibitSpot targetedSpot = DetectTargetedSpotFromProximity();
        if (targetedSpot != null)
        {
            return targetedSpot;
        }

        CS_ExhibitSpot raycastSpot = DetectFocusedSpotFromView();
        if (raycastSpot != null)
        {
            return IsSupportedPrototypeSpot(raycastSpot) ? raycastSpot : null;
        }

        CS_ExhibitSpot proximitySpot = DetectFocusedSpotFromProximity();
        return IsSupportedPrototypeSpot(proximitySpot) ? proximitySpot : null;
    }

    private CS_ExhibitSpot DetectTargetedSpotFromProximity()
    {
        if (playerTransform == null)
        {
            return null;
        }

        RefreshSpotCache();

        CS_ExhibitSpot bestSpot = null;
        float bestDistance = float.MaxValue;
        Vector3 playerPosition = playerTransform.position;

        for (int i = 0; i < cachedSpots.Count; i++)
        {
            CS_ExhibitSpot spot = cachedSpots[i];
            if (!IsSupportedPrototypeSpot(spot))
            {
                continue;
            }

            if (!TryGetPrototypeArtworkFrontDistance(spot, out float distance, out _))
            {
                continue;
            }
            if (distance > targetedArtworkInteractionRadius || distance >= bestDistance)
            {
                continue;
            }

            bestDistance = distance;
            bestSpot = spot;
        }

        LogTargetedRangeState(bestSpot, bestDistance);
        return bestSpot;
    }

    // Check the object directly in front of the camera first.
    private CS_ExhibitSpot DetectFocusedSpotFromView()
    {
        if (playerCamera == null)
        {
            return null;
        }

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        if (!Physics.SphereCast(
                ray,
                interactionRadius,
                out RaycastHit hit,
                interactionDistance,
                interactionMask,
                QueryTriggerInteraction.Collide))
        {
            return null;
        }

        CS_ExhibitSpot spot = hit.collider.GetComponentInParent<CS_ExhibitSpot>();
        if (IsSupportedPrototypeSpot(spot) &&
            !TryGetPrototypeArtworkFrontDistance(spot, out _, out _))
        {
            return null;
        }

        return spot;
    }

    // Fall back to the nearest spot around the player so interaction works near artworks too.
    private CS_ExhibitSpot DetectFocusedSpotFromProximity()
    {
        if (playerTransform == null)
        {
            return null;
        }

        RefreshSpotCache();

        CS_ExhibitSpot bestSpot = null;
        float bestScore = float.MaxValue;
        Vector3 playerPosition = playerTransform.position;
        Vector3 viewForward = playerCamera != null ? playerCamera.transform.forward : playerTransform.forward;
        viewForward.y = 0f;
        if (viewForward.sqrMagnitude > 0.0001f)
        {
            viewForward.Normalize();
        }

        for (int i = 0; i < cachedSpots.Count; i++)
        {
            CS_ExhibitSpot spot = cachedSpots[i];
            if (spot == null || !spot.IsInteractionSpot())
            {
                continue;
            }

            Transform anchor = spot.GetMiniMapAnchor();
            if (anchor == null)
            {
                continue;
            }

            Vector3 toSpot = anchor.position - playerPosition;
            toSpot.y = 0f;

            float distance = toSpot.magnitude;
            if (distance > proximityInteractionDistance)
            {
                continue;
            }

            if (requireFrontSideForProximityPrompt &&
                IsSupportedPrototypeSpot(spot) &&
                !TryGetPrototypeArtworkFrontDistance(spot, out _, out _))
            {
                continue;
            }

            Vector3 spotDirection = distance > 0.0001f ? toSpot / distance : viewForward;
            float facingDot = viewForward.sqrMagnitude > 0.0001f ? Vector3.Dot(viewForward, spotDirection) : 1f;
            if (facingDot < proximityViewDotThreshold)
            {
                continue;
            }

            float score = distance - (facingDot * 0.35f);
            if (score >= bestScore)
            {
                continue;
            }

            bestScore = score;
            bestSpot = spot;
        }

        return bestSpot;
    }

    private void HandleInput()
    {
        if (Input.GetKeyDown(KeyCode.E))
        {
            HandlePrimaryInteraction();
        }

        if (Input.GetKeyDown(KeyCode.Tab))
        {
            HandleComparisonRequest();
        }

        if (Input.GetKeyDown(KeyCode.Q))
        {
            HandleGuidanceRequest();
        }
    }

    private void HandlePrimaryInteraction()
    {
        if (currentFocusedSpot == null)
        {
            LogDebug("E pressed, but no focused prototype artwork was in range.");
            return;
        }

        LogDebug(
            $"E pressed on focused spot | SpotId: {currentFocusedSpot.SpotId}, " +
            $"Title: {currentFocusedSpot.Title}, Type: {currentFocusedSpot.SpotType}");

        switch (currentFocusedSpot.SpotType)
        {
            case CS_ExhibitSpotType.PrimaryArtwork:
            case CS_ExhibitSpotType.SupportingArtwork:
                ShowArtworkDetail(currentFocusedSpot);
                MarkSpotCompleted(currentFocusedSpot);
                break;

            case CS_ExhibitSpotType.CuratorFocus:
                ShowCuratorCaption(currentFocusedSpot);
                MarkSpotCompleted(currentFocusedSpot);
                break;

            case CS_ExhibitSpotType.Exit:
                HandleExitInteraction(currentFocusedSpot);
                break;
        }
    }

    private void HandleComparisonRequest()
    {
        int sectionIndex = GetComparisonSectionIndex();
        if (sectionIndex < 1 || sectionIndex > 3)
        {
            LogDebug("Comparison skipped because the current section does not support it.");
            return;
        }

        if (!TryGetComparisonPair(sectionIndex, out CS_ExhibitSpot leftSpot, out CS_ExhibitSpot rightSpot))
        {
            LogDebug($"Comparison skipped because section {sectionIndex} does not have two spots.");
            return;
        }

        if (TryInvokeUiMethod("ShowComparisonPanel", leftSpot, rightSpot))
        {
            return;
        }

        Debug.Log(
            $"[CS_InteractionController] Comparison requested | " +
            $"Section: {sectionIndex}, Left: {leftSpot.Title}, Right: {rightSpot.Title}");
    }

    private void HandleGuidanceRequest()
    {
        if (flowController == null)
        {
            LogDebug("Guidance skipped because Flow Controller is not assigned.");
            return;
        }

        CS_ExhibitSpot objectiveSpot = flowController.GetCurrentObjectiveSpot();
        Transform objectiveTarget = flowController.GetCurrentObjectiveTransform();

        if (objectiveSpot != null && TryInvokeUiMethod("ShowGuidance", objectiveSpot))
        {
            return;
        }

        if (objectiveSpot != null)
        {
            Debug.Log(
                $"[CS_InteractionController] Guidance requested | " +
                $"Objective: {objectiveSpot.SpotId}, Title: {objectiveSpot.Title}");
            return;
        }

        if (objectiveTarget != null)
        {
            Debug.Log(
                $"[CS_InteractionController] Guidance requested | " +
                $"Target Position: {objectiveTarget.position}");
            return;
        }

        LogDebug("Guidance skipped because no current objective target was available.");
    }

    private void HandleExitInteraction(CS_ExhibitSpot exitSpot)
    {
        if (flowController != null && flowController.GetCurrentSectionIndex() < 5)
        {
            Debug.Log("[CS_InteractionController] Exit is still locked. Complete the current objective first.");
            return;
        }

        MarkSpotCompleted(exitSpot);

        if (TryInvokeUiMethod("ShowEndingCard"))
        {
            return;
        }

        Debug.Log("[CS_InteractionController] Exit interaction requested.");
    }

    private void ShowArtworkDetail(CS_ExhibitSpot spot)
    {
        if (TryInvokeUiMethod("ShowArtworkDetail", spot))
        {
            return;
        }

        Debug.Log(
            $"[CS_InteractionController] Artwork detail requested | " +
            $"Spot: {spot.SpotId}, Title: {spot.Title}, Artist: {spot.Artist}, Year: {spot.Year}");
    }

    private void ShowCuratorCaption(CS_ExhibitSpot spot)
    {
        if (TryInvokeUiMethod("ShowCuratorCaption", spot))
        {
            return;
        }

        Debug.Log(
            $"[CS_InteractionController] Curator caption requested | " +
            $"Spot: {spot.SpotId}, Caption: {spot.CuratorCaptionText}");
    }

    private void MarkSpotCompleted(CS_ExhibitSpot spot)
    {
        if (flowController == null || spot == null)
        {
            return;
        }

        flowController.MarkSpotCompleted(spot.SpotId);
    }

    private void UpdateInteractionPrompt(bool forceRefresh = false)
    {
        if (currentFocusedSpot == null)
        {
            TryInvokeUiMethod("HideInteractionPrompt");
            return;
        }

        if (!forceRefresh && Time.unscaledTime < lastPromptRefreshTime + promptRefreshInterval)
        {
            return;
        }

        string prompt = BuildPromptForSpot(currentFocusedSpot);
        string caption = currentFocusedSpot.Title;
        if (TryInvokeUiMethod("ShowInteractionPrompt", caption, prompt))
        {
            lastPromptRefreshTime = Time.unscaledTime;
            return;
        }

        if (TryInvokeUiMethod("ShowInteractionPrompt", $"{caption}\n{prompt}"))
        {
            lastPromptRefreshTime = Time.unscaledTime;
            return;
        }

        lastPromptRefreshTime = Time.unscaledTime;
        LogDebug($"Prompt: {caption} | {prompt}");
    }

    private string BuildPromptForSpot(CS_ExhibitSpot spot)
    {
        string prompt = spot.SpotType switch
        {
            CS_ExhibitSpotType.CuratorFocus => curatorPrompt,
            CS_ExhibitSpotType.Exit => exitPrompt,
            _ => artworkPrompt
        };

        int sectionIndex = GetComparisonSectionIndex();
        if (spot.SpotType != CS_ExhibitSpotType.Exit &&
            spot.SpotType != CS_ExhibitSpotType.CuratorFocus &&
            sectionIndex >= 1 &&
            sectionIndex <= 3 &&
            TryGetComparisonPair(sectionIndex, out _, out _))
        {
            prompt += compareSuffixPrompt;
        }

        if (!string.IsNullOrWhiteSpace(guidancePrompt))
        {
            prompt += $" | {guidancePrompt}";
        }

        return prompt;
    }

    private int GetComparisonSectionIndex()
    {
        if (flowController != null)
        {
            return flowController.GetCurrentSectionIndex();
        }

        return currentFocusedSpot != null ? currentFocusedSpot.SectionIndex : 0;
    }

    private bool TryGetComparisonPair(int sectionIndex, out CS_ExhibitSpot leftSpot, out CS_ExhibitSpot rightSpot)
    {
        leftSpot = null;
        rightSpot = null;

        RefreshSpotCache();

        List<CS_ExhibitSpot> sectionSpots = new List<CS_ExhibitSpot>();
        for (int i = 0; i < cachedSpots.Count; i++)
        {
            CS_ExhibitSpot spot = cachedSpots[i];
            if (spot == null || !spot.IsInteractionSpot() || spot.SectionIndex != sectionIndex)
            {
                continue;
            }

            sectionSpots.Add(spot);
        }

        sectionSpots.Sort(CompareSpotsForComparison);
        if (sectionSpots.Count < 2)
        {
            return false;
        }

        leftSpot = sectionSpots[0];
        rightSpot = sectionSpots[1];
        return true;
    }

    private int CompareSpotsForComparison(CS_ExhibitSpot left, CS_ExhibitSpot right)
    {
        if (left == right)
        {
            return 0;
        }

        if (left == null)
        {
            return 1;
        }

        if (right == null)
        {
            return -1;
        }

        int primaryCompare = right.IsPrimarySpot.CompareTo(left.IsPrimarySpot);
        if (primaryCompare != 0)
        {
            return primaryCompare;
        }

        return string.Compare(left.SpotId, right.SpotId, StringComparison.Ordinal);
    }

    private void RefreshSpotCache()
    {
        cachedSpots.Clear();

        CS_ExhibitSpot[] sceneSpots = FindObjectsByType<CS_ExhibitSpot>(FindObjectsInactive.Include);
        for (int i = 0; i < sceneSpots.Length; i++)
        {
            CS_ExhibitSpot spot = sceneSpots[i];
            if (spot == null || !spot.gameObject.scene.IsValid())
            {
                continue;
            }

            cachedSpots.Add(spot);
        }
    }

    private bool IsSupportedPrototypeSpot(CS_ExhibitSpot spot)
    {
        if (spot == null || string.IsNullOrWhiteSpace(spot.SpotId) || targetedSpotIds == null)
        {
            return false;
        }

        for (int i = 0; i < targetedSpotIds.Length; i++)
        {
            if (string.Equals(spot.SpotId, targetedSpotIds[i], StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private bool TryGetPrototypeArtworkFrontDistance(
        CS_ExhibitSpot spot,
        out float planarDistance,
        out float forwardDistance)
    {
        planarDistance = float.MaxValue;
        forwardDistance = float.MaxValue;

        if (spot == null || playerTransform == null)
        {
            return false;
        }

        Transform frontReference = ResolveArtworkFrontReference(spot);
        if (frontReference == null)
        {
            return false;
        }

        Vector3 frontForward = frontReference.forward;
        frontForward.y = 0f;
        if (frontForward.sqrMagnitude <= 0.0001f)
        {
            frontForward = spot.transform.forward;
            frontForward.y = 0f;
        }

        if (frontForward.sqrMagnitude <= 0.0001f)
        {
            return false;
        }

        frontForward.Normalize();

        Vector3 toPlayer = playerTransform.position - frontReference.position;
        toPlayer.y = 0f;
        planarDistance = toPlayer.magnitude;
        if (planarDistance > targetedArtworkInteractionRadius + targetedArtworkWidthPadding)
        {
            return false;
        }

        forwardDistance = Vector3.Dot(frontForward, toPlayer);
        if (forwardDistance < 0f || forwardDistance > targetedArtworkInteractionRadius)
        {
            return false;
        }

        Vector3 lateralAxis = Vector3.Cross(Vector3.up, frontForward);
        if (lateralAxis.sqrMagnitude <= 0.0001f)
        {
            return false;
        }

        lateralAxis.Normalize();
        float lateralDistance = Mathf.Abs(Vector3.Dot(lateralAxis, toPlayer));
        float allowedHalfWidth = GetAllowedFrontHalfWidth(spot, frontReference);
        return lateralDistance <= allowedHalfWidth + targetedArtworkWidthPadding;
    }

    private float GetAllowedFrontHalfWidth(CS_ExhibitSpot spot, Transform frontReference)
    {
        if (spot == null || frontReference == null)
        {
            return 0.75f;
        }

        if (!TryGetSpotBounds(spot, out Bounds spotBounds))
        {
            return 0.75f;
        }

        Vector3 localExtents = frontReference.InverseTransformVector(spotBounds.extents);
        float widthFromBounds = Mathf.Max(Mathf.Abs(localExtents.x), Mathf.Abs(localExtents.z));
        return Mathf.Max(0.75f, widthFromBounds);
    }

    private bool TryGetSpotBounds(CS_ExhibitSpot spot, out Bounds spotBounds)
    {
        Collider[] colliders = spot.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
        {
            Collider collider = colliders[i];
            if (collider == null || !collider.enabled)
            {
                continue;
            }

            spotBounds = collider.bounds;
            for (int j = i + 1; j < colliders.Length; j++)
            {
                Collider nextCollider = colliders[j];
                if (nextCollider != null && nextCollider.enabled)
                {
                    spotBounds.Encapsulate(nextCollider.bounds);
                }
            }

            return true;
        }

        Renderer[] renderers = spot.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer renderer = renderers[i];
            if (renderer == null || !renderer.enabled)
            {
                continue;
            }

            spotBounds = renderer.bounds;
            for (int j = i + 1; j < renderers.Length; j++)
            {
                Renderer nextRenderer = renderers[j];
                if (nextRenderer != null && nextRenderer.enabled)
                {
                    spotBounds.Encapsulate(nextRenderer.bounds);
                }
            }

            return true;
        }

        spotBounds = default;
        return false;
    }

    private Transform ResolveArtworkFrontReference(CS_ExhibitSpot spot)
    {
        if (spot == null)
        {
            return null;
        }

        Transform bestMatch = null;
        int bestScore = int.MinValue;
        Transform[] childTransforms = spot.GetComponentsInChildren<Transform>(true);

        for (int i = 0; i < childTransforms.Length; i++)
        {
            Transform child = childTransforms[i];
            if (child == null)
            {
                continue;
            }

            int candidateScore = GetFrontReferenceScore(child);
            if (candidateScore <= bestScore)
            {
                continue;
            }

            bestScore = candidateScore;
            bestMatch = child;
        }

        if (bestMatch != null)
        {
            return bestMatch;
        }

        Transform anchor = spot.GetMiniMapAnchor();
        return anchor != null ? anchor : spot.transform;
    }

    private int GetFrontReferenceScore(Transform candidate)
    {
        if (candidate == null)
        {
            return int.MinValue;
        }

        string candidateName = candidate.name;
        if (string.IsNullOrWhiteSpace(candidateName))
        {
            return candidate == candidate.root ? 0 : 1;
        }

        string normalizedName = candidateName.ToLowerInvariant();
        if (normalizedName.Contains("back"))
        {
            return int.MinValue + 1;
        }

        int score = candidate == candidate.root ? 0 : 1;
        for (int i = 0; i < FrontReferenceNameHints.Length; i++)
        {
            if (!normalizedName.Contains(FrontReferenceNameHints[i]))
            {
                continue;
            }

            score += 10 - i;
        }

        return score;
    }

    private void ApplyFocusHighlight(CS_ExhibitSpot focusedSpot)
    {
        ClearFocusHighlight();

        if (!enableFocusHighlight || focusedSpot == null)
        {
            return;
        }

        Renderer[] renderers = focusedSpot.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer targetRenderer = renderers[i];
            if (targetRenderer == null)
            {
                continue;
            }

            MaterialPropertyBlock originalBlock = new MaterialPropertyBlock();
            targetRenderer.GetPropertyBlock(originalBlock);
            cachedHighlightBlocks[targetRenderer] = originalBlock;

            MaterialPropertyBlock highlightBlock = new MaterialPropertyBlock();
            targetRenderer.GetPropertyBlock(highlightBlock);
            ApplyHighlightColorOverrides(targetRenderer, highlightBlock);
            targetRenderer.SetPropertyBlock(highlightBlock);
        }
    }

    private void ApplyHighlightColorOverrides(Renderer targetRenderer, MaterialPropertyBlock block)
    {
        Material sharedMaterial = targetRenderer.sharedMaterial;
        if (sharedMaterial == null)
        {
            return;
        }

        if (sharedMaterial.HasProperty(BaseColorId))
        {
            block.SetColor(BaseColorId, focusHighlightColor);
        }

        if (sharedMaterial.HasProperty(ColorId))
        {
            block.SetColor(ColorId, focusHighlightColor);
        }

        if (sharedMaterial.HasProperty(EmissionColorId))
        {
            block.SetColor(EmissionColorId, focusHighlightColor * focusEmissionStrength);
        }
    }

    private void ClearFocusHighlight()
    {
        foreach (KeyValuePair<Renderer, MaterialPropertyBlock> entry in cachedHighlightBlocks)
        {
            if (entry.Key == null)
            {
                continue;
            }

            entry.Key.SetPropertyBlock(entry.Value);
        }

        cachedHighlightBlocks.Clear();
    }

    private void TryAssignReferences()
    {
        if (playerCamera == null && Camera.main != null)
        {
            playerCamera = Camera.main;
        }

        if (playerTransform == null)
        {
            CS_PlayerController playerController = FindAnyObjectByType<CS_PlayerController>();
            if (playerController != null)
            {
                playerTransform = playerController.transform;
            }
        }

        if (flowController == null)
        {
            flowController = FindAnyObjectByType<CS_ExhibitFlowController>();
        }

        if (exhibitUIController == null)
        {
            CS_ExhibitUIController uiController = FindAnyObjectByType<CS_ExhibitUIController>();
            if (uiController == null)
            {
                GameObject runtimeUiControllerObject = new GameObject("CS_ExhibitUIController_Runtime");
                uiController = runtimeUiControllerObject.AddComponent<CS_ExhibitUIController>();
            }

            exhibitUIController = uiController;
        }
    }

    private bool TryInvokeUiMethod(string methodName, params object[] args)
    {
        if (exhibitUIController == null)
        {
            return false;
        }

        MethodInfo method = FindCompatibleUiMethod(methodName, args);
        if (method == null)
        {
            return false;
        }

        method.Invoke(exhibitUIController, args);
        return true;
    }

    private bool IsUiModalOpen()
    {
        if (exhibitUIController == null)
        {
            return false;
        }

        PropertyInfo property = exhibitUIController.GetType().GetProperty(
            "IsModalOpen",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        if (property == null || property.PropertyType != typeof(bool))
        {
            return false;
        }

        object value = property.GetValue(exhibitUIController);
        return value is bool isOpen && isOpen;
    }

    private MethodInfo FindCompatibleUiMethod(string methodName, object[] args)
    {
        BindingFlags bindingFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        MethodInfo[] methods = exhibitUIController.GetType().GetMethods(bindingFlags);

        for (int i = 0; i < methods.Length; i++)
        {
            MethodInfo method = methods[i];
            if (!string.Equals(method.Name, methodName, StringComparison.Ordinal))
            {
                continue;
            }

            ParameterInfo[] parameters = method.GetParameters();
            if (parameters.Length != args.Length)
            {
                continue;
            }

            bool isCompatible = true;
            for (int j = 0; j < parameters.Length; j++)
            {
                if (!IsArgumentCompatible(parameters[j].ParameterType, args[j]))
                {
                    isCompatible = false;
                    break;
                }
            }

            if (isCompatible)
            {
                return method;
            }
        }

        return null;
    }

    private bool IsArgumentCompatible(Type parameterType, object argument)
    {
        if (argument == null)
        {
            return !parameterType.IsValueType || Nullable.GetUnderlyingType(parameterType) != null;
        }

        return parameterType.IsInstanceOfType(argument);
    }

    private void LogDebug(string message)
    {
        if (!enableDebugLogs)
        {
            return;
        }

        Debug.Log($"[CS_InteractionController] {message}");
    }

    private void LogFocusChange(CS_ExhibitSpot focusedSpot)
    {
        if (!enableDebugLogs)
        {
            return;
        }

        if (focusedSpot == null)
        {
            Debug.Log("[CS_InteractionController] Focus cleared. Player left the prototype interaction range.");
            return;
        }

        Debug.Log(
            $"[CS_InteractionController] Focus changed | SpotId: {focusedSpot.SpotId}, " +
            $"Title: {focusedSpot.Title}, Type: {focusedSpot.SpotType}");
    }

    private void LogTargetedRangeState(CS_ExhibitSpot bestSpot, float bestDistance)
    {
        if (!enableDebugLogs)
        {
            return;
        }

        if (bestSpot == lastLoggedTargetedSpot)
        {
            return;
        }

        lastLoggedTargetedSpot = bestSpot;

        if (bestSpot == null)
        {
            Debug.Log("[CS_InteractionController] No prototype artwork is inside the 2m trigger range.");
            return;
        }

        Debug.Log(
            $"[CS_InteractionController] Prototype trigger detected | SpotId: {bestSpot.SpotId}, " +
            $"Title: {bestSpot.Title}, Distance: {bestDistance:F2}m");
    }
}
