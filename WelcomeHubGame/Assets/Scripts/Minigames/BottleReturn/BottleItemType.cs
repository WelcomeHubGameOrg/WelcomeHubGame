using System.Collections.Generic;
using UnityEngine;

// One kind of item in the bag.
// Add / edit / delete them in the "Items" list on the BottleReturnGame component (Inspector).
[System.Serializable]
public class BottleItemType
{
    public string Name = "New item";

    [Tooltip("Optional picture. If empty, a coloured box with the name is used.")]
    public Sprite Icon;

    [Tooltip("Box colour when there is no picture.")]
    public Color Tint = Color.white;

    [Tooltip("Tick this if the item has a deposit (pantti): it belongs in the machine.")]
    public bool HasDeposit;

    [Tooltip("Deposit value in cents (only used if Has Deposit is ticked). Placeholder values: check palpa.fi.")]
    public int Cents = 20;

    [Tooltip("The item appears from this level on (1 = from the first level).")]
    [Min(1)] public int Tier = 1;

    public BottleItemType() { }

    public BottleItemType(string name, bool hasDeposit, int cents, Color tint, int tier)
    {
        Name = name;
        HasDeposit = hasDeposit;
        Cents = cents;
        Tint = tint;
        Tier = tier;
    }

    // the starting list (placeholder boxes). Used once, when the component is added; after that the list lives in the Inspector.
    public static List<BottleItemType> CreateDefaults()
    {
        return new List<BottleItemType>
        {
            // level 1: clearly different things
            new BottleItemType("Cola can",         true,  20, new Color(0.85f, 0.20f, 0.20f), 1),
            new BottleItemType("Water bottle",     true,  20, new Color(0.45f, 0.70f, 0.95f), 1),
            new BottleItemType("Milk carton",      false,  0, new Color(0.93f, 0.93f, 0.93f), 1),
            new BottleItemType("Glass jar",        false,  0, new Color(0.70f, 0.85f, 0.75f), 1),

            // level 2: more variety
            new BottleItemType("Big soda bottle",  true,  40, new Color(0.30f, 0.70f, 0.35f), 2),
            new BottleItemType("Beer bottle",      true,  20, new Color(0.55f, 0.35f, 0.15f), 2),
            new BottleItemType("Juice carton",     false,  0, new Color(0.95f, 0.60f, 0.20f), 2),
            new BottleItemType("Plastic bag",      false,  0, new Color(0.60f, 0.60f, 0.62f), 2),

            // level 3: look-alikes (same colour as a deposit item, but no deposit)
            new BottleItemType("Oil bottle",       false,  0, new Color(0.35f, 0.48f, 0.18f), 3),
            new BottleItemType("Food tin",         false,  0, new Color(0.80f, 0.25f, 0.20f), 3),
            new BottleItemType("Detergent bottle", false,  0, new Color(0.40f, 0.65f, 0.95f), 3),
            new BottleItemType("Cider bottle",     true,  20, new Color(0.75f, 0.80f, 0.30f), 3),
            // crushed: looks like a deposit can, but the machine cannot read the barcode
            new BottleItemType("Crushed can",      false,  0, new Color(0.65f, 0.30f, 0.30f), 3),
        };
    }
}
