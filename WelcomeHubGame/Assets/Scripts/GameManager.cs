using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.VectorGraphics;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Map state preservation")]
    public List<MapButtonData> mapState = new List<MapButtonData>();
    
    [Header("Minigame pools")] 
    public List<MinigameData> AvailableMinigames;
    public int completedMinigames = 0;
    public int failedMinigames = 0;

    public ScenePathSO mainMapScene;
    public MinigameData currentMinigame { get; private set; }

    [Header("Bus Zones where ticket is active")]
    public bool A = false;
    public bool B = false;
    public bool C = false;
    public bool D = false;
    //public bool E = false;

    [SerializeField] private float startingBudget = 100f;
    public float PlayerMoney => orientationSave.hasPlayerMoney
    ? orientationSave.playerMoney
    : startingBudget;

    [Header("Cookie saving")]
    private OrientationSave orientationSave = new OrientationSave();
    public PlayMode SelectedMode => orientationSave.mode;
    public string StoryName => orientationSave.storyName;
    public StoryGender SelectedStoryGender => orientationSave.storyGender;
    public StudentType SelectedStudentType => orientationSave.studentType;

    [Header("Minigame Booleans")]
    public bool minigameCompleted;
    public bool minigameWon;
    

    public void SetPlayMode(PlayMode mode)
    {
        orientationSave.mode = mode;
        orientationSave.Write();
    }
    public void BeginStory(
    string playerName,
    StoryGender gender,
    StudentType studentType,
    Vector2 startPosition)
    {
        orientationSave.storyName = playerName;
        orientationSave.storyGender = gender;
        orientationSave.studentType = studentType;
        orientationSave.mapPosition = startPosition;
        orientationSave.hasMapPosition = true;
        orientationSave.mode = PlayMode.Story;
        orientationSave.Write();
    }
    public void SaveMapPosition(Vector2 position)
    {
        orientationSave.mapPosition = position;
        orientationSave.hasMapPosition = true;
        orientationSave.Write();
    }

    public bool TryGetMapPosition(out Vector2 position)
    {
        position = orientationSave.mapPosition;
        return orientationSave.hasMapPosition;
    }
    private void Awake()
    {
        if (!Instance) {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            orientationSave = OrientationSave.Load();
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    // Handles setup prior to minigame scene load (dialogue, audio??)
    public void LaunchMinigame(MinigameData minigame)
    {
        // note, might need to add an AudioManager StopMusic line here.
        // AudioManager.Instance.StopMusic();

        currentMinigame = minigame;

        if (!minigame.scene)
        {
            Debug.LogError($"{minigame.displayName} has no scene assigned!");
            return;
        }

        if (!minigame.introDialogue)
        {
            Debug.Log("No Intro Dialogue!");
            LaunchMinigame();
            return;
        }

        else
        {
            if (DialogueScript.Instance != null)
            {
                DialogueScript.Instance.StartEvent(minigame.introDialogue, true);
            }
        }

    }

    // Loads Minigame Scene
    public void LaunchMinigame()
    {
        SceneManager.LoadScene(currentMinigame.scene.Path);
    }

    public void ReturnToMap(bool isWon)
    {
        if (currentMinigame != null)
        {
            minigameCompleted = true;
            if (isWon)
            {
                completedMinigames++;
                minigameWon = true;
            }
            else
            {
                failedMinigames++;
                minigameWon = false;
            }
                
        }

        else
        {
            minigameCompleted = false;
        }

        ResetTicket();

        //currentMinigame = null;
        SceneManager.LoadScene(mainMapScene.Path);
    }

    public void ResetTicket()
    {
        A = false;
        B = false;
        C = false;
        D = false;
    }
    public void SpendMoney(float amount)
    {
        float remaining = PlayerMoney - amount;
        orientationSave.playerMoney = Mathf.Round(remaining * 100f) / 100f;
        orientationSave.hasPlayerMoney = true;
        orientationSave.Write();
    }
}
