using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "DialogueEvent/New Dialogue Event")]
public class DialogueEvent : ScriptableObject
{
    public Sprite speakerOneSprite;

    public Sprite speakerTwoSprite;

    [TextArea(2, 4)]
    public string[] messages;

    public string[] answers;

    public DialogueEvent[] branches;

    public Sprite dialogueBackground;
}
