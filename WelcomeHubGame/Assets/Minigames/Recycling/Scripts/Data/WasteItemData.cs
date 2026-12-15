using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    // One waste item. The full list is in RECYCLING_GAME_RULES.md.
    [CreateAssetMenu(fileName = "Item_", menuName = "Recycling/Waste Item")]
    public sealed class WasteItemData : ScriptableObject
    {
        [SerializeField] private string id = "";
        [SerializeField] private string displayName = "";
        [SerializeField] private Sprite sprite = null;
        [SerializeField] private WasteCategory correctTarget = WasteCategory.Seka;
        [SerializeField, Min(0f)] private float depositValue = 0f;
        [SerializeField] private bool isTrap = false;
        [SerializeField, TextArea(2, 4)] private string feedbackText = "";
        [SerializeField] private WasteMaterial material = WasteMaterial.Mixed;

        public WasteMaterial Material => material;
        public string Id => id;
        public string DisplayName => displayName;

        // Can be null, then the card only shows the name
        public Sprite Sprite => sprite;
        public WasteCategory CorrectTarget => correctTarget;

        // In euros, 0 = no deposit
        public float DepositValue => depositValue;
        public bool HasDeposit => depositValue > 0f;
        public bool IsTrap => isTrap;
        public string FeedbackText => feedbackText;
    }
}
