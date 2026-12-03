using System.Threading.Tasks;
using UnityEngine;

/// <summary>Stores the player session across scenes and launches.</summary>
public class PlayerSessionManager : MonoBehaviour
{
    private static PlayerSessionManager instance;

    /// <summary>The single instance. Created on first access, so no scene needs to contain one.</summary>
    public static PlayerSessionManager Instance
    {
        get
        {
            if (!instance)
                new GameObject(nameof(PlayerSessionManager)).AddComponent<PlayerSessionManager>();
            return instance;
        }
    }

    private const string PlayerNameKey = "session.playerName";
    private const string PlayerGuidKey = "session.playerGuid";

    // AddComponent runs Awake immediately, so the getter above gets the instance set here.
    private void Awake()
    {
        if (instance && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    /// <summary>Whether a player is saved on this device.</summary>
    public bool HasPlayerSession()
    {
        return PlayerPrefs.HasKey(PlayerGuidKey)
               && PlayerPrefs.HasKey(PlayerNameKey);
    }

    /// <summary>Loads the saved player.</summary>
    /// <returns>The player, or <c>null</c> if none is saved.</returns>
    public Player GetPlayer()
    {
        if (!HasPlayerSession())
            return null;
        
        var playerGuid = PlayerPrefs.GetString(PlayerGuidKey);
        var playerName = PlayerPrefs.GetString(PlayerNameKey);
        
        var player = new Player(playerGuid, playerName); 
        
        return player;
    }
    
    /// <summary>Registers a new guest and saves it, replacing any existing session.</summary>
    /// <param name="playerName">The name the player entered.</param>
    /// <returns>The player, or <c>null</c> if registration failed.</returns>
    public async Task<Player> RegisterNewPlayerAsync(string playerName)
    {
        var player = await MinigameApiClient.RegisterGuestAsync(playerName);
        
        if (player == null)
            return null;
        
        PlayerPrefs.SetString(PlayerNameKey, player.username);
        PlayerPrefs.SetString(PlayerGuidKey, player.guid);
        PlayerPrefs.Save();
        
        return player;
    }

    /// <summary>Forgets the saved player, so the next session registers a new one.</summary>
    public static void ClearSession()
    {
        PlayerPrefs.DeleteKey(PlayerGuidKey);
        PlayerPrefs.DeleteKey(PlayerNameKey);
        // On WebGL PlayerPrefs are written to IndexedDB only on Save, and the caller may reload the page right after.
        PlayerPrefs.Save();
    }
}
