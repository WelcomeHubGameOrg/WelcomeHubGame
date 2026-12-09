
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public class StairsWinScreen : MonoBehaviour
{
    private StairsGameManager manager;
    private GameObject winPanel;
    private bool screenShown;

    private static readonly Color ButtonColor =
        new Color(0.18f, 0.55f, 0.30f, 1f);

    private static readonly Color SecondaryButtonColor =
        new Color(0.28f, 0.30f, 0.34f, 1f);

    // Called by StairsGameManager with your existing panel.
    public void InitializePanel(GameObject existingPanel)
    {
        winPanel = existingPanel;

        // If no panel was assigned, look for one named WinScreen
        // directly under the Canvas.
        if (winPanel == null)
        {
            Transform found = transform.Find("WinScreen");

            if (found != null)
            {
                winPanel = found.gameObject;
            }
        }

        if (winPanel == null)
        {
            Debug.LogWarning("StairsWinScreen: WinScreen panel was not found.");
            return;
        }

        // Keep the panel itself and its background Image,
        // but remove its old child objects.
        foreach (Transform child in winPanel.transform)
        {
            Destroy(child.gameObject);
        }

        BuildContents();
        winPanel.SetActive(false);
    }

    void Start()
    {
        manager = FindAnyObjectByType<StairsGameManager>();
    }

    void Update()
    {
        if (manager == null || !manager.HasWon || screenShown)
        {
            return;
        }

        ShowWinScreen();
    }

    void ShowWinScreen()
    {
        if (winPanel == null)
        {
            return;
        }

        screenShown = true;

        Transform content = winPanel.transform.Find("WinScreenContent");

        if (content != null)
        {
            TMP_Text stats = content.Find("StatsText")?.GetComponent<TMP_Text>();

            if (stats != null)
            {
                stats.text = manager.WinMessage;
            }
        }

        winPanel.transform.SetAsLastSibling();
        winPanel.SetActive(true);
    }

    void BuildContents()
    {
        GameObject content = new GameObject(
            "WinScreenContent",
            typeof(RectTransform)
        );

        content.transform.SetParent(winPanel.transform, false);

        RectTransform contentRect = content.GetComponent<RectTransform>();
        contentRect.anchorMin = Vector2.zero;
        contentRect.anchorMax = Vector2.one;
        contentRect.offsetMin = Vector2.zero;
        contentRect.offsetMax = Vector2.zero;

        Vector2 center = new Vector2(0.5f, 0.5f);

        CreateText(
            content.transform,
            "You reached the top!",
            52f,
            center,
            new Vector2(0f, 115f),
            new Vector2(500f, 75f),
            FontStyles.Bold
        );

        CreateText(
            content.transform,
            "Congratulations!",
            30f,
            center,
            new Vector2(0f, 55f),
            new Vector2(450f, 50f),
            FontStyles.Normal
        );

        CreateText(
            content.transform,
            "",
            30f,
            center,
            new Vector2(0f, -5f),
            new Vector2(450f, 80f),
            FontStyles.Normal,
            "StatsText"
        );

        CreateButton(
            content.transform,
            "Try Again",
            center,
            new Vector2(0f, -95f),
            new Vector2(280f, 58f),
            ButtonColor,
            OnTryAgain
        );

        CreateButton(
            content.transform,
            "Back to Map",
            center,
            new Vector2(0f, -165f),
            new Vector2(280f, 58f),
            SecondaryButtonColor,
            OnBackToMap
        );
    }

    TMP_Text CreateText(
        Transform parent,
        string content,
        float fontSize,
        Vector2 anchor,
        Vector2 position,
        Vector2 size,
        FontStyles style,
        string objectName = "Text")
    {
        GameObject textObject = new GameObject(
            objectName,
            typeof(RectTransform)
        );

        textObject.transform.SetParent(parent, false);

        Place(textObject, anchor, position, size);

        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.text = content;
        text.color = Color.white;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.alignment = TextAlignmentOptions.Center;
        text.enableAutoSizing = true;
        text.fontSizeMin = 16f;
        text.fontSizeMax = fontSize;
        text.raycastTarget = false;

        return text;
    }

    void CreateButton(
        Transform parent,
        string label,
        Vector2 anchor,
        Vector2 position,
        Vector2 size,
        Color color,
        Action onClick)
    {
        GameObject buttonObject = new GameObject(
            label + "Button",
            typeof(RectTransform),
            typeof(Image),
            typeof(Button)
        );

        buttonObject.transform.SetParent(parent, false);
        Place(buttonObject, anchor, position, size);

        Image image = buttonObject.GetComponent<Image>();
        image.color = color;

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() => onClick());

        CreateText(
            buttonObject.transform,
            label,
            28f,
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            size,
            FontStyles.Bold
        );
    }

    static void Place(
        GameObject go,
        Vector2 anchor,
        Vector2 position,
        Vector2 size)
    {
        RectTransform rect = go.GetComponent<RectTransform>();

        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
    }

    void OnTryAgain()
    {
        if (manager != null)
        {
            manager.RestartRun();
        }
    }

    void OnBackToMap()
    {
        if (manager != null)
        {
            manager.QuitToMap();
        }
    }
}
