using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>One sortable waste item (one row of the item table in RECYCLING_GAME_RULES.md §6).</summary>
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

        /// <summary>Material, used for the landing sound.</summary>
        public WasteMaterial Material => material;

        /// <summary>Stable identifier, e.g. <c>banana_peel</c>.</summary>
        public string Id => id;

        /// <summary>English name shown on the item card.</summary>
        public string DisplayName => displayName;

        /// <summary>Optional art; when null a placeholder card with the name is shown.</summary>
        public Sprite Sprite => sprite;

        /// <summary>The target this item must be dropped on.</summary>
        public WasteCategory CorrectTarget => correctTarget;

        /// <summary>Pantti deposit in euros, 0 if the item has no deposit.</summary>
        public float DepositValue => depositValue;

        /// <summary>True when the item has a pantti deposit.</summary>
        public bool HasDeposit => depositValue > 0f;

        /// <summary>True for common sorting traps (used for the minimum trap count per round).</summary>
        public bool IsTrap => isTrap;

        /// <summary>One short sentence explaining the correct rule.</summary>
        public string FeedbackText => feedbackText;
    }
}
