using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// One draggable item (created by BottleReturnGame). Dropping is decided by the game.
public class BottleItemView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public BottleItemType Type { get; private set; }

    private BottleReturnGame game;
    private RectTransform rect;
    private CanvasGroup group;
    private bool dragging;

    private Transform homeParent;
    private Vector2 homePosition;
    private int homeSibling;

    public void Setup(BottleReturnGame owner, BottleItemType type, bool showName)
    {
        game = owner;
        Type = type;
        rect = (RectTransform)transform;
        group = GetComponent<CanvasGroup>();

        // picture if the item has one, otherwise a coloured box
        Image image = GetComponent<Image>();
        // picture: the one set in the Inspector, otherwise Resources/BottleReturn/<name>.png (e.g. "Cola can" -> cola_can)
        Sprite icon = type.Icon != null ? type.Icon : BottleArt.Load(type.Name.ToLowerInvariant().Replace(' ', '_'));
        bool hasIcon = icon != null;
        if (hasIcon)
        {
            image.sprite = icon;
            image.color = Color.white;
            image.preserveAspect = true;
        }
        else
        {
            image.color = type.Tint;
        }

        // name on the top half (items overlap in the bag, the top part stays visible)
        if (showName || !hasIcon) // items without a picture always show their name
        {
            if (hasIcon)
            {
                // dark strip so the name can be read on top of any picture
                GameObject stripObject = new GameObject("LabelBackground", typeof(RectTransform), typeof(Image));
                stripObject.transform.SetParent(transform, false);
                RectTransform stripRect = (RectTransform)stripObject.transform;
                stripRect.anchorMin = new Vector2(0f, 0.7f);
                stripRect.anchorMax = Vector2.one;
                stripRect.offsetMin = Vector2.zero;
                stripRect.offsetMax = Vector2.zero;
                Image stripImage = stripObject.GetComponent<Image>();
                stripImage.color = new Color(0f, 0f, 0f, 0.55f);
                stripImage.raycastTarget = false;
            }

            GameObject labelObject = new GameObject("Label", typeof(RectTransform));
            labelObject.transform.SetParent(transform, false);
            RectTransform labelRect = (RectTransform)labelObject.transform;
            labelRect.anchorMin = new Vector2(0f, hasIcon ? 0.7f : 0.5f);
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(4f, 0f);
            labelRect.offsetMax = new Vector2(-4f, -2f);

            TextMeshProUGUI label = labelObject.AddComponent<TextMeshProUGUI>();
            label.text = type.Name;
            label.alignment = TextAlignmentOptions.Top;
            label.enableAutoSizing = true;
            label.fontSizeMin = 10f;
            label.fontSizeMax = 22f;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.color = (hasIcon || type.Tint.grayscale <= 0.5f) ? Color.white : Color.black;
            label.raycastTarget = false;
        }

    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        dragging = game.CanDrag;
        if (!dragging)
        {
            return;
        }

        game.PlayPickSound();

        homeParent = transform.parent;
        homePosition = rect.anchoredPosition;
        homeSibling = transform.GetSiblingIndex();

        transform.SetParent(game.DragLayer, false);
        transform.SetAsLastSibling();
        group.blocksRaycasts = false; // so the pointer can "see" what is under the item
        MoveTo(eventData.position);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (dragging)
        {
            MoveTo(eventData.position);
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!dragging)
        {
            return;
        }

        dragging = false;
        group.blocksRaycasts = true;
        game.HandleDrop(this, eventData.position);
    }

    // back to where the drag started (dropped on nothing)
    public void ReturnHome()
    {
        transform.SetParent(homeParent, false);
        rect.anchoredPosition = homePosition;
        transform.SetSiblingIndex(Mathf.Min(homeSibling, homeParent.childCount - 1));
    }

    void MoveTo(Vector2 screenPosition)
    {
        transform.position = new Vector3(screenPosition.x, screenPosition.y, transform.position.z);
    }
}
