using System.Collections.Generic;
using Minigames.Backend;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Leaderboard : MonoBehaviour
{
    [SerializeField] private Transform rowContainer;
    [SerializeField] private LeaderboardRow rowPrefab;
    [SerializeField] private TextMeshProUGUI messageText;
    [SerializeField] private Button retryButton;
    
    private readonly List<LeaderboardRow> _rows = new List<LeaderboardRow>();

    public void ShowLoading()
    {
        HideRows(0);
        SetMessage("Loading...");
        retryButton.gameObject.SetActive(false);
    }

    public void ShowError(string message)
    {
        HideRows(0);
        SetMessage(message);
        retryButton.gameObject.SetActive(true);
    }

    public void ShowEntries(IReadOnlyList<HighscoreEntry> entries)
    {
        retryButton.gameObject.SetActive(false);

        if (entries.Count == 0)
        {
            HideRows(0);
            SetMessage("No scores yet.");
            return;
        }

        SetMessage(null);

        while (_rows.Count < entries.Count)
            _rows.Add(Instantiate(rowPrefab, rowContainer));

        for (int i = 0; i < entries.Count; i++)
        {
            _rows[i].gameObject.SetActive(true);
            _rows[i].Set(i + 1, entries[i]);
        }

        HideRows(entries.Count);
    }

    private void HideRows(int fromIndex)
    {
        for (int i = fromIndex; i < _rows.Count; i++)
            _rows[i].gameObject.SetActive(false);
    }

    private void SetMessage(string message)
    {
        bool has = !string.IsNullOrEmpty(message);
        messageText.gameObject.SetActive(has);
        if (has) messageText.SetText(message);
    }
}
