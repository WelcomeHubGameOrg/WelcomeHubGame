using System.Collections.Generic;
using UnityEngine;

public enum SoundID
{
    None = 0,
    Win,
    Lose,
    TestSound,
    // add more here

    // Recycling minigame, CC0 clips under Assets/Minigames/Recycling/Audio (see its Art/CREDITS.md).
    // Free for any game to use. Explicit numbers from 600 so other additions never shift these.
    ImpactGlass1 = 600,
    ImpactGlass2 = 601,
    ImpactGlass3 = 602,
    ImpactGlass4 = 603,
    ImpactGlass5 = 604,
    ImpactTin1 = 605,
    ImpactTin2 = 606,
    ImpactTin3 = 607,
    ImpactTin4 = 608,
    ImpactTin5 = 609,
    ImpactGeneric1 = 610,
    ImpactGeneric2 = 611,
    ImpactGeneric3 = 612,
    ImpactGeneric4 = 613,
    ImpactGeneric5 = 614,
    PaperFlip1 = 615,
    PaperFlip2 = 616,
    PaperFlip3 = 617,
    PaperPlace1 = 618,
    PaperPlace2 = 619,
    PaperPlace3 = 620,
    ImpactSoft1 = 621,
    ImpactSoft2 = 622,
    ImpactSoft3 = 623,
    ImpactSoft4 = 624,
    ImpactSoft5 = 625,
    DropLeather = 626,
    HandleLeather = 627,
    HandleCoins = 628,
    ImpactWood = 629,
    UIConfirm = 630,
    UIError = 631,
    UIClick = 632,
    UIMinimize = 633,
    JinglePizzicatoWin = 634,
    JinglePizzicatoLose = 635,
}

[CreateAssetMenu(fileName = "SoundLibrary", menuName = "Audio/Sound Library")]
public class SoundLibrary : ScriptableObject
{
    [System.Serializable]
    public struct Entry
    {
        public SoundID id;
        public AudioClip clip;
    }

    public List<Entry> sounds;
    private Dictionary<SoundID, AudioClip> _lookup;

    public AudioClip Get(SoundID id)
    {
        if (_lookup == null) BuildLookup();
        if (_lookup.TryGetValue(id, out var clip)) return clip;

        Debug.LogWarning($@"SoundLibrary: no clip assigned for {id} (check the SoundLibrary asset in Inspector");
        return null;
    }

    private void BuildLookup()
    {
        _lookup = new Dictionary<SoundID, AudioClip>();
        foreach (var entry in sounds)
        {
            if (entry.id == SoundID.None) continue;
            _lookup[entry.id] = entry.clip;
        }
    }
}
