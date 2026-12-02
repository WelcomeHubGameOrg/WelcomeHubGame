using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>Visual and identity data for one drop target (bin or pantti machine).</summary>
    [CreateAssetMenu(fileName = "Target_", menuName = "Recycling/Sort Target")]
    public sealed class TargetData : ScriptableObject
    {
        [SerializeField] private WasteCategory category = WasteCategory.Seka;
        [SerializeField] private string finnishName = "";
        [SerializeField] private string englishName = "";
        [SerializeField] private Sprite icon = null;
        [SerializeField] private Color color = Color.gray;

        /// <summary>Which category this target accepts.</summary>
        public WasteCategory Category => category;

        /// <summary>Finnish bin name, e.g. <c>Biojäte</c>.</summary>
        public string FinnishName => finnishName;

        /// <summary>English subtitle, e.g. <c>Biowaste</c>.</summary>
        public string EnglishName => englishName;

        /// <summary>Optional icon sprite.</summary>
        public Sprite Icon => icon;

        /// <summary>Bin colour.</summary>
        public Color Color => color;
    }
}
