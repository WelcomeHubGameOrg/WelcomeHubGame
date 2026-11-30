using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using UnityEngine.InputSystem;
using UnityEngine.Events;
public class DialogueScript : MonoBehaviour
{
    [SerializeField] private GameObject dialogueCanvas;

    [SerializeField] private TextMeshProUGUI textComponent;

    [SerializeField] private GameObject answerPanel;

    [SerializeField] private Button prefabButton;

    [SerializeField] private Image backgroundImage;
    [SerializeField] private Image speakerOneImage, speakerTwoImage;

    [SerializeField] private DialogueEvent currentEvent;
    [SerializeField] private float textSpeed;

    private int index;

    public void StartEvent(DialogueEvent startEvent)
    {
        dialogueCanvas.SetActive(true);
        currentEvent = startEvent;
        StartDialogue();
    }

    public void Interact()
    {
        if (textComponent.text == currentEvent.messages[index])
        {
            NextLine();
        }
        else
        {
            StopAllCoroutines();
            textComponent.text = currentEvent.messages[index];
        }
    }
/*
    // Update is called once per frame
    void Update()
    {
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (textComponent.text == currentEvent.messages[index])
            {
                NextLine();
            }
            else
            {
                StopAllCoroutines();
                textComponent.text = currentEvent.messages[index];
            }
        }
        
    }*/

    void StartDialogue()
    {
        textComponent.text = string.Empty;

        if (currentEvent.speakerOneSprite != null)
        {
            speakerOneImage.gameObject.SetActive(true);
            speakerOneImage.sprite = currentEvent.speakerOneSprite;
        }

        if (currentEvent.speakerTwoSprite != null)
        {
            speakerTwoImage.gameObject.SetActive(true);
            speakerTwoImage.sprite = currentEvent.speakerTwoSprite;
        }

        backgroundImage.sprite = currentEvent.dialogueBackground;
        index = 0;
        StartCoroutine(TypeLine());
        
    }

    IEnumerator TypeLine()
    {
        foreach (char c in currentEvent.messages[index].ToCharArray())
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

                // for some god forsaken reason the array parsing breaks UNLESS
                // the value of i is tied to a different integer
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

        // reset and close dialoge canvas if nothing continues
        else
        {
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
