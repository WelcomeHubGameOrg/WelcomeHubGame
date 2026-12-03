using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Minigames.Backend;

public class LeaderboardRow : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI rankText;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private Image background;

    [SerializeField] private Color normalColor = new Color(1f, 1f, 1f, 0.08f);
    [SerializeField] private Color highlightedColor = new Color(1f, 0.85f, 0.2f, 0.45f);

    public void Set(int rank, HighscoreEntry entry)
    {
        rankText.SetText("{0}.", rank);
        nameText.SetText(entry.PlayerName);
        scoreText.SetText("{0}", entry.Score);
        background.color = entry.IsCurrentPlayer ? highlightedColor : normalColor;
    }
}
