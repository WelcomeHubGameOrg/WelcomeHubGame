using System.Collections.Generic;
using UnityEngine;

public static class BottleArt
{
    private const string ResourcePath = "BottleReturn/";

    private static readonly Dictionary<string, Sprite> LoadedSprites = new Dictionary<string, Sprite>();

    public static Sprite Load(string resourceName)
    {
        if (string.IsNullOrWhiteSpace(resourceName))
        {
            Debug.LogWarning("Bottle Return sprite name is empty.");
            return null;
        }

        if (LoadedSprites.TryGetValue(resourceName, out Sprite sprite))
        {
            return sprite;
        }

        sprite = Resources.Load<Sprite>(ResourcePath + resourceName);
        if (sprite == null)
        {
            Debug.LogWarning("Bottle Return sprite not found at Resources/" + ResourcePath + resourceName + ".png.");
        }

        LoadedSprites.Add(resourceName, sprite);
        return sprite;
    }
}
