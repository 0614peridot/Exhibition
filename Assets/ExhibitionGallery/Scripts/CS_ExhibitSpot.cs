using UnityEngine;

public enum CS_ExhibitSpotType
{
    PrimaryArtwork = 0,
    SupportingArtwork = 1,
    CuratorFocus = 2,
    Exit = 3
}

public class CS_ExhibitSpot : MonoBehaviour
{
    [Header("Spot Identity")]
    [SerializeField] private string spotId;
    [SerializeField] private int sectionIndex;
    [SerializeField] private CS_ExhibitSpotType spotType = CS_ExhibitSpotType.SupportingArtwork;
    [SerializeField] private bool isPrimarySpot;

    [Header("Artwork Summary")]
    [SerializeField] private string title;
    [SerializeField] private string artist;
    [SerializeField] private string year;
    [SerializeField] private string summaryText;

    [Header("Detail Panel")]
    [TextArea(3, 6)]
    [SerializeField] private string detailText;

    [Header("Curator Caption")]
    [TextArea(2, 5)]
    [SerializeField] private string curatorCaptionText;

    [Header("Comparison View")]
    [SerializeField] private string comparisonTitle;
    [TextArea(2, 5)]
    [SerializeField] private string compositionNote;
    [TextArea(2, 5)]
    [SerializeField] private string emotionNote;
    [SerializeField] private string[] themeKeywords;

    [Header("MiniMap")]
    [SerializeField] private Transform miniMapAnchor;

    public string SpotId => spotId;
    public int SectionIndex => sectionIndex;
    public CS_ExhibitSpotType SpotType => spotType;
    public bool IsPrimarySpot => isPrimarySpot;
    public string Title => title;
    public string Artist => artist;
    public string Year => year;
    public string SummaryText => summaryText;
    public string DetailText => detailText;
    public string CuratorCaptionText => curatorCaptionText;
    public string ComparisonTitle => comparisonTitle;
    public string CompositionNote => compositionNote;
    public string EmotionNote => emotionNote;
    public string[] ThemeKeywords => themeKeywords;

    // Return the world reference point that minimap and guidance systems can share.
    public Transform GetMiniMapAnchor()
    {
        return miniMapAnchor != null ? miniMapAnchor : transform;
    }

    // Allow controllers to branch without duplicating enum comparisons.
    public bool IsInteractionSpot()
    {
        return spotType == CS_ExhibitSpotType.PrimaryArtwork ||
               spotType == CS_ExhibitSpotType.SupportingArtwork ||
               spotType == CS_ExhibitSpotType.CuratorFocus;
    }

    // Keep the primary flag aligned with the selected spot type for prototype data entry.
    private void OnValidate()
    {
        if (spotType == CS_ExhibitSpotType.PrimaryArtwork)
        {
            isPrimarySpot = true;
        }
        else if (spotType == CS_ExhibitSpotType.Exit || spotType == CS_ExhibitSpotType.CuratorFocus)
        {
            isPrimarySpot = false;
        }
    }
}
