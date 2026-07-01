using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CS_MiniMapController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RectTransform miniMapRoot;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private RectTransform playerMarker;
    [SerializeField] private RectTransform spotDotPrefab;
    [SerializeField] private Transform dotContainer;
    [SerializeField] private Text currentSectionLabel;
    [SerializeField] private CS_ExhibitFlowController flowController;

    [Header("Spot Sources")]
    [SerializeField] private bool autoCollectSceneSpots = true;
    [SerializeField] private List<CS_ExhibitSpot> trackedSpots = new List<CS_ExhibitSpot>();
    [SerializeField] private bool includeExitSpot;

    [Header("World Mapping")]
    [SerializeField] private Vector2 worldMin = new Vector2(-40f, -40f);
    [SerializeField] private Vector2 worldMax = new Vector2(40f, 40f);
    [SerializeField] private bool invertMapY;

    [Header("Visuals")]
    [SerializeField] private Color incompleteColor = new Color(0.86f, 0.78f, 0.44f, 1f);
    [SerializeField] private Color completedColor = new Color(0.35f, 0.82f, 0.47f, 1f);
    [SerializeField] private Color currentSectionColor = new Color(0.94f, 0.58f, 0.22f, 1f);
    [SerializeField] private Color inactiveSectionColor = Color.white;
    [SerializeField] private Vector2 spotDotSize = new Vector2(14f, 14f);
    [SerializeField] private Vector2 playerMarkerSize = new Vector2(18f, 18f);

    [Header("Debug")]
    [SerializeField] private bool enableDebugLogs;

    private readonly Dictionary<CS_ExhibitSpot, RectTransform> spotDots = new Dictionary<CS_ExhibitSpot, RectTransform>();
    private readonly List<CS_ExhibitSpot> cachedVisibleSpots = new List<CS_ExhibitSpot>();
    private bool hasCollectedSceneSpots;

    private void Awake()
    {
        TryAssignReferences();
        RefreshSpotCache();
        EnsureDotContainer();
        EnsurePlayerMarker();
        RebuildSpotDots();
        RefreshMiniMap();
    }

    private void Start()
    {
        TryAssignReferences();
        RefreshMiniMap();
    }

    private void LateUpdate()
    {
        TryAssignReferences();
        RefreshMiniMap();
    }

    private void OnValidate()
    {
        if (Application.isPlaying)
        {
            return;
        }

        if (worldMax.x < worldMin.x)
        {
            worldMax.x = worldMin.x;
        }

        if (worldMax.y < worldMin.y)
        {
            worldMax.y = worldMin.y;
        }
    }

    private void RefreshMiniMap()
    {
        if (miniMapRoot == null)
        {
            return;
        }

        RefreshSpotCache();
        EnsureDotContainer();
        EnsurePlayerMarker();
        SyncSpotDots();
        UpdatePlayerMarkerPosition();
        UpdateSpotDots();
        UpdateCurrentSectionLabel();
    }

    private void TryAssignReferences()
    {
        if (flowController == null)
        {
            flowController = FindFirstObjectByType<CS_ExhibitFlowController>();
        }

        if (playerTransform == null)
        {
            CS_PlayerController playerController = FindFirstObjectByType<CS_PlayerController>();
            if (playerController != null)
            {
                playerTransform = playerController.transform;
            }
        }
    }

    private void RefreshSpotCache()
    {
        if ((autoCollectSceneSpots && !hasCollectedSceneSpots) || trackedSpots.Count == 0)
        {
            trackedSpots.Clear();

            CS_ExhibitSpot[] sceneSpots = FindObjectsByType<CS_ExhibitSpot>(FindObjectsInactive.Include);
            for (int i = 0; i < sceneSpots.Length; i++)
            {
                CS_ExhibitSpot spot = sceneSpots[i];
                if (spot == null || !spot.gameObject.scene.IsValid())
                {
                    continue;
                }

                trackedSpots.Add(spot);
            }

            hasCollectedSceneSpots = true;
        }

        cachedVisibleSpots.Clear();
        for (int i = 0; i < trackedSpots.Count; i++)
        {
            CS_ExhibitSpot spot = trackedSpots[i];
            if (spot == null)
            {
                continue;
            }

            if (!includeExitSpot && spot.SpotType == CS_ExhibitSpotType.Exit)
            {
                continue;
            }

            cachedVisibleSpots.Add(spot);
        }
    }

    private void EnsureDotContainer()
    {
        if (dotContainer != null)
        {
            return;
        }

        dotContainer = miniMapRoot;
    }

    private void EnsurePlayerMarker()
    {
        if (playerMarker == null)
        {
            playerMarker = CreateRuntimeMarker("PlayerMarker", currentSectionColor, playerMarkerSize);
            LogDebug("Created runtime player marker.");
        }

        if (playerMarker == null)
        {
            return;
        }

        playerMarker.SetParent(dotContainer, false);
        playerMarker.SetAsLastSibling();
        playerMarker.sizeDelta = playerMarkerSize;
    }

    private void RebuildSpotDots()
    {
        ClearMissingDots();

        for (int i = 0; i < cachedVisibleSpots.Count; i++)
        {
            CS_ExhibitSpot spot = cachedVisibleSpots[i];
            if (spot != null && !spotDots.ContainsKey(spot))
            {
                spotDots.Add(spot, CreateSpotDot(spot));
            }
        }
    }

    private void SyncSpotDots()
    {
        ClearMissingDots();
        RebuildSpotDots();
    }

    private void ClearMissingDots()
    {
        List<CS_ExhibitSpot> removeTargets = null;

        foreach (KeyValuePair<CS_ExhibitSpot, RectTransform> pair in spotDots)
        {
            bool shouldRemove = pair.Key == null || !cachedVisibleSpots.Contains(pair.Key);
            if (!shouldRemove)
            {
                continue;
            }

            if (pair.Value != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(pair.Value.gameObject);
                }
                else
                {
                    DestroyImmediate(pair.Value.gameObject);
                }
            }

            removeTargets ??= new List<CS_ExhibitSpot>();
            removeTargets.Add(pair.Key);
        }

        if (removeTargets == null)
        {
            return;
        }

        for (int i = 0; i < removeTargets.Count; i++)
        {
            spotDots.Remove(removeTargets[i]);
        }
    }

    private void UpdatePlayerMarkerPosition()
    {
        if (playerMarker == null || playerTransform == null)
        {
            return;
        }

        playerMarker.anchoredPosition = GetAnchoredPosition(playerTransform.position);
    }

    private void UpdateSpotDots()
    {
        int currentSectionIndex = flowController != null ? flowController.GetCurrentSectionIndex() : 0;

        foreach (KeyValuePair<CS_ExhibitSpot, RectTransform> pair in spotDots)
        {
            CS_ExhibitSpot spot = pair.Key;
            RectTransform dot = pair.Value;
            if (spot == null || dot == null)
            {
                continue;
            }

            dot.anchoredPosition = GetAnchoredPosition(spot.GetMiniMapAnchor().position);
            dot.sizeDelta = spotDotSize;
            dot.localScale = spot.SectionIndex == currentSectionIndex ? Vector3.one * 1.15f : Vector3.one;

            Image image = dot.GetComponent<Image>();
            if (image == null)
            {
                continue;
            }

            image.color = ResolveSpotColor(spot, currentSectionIndex);
        }
    }

    private void UpdateCurrentSectionLabel()
    {
        if (currentSectionLabel == null)
        {
            return;
        }

        int currentSectionIndex = flowController != null ? flowController.GetCurrentSectionIndex() : 0;
        currentSectionLabel.text = BuildSectionLabel(currentSectionIndex);
        currentSectionLabel.color = currentSectionIndex > 0 ? currentSectionColor : inactiveSectionColor;
    }

    private RectTransform CreateSpotDot(CS_ExhibitSpot spot)
    {
        RectTransform dot = null;

        if (spotDotPrefab != null)
        {
            dot = Instantiate(spotDotPrefab, dotContainer);
            dot.name = $"{spot.name}_MiniMapDot";
        }
        else
        {
            dot = CreateRuntimeMarker($"{spot.name}_MiniMapDot", incompleteColor, spotDotSize);
        }

        if (dot != null)
        {
            dot.SetParent(dotContainer, false);
            dot.sizeDelta = spotDotSize;
        }

        return dot;
    }

    private RectTransform CreateRuntimeMarker(string markerName, Color markerColor, Vector2 size)
    {
        if (miniMapRoot == null)
        {
            return null;
        }

        GameObject markerObject = new GameObject(markerName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform markerRect = markerObject.GetComponent<RectTransform>();
        markerRect.SetParent(dotContainer != null ? dotContainer : miniMapRoot, false);
        markerRect.anchorMin = new Vector2(0.5f, 0.5f);
        markerRect.anchorMax = new Vector2(0.5f, 0.5f);
        markerRect.pivot = new Vector2(0.5f, 0.5f);
        markerRect.sizeDelta = size;

        Image image = markerObject.GetComponent<Image>();
        image.color = markerColor;
        image.raycastTarget = false;

        return markerRect;
    }

    private Vector2 GetAnchoredPosition(Vector3 worldPosition)
    {
        float normalizedX = Normalize(worldPosition.x, worldMin.x, worldMax.x);
        float normalizedY = Normalize(worldPosition.z, worldMin.y, worldMax.y);
        if (invertMapY)
        {
            normalizedY = 1f - normalizedY;
        }

        Rect rect = miniMapRoot.rect;
        float anchoredX = Mathf.Lerp(-rect.width * 0.5f, rect.width * 0.5f, normalizedX);
        float anchoredY = Mathf.Lerp(-rect.height * 0.5f, rect.height * 0.5f, normalizedY);
        return new Vector2(anchoredX, anchoredY);
    }

    private float Normalize(float value, float min, float max)
    {
        if (Mathf.Approximately(min, max))
        {
            return 0.5f;
        }

        return Mathf.Clamp01((value - min) / (max - min));
    }

    private Color ResolveSpotColor(CS_ExhibitSpot spot, int currentSectionIndex)
    {
        bool isCompleted = flowController != null && flowController.IsSpotCompleted(spot.SpotId);
        if (spot.SectionIndex == currentSectionIndex && !isCompleted)
        {
            return currentSectionColor;
        }

        return isCompleted ? completedColor : incompleteColor;
    }

    private string BuildSectionLabel(int currentSectionIndex)
    {
        switch (currentSectionIndex)
        {
            case 1:
            case 2:
            case 3:
                return $"현재 구역: {currentSectionIndex}관";
            case 4:
                return "현재 구역: 비교 아카이브";
            case 5:
                return "현재 구역: 엔딩 동선";
            default:
                return "현재 구역: 로비";
        }
    }

    private void LogDebug(string message)
    {
        if (!enableDebugLogs)
        {
            return;
        }

        Debug.Log($"[CS_MiniMapController] {message}");
    }
}
