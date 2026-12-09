
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using System.Collections;

public class SaunaGame : MonoBehaviour
{
    [Header("Game Objects")]
    public Transform bucket;
    public Transform pot;

    [Header("Bucket Movement")]
    public float moveSpeed = 3f;
    public float leftLimit = -6f;
    public float rightLimit = 6f;

    [Header("Temperature")]
    public float startingTemperature = 20f;
    public float temperaturePerPour = 10f;
    public float targetTemperature = 100f;

    [Header("Thermometer")]
    public Transform thermometerFill;

    [Header("Water")]
    public float waterFallSpeed = 5f;

    [Header("Scene")]
    public string mapSceneName = "Map";

    private float temperature;
    private int direction = 1;

    private bool gameOver = false;
    private bool gameWon = false;
    private bool playerWon = false;

    private Text gameText;
    private GameObject endingPanel;

    private Vector3 fillOriginalScale;
    private bool fillInitialized = false;

    void Start()
    {
        temperature = startingTemperature;

        if (thermometerFill != null)
        {
            fillOriginalScale = thermometerFill.localScale;
            fillInitialized = true;
        }

        CreateUI();
        UpdateTemperatureUI();
    }

    void Update()
    {
        if (gameOver || gameWon)
            return;

        MoveBucket();

        if (Mouse.current != null &&
            Mouse.current.leftButton.wasPressedThisFrame)
        {
            PourWater();
        }
    }

    void MoveBucket()
    {
        bucket.position +=
            Vector3.right * direction * moveSpeed * Time.deltaTime;

        if (bucket.position.x >= rightLimit)
            direction = -1;

        if (bucket.position.x <= leftLimit)
            direction = 1;
    }

    void PourWater()
    {
        Vector3 mousePosition =
            Camera.main.ScreenToWorldPoint(
                Mouse.current.position.ReadValue()
            );

        mousePosition.z = 0f;

        SpriteRenderer bucketSprite =
            bucket.GetComponent<SpriteRenderer>();

        bool clickedBucket =
            mousePosition.x >= bucketSprite.bounds.min.x &&
            mousePosition.x <= bucketSprite.bounds.max.x &&
            mousePosition.y >= bucketSprite.bounds.min.y &&
            mousePosition.y <= bucketSprite.bounds.max.y;

        if (!clickedBucket)
            return;

        CreateWater();

        SpriteRenderer potSprite =
            pot.GetComponent<SpriteRenderer>();

        float bucketCenterX = bucket.position.x;

        bool waterOverPot =
            bucketCenterX >= potSprite.bounds.min.x &&
            bucketCenterX <= potSprite.bounds.max.x;

        if (waterOverPot)
        {
            SuccessfulPour();
        }
        else
        {
            LoseGame();
        }
    }

    void CreateWater()
    {
        GameObject water = new GameObject("Water");

        SpriteRenderer spriteRenderer =
            water.AddComponent<SpriteRenderer>();

        water.transform.position =
            bucket.position + Vector3.down * 0.5f;

        water.transform.localScale =
            new Vector3(0.6f, 0.6f, 1f);

        spriteRenderer.sprite = CreateCircleSprite();
        spriteRenderer.color = Color.blue;

        StartCoroutine(FallWater(water));
    }

    IEnumerator FallWater(GameObject water)
    {
        while (water != null)
        {
            water.transform.position +=
                Vector3.down *
                waterFallSpeed *
                Time.deltaTime;

            if (water.transform.position.y <= -2f)
            {
                Destroy(water);
                yield break;
            }

            yield return null;
        }
    }

    Sprite CreateCircleSprite()
    {
        Texture2D texture = new Texture2D(32, 32);

        for (int x = 0; x < 32; x++)
        {
            for (int y = 0; y < 32; y++)
            {
                float distance = Vector2.Distance(
                    new Vector2(x, y),
                    new Vector2(15.5f, 15.5f)
                );

                if (distance < 15f)
                    texture.SetPixel(x, y, Color.white);
                else
                    texture.SetPixel(x, y, Color.clear);
            }
        }

        texture.Apply();

        return Sprite.Create(
            texture,
            new Rect(0, 0, 32, 32),
            new Vector2(0.5f, 0.5f)
        );
    }

    void SuccessfulPour()
    {
        temperature += temperaturePerPour;

        if (temperature > targetTemperature)
            temperature = targetTemperature;

        UpdateTemperatureUI();

        Debug.Log("Temperature: " + temperature + "°C");

        if (temperature >= targetTemperature)
        {
            WinGame();
        }
    }

    void UpdateTemperatureUI()
    {
        if (gameText != null)
        {
            gameText.text =
                "Sauna Temperature: " +
                Mathf.RoundToInt(temperature) +
                "°C";
        }

        if (thermometerFill != null)
        {
            float fillAmount =
                Mathf.Clamp01(temperature / targetTemperature);

            float maxHeight = 0.8f;
            float newHeight = maxHeight * fillAmount;

            thermometerFill.localScale = new Vector3(
                0.2f,
                newHeight,
                1f
            );

            thermometerFill.localPosition = new Vector3(
                0f,
                -0.4f + newHeight / 2f,
                -0.2f
            );
        }
    }

    void LoseGame()
    {
        gameOver = true;
        playerWon = false;

        CreateSmoke();

        ShowEndingPanel(
            "GAME OVER!",
            "Oh great! You just ruined everyones sauna experience! way to go..."
        );
    }

    void WinGame()
    {
        gameWon = true;
        playerWon = true;

        ShowEndingPanel(
            "YOU WIN!",
            "I lowkey doubted you, good job friend!"
        );
    }

    void CreateSmoke()
    {
        for (int i = 0; i < 6; i++)
        {
            GameObject smoke = new GameObject("Smoke");

            SpriteRenderer spriteRenderer =
                smoke.AddComponent<SpriteRenderer>();

            float randomX =
                Random.Range(-1.5f, 1.5f);

            float randomY =
                Random.Range(-1.8f, -1.2f);

            smoke.transform.position =
                new Vector3(randomX, randomY, -0.5f);

            float randomSize =
                Random.Range(0.8f, 1.4f);

            smoke.transform.localScale =
                new Vector3(randomSize, randomSize, 1f);

            spriteRenderer.sprite = CreateCircleSprite();

            spriteRenderer.color =
                new Color(0.4f, 0.4f, 0.4f, 0.7f);

            StartCoroutine(RiseSmoke(smoke));
        }
    }

    IEnumerator RiseSmoke(GameObject smoke)
    {
        float lifeTime = 0f;

        while (smoke != null && lifeTime < 3f)
        {
            smoke.transform.position +=
                Vector3.up * 0.8f * Time.deltaTime;

            smoke.transform.localScale +=
                Vector3.one * 0.2f * Time.deltaTime;

            lifeTime += Time.deltaTime;

            yield return null;
        }

        if (smoke != null)
            Destroy(smoke);
    }

    void CreateUI()
    {
        GameObject canvasObject =
            new GameObject("GameCanvas");

        Canvas canvas =
            canvasObject.AddComponent<Canvas>();

        canvas.renderMode =
            RenderMode.ScreenSpaceOverlay;

        canvasObject.AddComponent<CanvasScaler>();
        canvasObject.AddComponent<GraphicRaycaster>();

        CreateEventSystem();

        GameObject textObject =
            new GameObject("GameText");

        textObject.transform.SetParent(
            canvasObject.transform,
            false
        );

        gameText =
            textObject.AddComponent<Text>();

        gameText.font =
            Resources.GetBuiltinResource<Font>(
                "LegacyRuntime.ttf"
            );

        gameText.fontSize = 32;
        gameText.alignment = TextAnchor.MiddleCenter;
        gameText.color = Color.white;

        RectTransform rect =
            gameText.GetComponent<RectTransform>();

        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0, -30);
        rect.sizeDelta = new Vector2(800, 100);
    }

    void CreateEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null)
            return;

        GameObject eventSystem =
            new GameObject("EventSystem");

        eventSystem.AddComponent<EventSystem>();
        eventSystem.AddComponent<InputSystemUIInputModule>();
    }

    void ShowEndingPanel(string title, string message)
    {
        GameObject canvas =
            GameObject.Find("GameCanvas");

        endingPanel =
            new GameObject("EndingPanel");

        endingPanel.transform.SetParent(
            canvas.transform,
            false
        );

        Image panelImage =
            endingPanel.AddComponent<Image>();

        panelImage.color =
            new Color(0f, 0f, 0f, 0.85f);

        RectTransform panelRect =
            endingPanel.GetComponent<RectTransform>();

        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        // Title
        Text titleText =
            CreatePanelText(
                endingPanel.transform,
                title,
                50,
                new Vector2(0.5f, 0.65f),
                new Vector2(800, 100)
            );

        // Message
        Text messageText =
            CreatePanelText(
                endingPanel.transform,
                message,
                30,
                new Vector2(0.5f, 0.5f),
                new Vector2(800, 150)
            );

        // Button
        GameObject buttonObject =
            new GameObject("ReturnToMapButton");

        buttonObject.transform.SetParent(
            endingPanel.transform,
            false
        );

        Image buttonImage =
            buttonObject.AddComponent<Image>();

        buttonImage.color =
            new Color(0.3f, 0.6f, 0.3f);

        Button button =
            buttonObject.AddComponent<Button>();

        button.onClick.AddListener(ReturnToMap);

        RectTransform buttonRect =
            buttonObject.GetComponent<RectTransform>();

        buttonRect.anchorMin = new Vector2(0.5f, 0.3f);
        buttonRect.anchorMax = new Vector2(0.5f, 0.3f);
        buttonRect.pivot = new Vector2(0.5f, 0.5f);
        buttonRect.sizeDelta = new Vector2(300, 80);

        CreatePanelText(
            buttonObject.transform,
            "RETURN TO MAP",
            28,
            new Vector2(0.5f, 0.5f),
            new Vector2(300, 80)
        );
    }

    Text CreatePanelText(
        Transform parent,
        string text,
        int fontSize,
        Vector2 anchor,
        Vector2 size)
    {
        GameObject textObject =
            new GameObject("Text");

        textObject.transform.SetParent(
            parent,
            false
        );

        Text textComponent =
            textObject.AddComponent<Text>();

        textComponent.text = text;

        textComponent.font =
            Resources.GetBuiltinResource<Font>(
                "LegacyRuntime.ttf"
            );

        textComponent.fontSize = fontSize;
        textComponent.alignment = TextAnchor.MiddleCenter;
        textComponent.color = Color.white;

        RectTransform rect =
            textComponent.GetComponent<RectTransform>();

        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;

        return textComponent;
    }

    void ReturnToMap()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.ReturnToMap(playerWon);
        }
        else
        {
            Debug.LogError("GameManager.Instance is missing!");
        }
    }
}
