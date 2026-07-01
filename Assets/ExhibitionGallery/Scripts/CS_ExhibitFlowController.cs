using System.Collections.Generic;
using UnityEngine;

public class CS_ExhibitFlowController : MonoBehaviour
{
    [Header("Spot Sources")]
    [SerializeField] private bool autoCollectSceneSpots = true;
    [SerializeField] private List<CS_ExhibitSpot> trackedSpots = new List<CS_ExhibitSpot>();

    [Header("Special Objectives")]
    [SerializeField] private CS_ExhibitSpot archiveSpot;
    [SerializeField] private CS_ExhibitSpot exitSpot;
    [SerializeField] private Transform lobbyObjectiveTarget;
    [SerializeField] private Transform fallbackObjectiveTarget;

    [Header("Debug")]
    [SerializeField] private bool enableDebugLogs;

    private readonly HashSet<string> completedSpotIds = new HashSet<string>();
    private readonly List<CS_ExhibitSpot> primarySpots = new List<CS_ExhibitSpot>();
    private bool hasExitBeenReached;

    private void Awake()
    {
        RefreshSpotCache();
        ResetProgress();
    }

    private void OnValidate()
    {
        if (Application.isPlaying)
        {
            return;
        }

        RefreshSpotCache();
    }

    public void MarkSpotCompleted(string spotId)
    {
        if (string.IsNullOrWhiteSpace(spotId))
        {
            return;
        }

        RefreshSpotCache();

        CS_ExhibitSpot targetSpot = FindSpotById(spotId);
        if (targetSpot == null)
        {
            Debug.LogWarning($"[CS_ExhibitFlowController] Unknown spotId: {spotId}");
            return;
        }

        if (targetSpot == exitSpot && !IsExitUnlocked())
        {
            LogDebug($"Exit remains locked until previous objectives are complete. SpotId: {spotId}");
            return;
        }

        completedSpotIds.Add(targetSpot.SpotId);

        if (targetSpot == exitSpot)
        {
            hasExitBeenReached = true;
        }

        LogDebug(
            $"Completed {targetSpot.SpotId} | " +
            $"CurrentSection: {GetCurrentSectionIndex()}, " +
            $"Primary: {GetCompletedPrimarySpotCount()}/{GetTotalPrimarySpotCount()}, " +
            $"EndingUnlocked: {IsEndingUnlocked()}, EndingReady: {CanShowEnding()}");
    }

    public bool IsSpotCompleted(string spotId)
    {
        if (string.IsNullOrWhiteSpace(spotId))
        {
            return false;
        }

        return completedSpotIds.Contains(spotId);
    }

    public CS_ExhibitSpot GetCurrentObjectiveSpot()
    {
        RefreshSpotCache();

        int currentSectionIndex = GetCurrentSectionIndex();
        if (currentSectionIndex <= 3)
        {
            for (int i = 0; i < primarySpots.Count; i++)
            {
                CS_ExhibitSpot spot = primarySpots[i];
                if (spot == null || spot.SectionIndex != currentSectionIndex)
                {
                    continue;
                }

                if (!IsSpotCompleted(spot.SpotId))
                {
                    return spot;
                }
            }
        }

        if (currentSectionIndex == 4)
        {
            return archiveSpot;
        }

        if (currentSectionIndex >= 5)
        {
            return exitSpot;
        }

        return null;
    }

    public Transform GetCurrentObjectiveTransform()
    {
        CS_ExhibitSpot objectiveSpot = GetCurrentObjectiveSpot();
        if (objectiveSpot != null)
        {
            return objectiveSpot.GetMiniMapAnchor();
        }

        if (GetCurrentSectionIndex() <= 1 && lobbyObjectiveTarget != null)
        {
            return lobbyObjectiveTarget;
        }

        if (fallbackObjectiveTarget != null)
        {
            return fallbackObjectiveTarget;
        }

        if (archiveSpot != null)
        {
            return archiveSpot.GetMiniMapAnchor();
        }

        if (exitSpot != null)
        {
            return exitSpot.GetMiniMapAnchor();
        }

        return null;
    }

    public int GetCurrentSectionIndex()
    {
        RefreshSpotCache();

        for (int sectionIndex = 1; sectionIndex <= 3; sectionIndex++)
        {
            if (!IsPrimarySectionCompleted(sectionIndex))
            {
                return sectionIndex;
            }
        }

        if (archiveSpot != null && !IsSpotCompleted(archiveSpot.SpotId))
        {
            return 4;
        }

        return 5;
    }

    public bool IsSectionUnlocked(int sectionIndex)
    {
        switch (sectionIndex)
        {
            case 1:
                return true;
            case 2:
                return IsPrimarySectionCompleted(1);
            case 3:
                return IsPrimarySectionCompleted(2);
            case 4:
                return IsPrimarySectionCompleted(3);
            case 5:
                return IsExitUnlocked();
            default:
                return false;
        }
    }

    public bool AreAllPrimarySpotsCompleted()
    {
        RefreshSpotCache();

        for (int i = 0; i < primarySpots.Count; i++)
        {
            CS_ExhibitSpot spot = primarySpots[i];
            if (spot == null || !IsSpotCompleted(spot.SpotId))
            {
                return false;
            }
        }

        return primarySpots.Count > 0;
    }

    public bool IsEndingUnlocked()
    {
        return AreAllPrimarySpotsCompleted() && IsExitUnlocked();
    }

    public bool CanShowEnding()
    {
        return IsEndingUnlocked() && hasExitBeenReached;
    }

    public bool HasReachedExit()
    {
        return hasExitBeenReached;
    }

    public int GetCompletedPrimarySpotCount()
    {
        RefreshSpotCache();

        int completedCount = 0;
        for (int i = 0; i < primarySpots.Count; i++)
        {
            CS_ExhibitSpot spot = primarySpots[i];
            if (spot != null && IsSpotCompleted(spot.SpotId))
            {
                completedCount++;
            }
        }

        return completedCount;
    }

    public int GetTotalPrimarySpotCount()
    {
        RefreshSpotCache();
        return primarySpots.Count;
    }

    public void ResetProgress()
    {
        completedSpotIds.Clear();
        hasExitBeenReached = false;
        LogDebug("Progress reset to lobby state.");
    }

    private bool IsPrimarySectionCompleted(int sectionIndex)
    {
        bool hasPrimarySpot = false;

        for (int i = 0; i < primarySpots.Count; i++)
        {
            CS_ExhibitSpot spot = primarySpots[i];
            if (spot == null || spot.SectionIndex != sectionIndex)
            {
                continue;
            }

            hasPrimarySpot = true;

            if (!IsSpotCompleted(spot.SpotId))
            {
                return false;
            }
        }

        return hasPrimarySpot;
    }

    private bool IsExitUnlocked()
    {
        if (!AreAllPrimarySpotsCompleted())
        {
            return false;
        }

        if (archiveSpot == null)
        {
            return true;
        }

        return IsSpotCompleted(archiveSpot.SpotId);
    }

    private CS_ExhibitSpot FindSpotById(string spotId)
    {
        for (int i = 0; i < trackedSpots.Count; i++)
        {
            CS_ExhibitSpot spot = trackedSpots[i];
            if (spot != null && spot.SpotId == spotId)
            {
                return spot;
            }
        }

        if (archiveSpot != null && archiveSpot.SpotId == spotId)
        {
            return archiveSpot;
        }

        if (exitSpot != null && exitSpot.SpotId == spotId)
        {
            return exitSpot;
        }

        return null;
    }

    private void RefreshSpotCache()
    {
        if (autoCollectSceneSpots || trackedSpots.Count == 0)
        {
            CollectSceneSpots();
        }

        RemoveNullEntries(trackedSpots);
        SortTrackedSpots();
        TryAssignSpecialSpots();
        RebuildPrimarySpotCache();
    }

    private void CollectSceneSpots()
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
    }

    private void RemoveNullEntries(List<CS_ExhibitSpot> spots)
    {
        for (int i = spots.Count - 1; i >= 0; i--)
        {
            if (spots[i] == null)
            {
                spots.RemoveAt(i);
            }
        }
    }

    private void SortTrackedSpots()
    {
        trackedSpots.Sort(CompareSpots);
    }

    private int CompareSpots(CS_ExhibitSpot left, CS_ExhibitSpot right)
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

        int sectionCompare = left.SectionIndex.CompareTo(right.SectionIndex);
        if (sectionCompare != 0)
        {
            return sectionCompare;
        }

        int typeCompare = left.SpotType.CompareTo(right.SpotType);
        if (typeCompare != 0)
        {
            return typeCompare;
        }

        return string.Compare(left.SpotId, right.SpotId, System.StringComparison.Ordinal);
    }

    private void RebuildPrimarySpotCache()
    {
        primarySpots.Clear();

        for (int i = 0; i < trackedSpots.Count; i++)
        {
            CS_ExhibitSpot spot = trackedSpots[i];
            if (spot != null && spot.IsPrimarySpot)
            {
                primarySpots.Add(spot);
            }
        }
    }

    private void TryAssignSpecialSpots()
    {
        if (archiveSpot == null)
        {
            archiveSpot = FindFirstSpotByType(CS_ExhibitSpotType.CuratorFocus);
        }

        if (exitSpot == null)
        {
            exitSpot = FindFirstSpotByType(CS_ExhibitSpotType.Exit);
        }
    }

    private CS_ExhibitSpot FindFirstSpotByType(CS_ExhibitSpotType spotType)
    {
        for (int i = 0; i < trackedSpots.Count; i++)
        {
            CS_ExhibitSpot spot = trackedSpots[i];
            if (spot != null && spot.SpotType == spotType)
            {
                return spot;
            }
        }

        return null;
    }

    private void LogDebug(string message)
    {
        if (!enableDebugLogs)
        {
            return;
        }

        Debug.Log($"[CS_ExhibitFlowController] {message}");
    }
}
