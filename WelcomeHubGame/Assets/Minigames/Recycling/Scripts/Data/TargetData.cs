using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    // One bin, or the pantti machine.
    [CreateAssetMenu(fileName = "Target_", menuName = "Recycling/Sort Target")]
    public sealed class TargetData : ScriptableObject
    {
        [SerializeField] private WasteCategory category = WasteCategory.Seka;
        [SerializeField] private string finnishName = "";
        [SerializeField] private string englishName = "";
        [SerializeField] private Sprite icon = null;
        [SerializeField] private Color color = Color.gray;

        public WasteCategory Category => category;
        public string FinnishName => finnishName;
        public string EnglishName => englishName;
        public Sprite Icon => icon;
        public Color Color => color;
    }
}
