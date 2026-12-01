using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "DialogueEvent/New Dialogue Event")]
public class DialogueEvent : ScriptableObject
{
    [Header("Dialogue Sprites")]

    public Sprite speakerOneSprite;

    public Sprite speakerTwoSprite;

    public Sprite dialogueBackground;

    [Header("Dialogue Content")]

    [TextArea(2, 4)]
    public string[] messages;

    public string[] answers;

    public DialogueEvent[] branches;

    
}
