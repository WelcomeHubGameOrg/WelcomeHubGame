using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.Events;
using Unity.VisualScripting;
public class DialogueScript : MonoBehaviour
{
    public static DialogueScript Instance { get; private set; }

    [Header("Game Objects")]

    [SerializeField] private GameObject dialogueCanvas;

    [SerializeField] private GameObject answerPanel;

    [SerializeField] private Button prefabButton;

    [SerializeField] private Image backgroundImage;

    [SerializeField] private Image speakerOneImage, speakerTwoImage;

    [Header("Dialogue Components")]
    [SerializeField] private DialogueEvent currentEvent;

    [SerializeField] private TextMeshProUGUI textComponent;

    [SerializeField] private float textSpeed;

    public bool minigameContinue = false;

    private string currentLine;

    [Header("Player Data")]
    private string playerName, playerTheyPronoun, playerThemPronoun;

    [SerializeField] private Sprite playerSprite;

    [SerializeField] private Sprite[] playerSprites;


    public int index;


    private void Start()
    {
        if (!Instance)
        {
            Instance = this;
        }

        SetPlayerData();

        if (GameManager.Instance.minigameCompleted)
        {
            GameManager.Instance.minigameCompleted = false;
            if (GameManager.Instance.minigameWon)
            {
                StartEvent(GameManager.Instance.currentMinigame.winDialogue);
            }

            else
            {
                StartEvent(GameManager.Instance.currentMinigame.loseDialogue);
            }
        }

    }

    public void SetPlayerData()
    {
        playerName = GameManager.Instance.StoryName;

        switch (GameManager.Instance.SelectedStoryGender)
        {
            // unselected / error
            case StoryGender.Unselected:
                playerSprite = playerSprites[0];
                break;

            // male
            case StoryGender.Male:
                playerSprite = playerSprites[1];
                playerTheyPronoun = "he";
                playerThemPronoun = "him";
                break;

            // female
            case StoryGender.Female:
                playerSprite = playerSprites[2];
                playerTheyPronoun = "she";
                playerThemPronoun = "her";
                break;

            // nonbinary
            case StoryGender.NonBinary:
                playerSprite = playerSprites[3];
                playerTheyPronoun = "they";
                playerThemPronoun = "them";
                break;


        }
    }

    public void StartEvent(DialogueEvent startEvent)
    {
        /*if(startEvent = null)
        {
            Debug.Log("No event here!");
            return;
        }*/

        dialogueCanvas.SetActive(true);
        currentEvent = startEvent;
        StartDialogue();
    }

    public void StartEvent(DialogueEvent startEvent, bool minigameBool)
    {
        minigameContinue = minigameBool;
        dialogueCanvas.SetActive(true);
        currentEvent = startEvent;
        StartDialogue();
    }

    public void Interact()
    {
        if (textComponent.text == currentLine)
        {
            NextLine();
        }
        else
        {
            StopAllCoroutines();
            textComponent.text = currentLine;
        }
    }

    void StartDialogue()
    {
        textComponent.text = string.Empty;

        if (currentEvent.playerPresent)
        {
            speakerOneImage.gameObject.SetActive(true);
            speakerOneImage.sprite = playerSprite;
        }
        else
        {
            speakerOneImage.gameObject.SetActive(false);
        }

        if (currentEvent.speakerTwoSprite != null)
        {
            speakerTwoImage.gameObject.SetActive(true);
            speakerTwoImage.sprite = currentEvent.speakerTwoSprite;
        }
        else
        {
            speakerTwoImage.gameObject.SetActive(false);
        }

        backgroundImage.sprite = currentEvent.dialogueBackground;
            
        index = 0;
        StartCoroutine(TypeLine());
        
    }

    IEnumerator TypeLine()
    {
        // Find instances of names/pronouns in text and replace them with player's data
        currentLine = currentEvent.messages[index];
        currentLine = currentLine.Replace("[name]", playerName);
        currentLine = currentLine.Replace("[they]", playerTheyPronoun);
        currentLine = currentLine.Replace("[them]", playerThemPronoun);

        //foreach (char c in currentEvent.messages[index].ToCharArray())
        foreach (char c in currentLine.ToCharArray())
        {
            textComponent.text += c;
            yield return new WaitForSeconds(textSpeed);
        }
    }

    void NextLine()
    {
        if (index < currentEvent.messages.Length - 1)
        {
            index++;
            textComponent.text = string.Empty;
            StartCoroutine(TypeLine());
        }

        // display answers once dialogue section is finished
        else if (currentEvent.answers.Length != 0)
        {
            answerPanel.SetActive(true);

            for (int i = 0; i < currentEvent.answers.Length; i++)
            {
                Button button = Instantiate(prefabButton, answerPanel.transform);

                int tempInt = i;

                button.onClick.AddListener(delegate { NextDialogue(currentEvent.branches[tempInt]); });

                TextMeshProUGUI answerText = button.GetComponent<TextMeshProUGUI>();

                answerText.text = (i + 1).ToString() + ". " + currentEvent.answers[i];

                
            }
        }

        // continue if event has a singular branching point
        else if (currentEvent.branches.Length == 1)
        {
            NextDialogue(currentEvent.branches[0]);
        }

        // reset and close dialogue canvas if nothing continues / allow minigame loading
        else
        {
            if (minigameContinue)
            {
                GameManager.Instance.LaunchMinigame();
            }

            speakerOneImage.gameObject.SetActive(false);
            speakerTwoImage.gameObject.SetActive(false);
            dialogueCanvas.SetActive(false);
        }
    }

    void NextDialogue(DialogueEvent nextEvent)
    {
        int numChildren = answerPanel.transform.childCount;
        for (int i = numChildren-1;  i >= 0; i--)
        {
            GameObject.Destroy(answerPanel.transform.GetChild(i).gameObject);
        }

        answerPanel.SetActive(false);
        currentEvent = nextEvent;
        StartDialogue();
        
    }
}
