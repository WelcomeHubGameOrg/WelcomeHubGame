using UnityEngine;

// Settings of one level. Editable in the Inspector on the BottleReturnGame component.
[System.Serializable]
public class BottleLevelConfig
{
    [Tooltip("Seconds for the whole level.")]
    public float timeLimit = 60f;

    [Tooltip("How many items are in the bag.")]
    public int itemCount = 8;

    [Tooltip("Items of this tier and lower can appear (1 = easy, 3 = includes look-alikes).")]
    [Range(1, 3)] public int maxTier = 1;

    [Tooltip("Share of the items that have a deposit.")]
    [Range(0.2f, 0.8f)] public float depositShare = 0.6f;

    [Tooltip("To pass, the money earned must be at least this % of the money the deposit items in the bag are worth.")]
    [Range(0, 100)] public int requiredMoneyPercent = 75;
}
