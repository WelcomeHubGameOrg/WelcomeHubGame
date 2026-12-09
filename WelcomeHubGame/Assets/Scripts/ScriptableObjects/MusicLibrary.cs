using System.Collections.Generic;
using UnityEngine;

public enum MusicID
{
    None = 0,
    MapTheme,
    TestMusic1,
    TestMusic2,
    // add more here

    // Recycling minigame, CC0 clips under Assets/Minigames/Recycling/Audio (see its Art/CREDITS.md).
    // Free for any game to use. Explicit numbers from 600 so other additions never shift these.
    PartyTheme = 600,
    PartyThemeSad = 601,
}

[CreateAssetMenu(fileName = "MusicLibrary", menuName = "Audio/Music Library")]
public class MusicLibrary : ScriptableObject
{
    [System.Serializable]
    public struct Entry
    {
        public MusicID id;
        public AudioClip clip;
    }

    public List<Entry> tracks;
    private Dictionary<MusicID, AudioClip> _lookup;

    public AudioClip Get(MusicID id)
    {
        if (id == MusicID.None) return null;
        if (_lookup == null) BuildLookup();
        if (_lookup.TryGetValue(id, out var clip)) return clip;

        Debug.LogWarning($"MusicLibrary: no clip assigned for {id} (check the MusicLibrary asset in Inspector");
        return null;
    }

    private void BuildLookup()
    {
        _lookup = new Dictionary<MusicID, AudioClip>();
        foreach (var entry in tracks)
        {
            if (entry.id == MusicID.None) continue;
            _lookup[entry.id] = entry.clip;
        }
    }
}
