using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WelcomeHub.Minigames.Recycling
{
    // One item on the screen.
    [RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
    public sealed class WasteItem : MonoBehaviour
    {
        public WasteItemData Data { get; private set; }
        public ConveyorMover Mover { get; private set; }
        public DraggableItem Drag { get; private set; }
        public ItemVisual Visual { get; private set; }

        // Photo with a name tag, or a card with just the name if there is no photo.
        public static WasteItem Create(UiFactory ui, RectTransform parent, WasteItemData data, Vector2 size,
            Sprite panttiBadge)
        {
            var paper = new Color(0.97f, 0.95f, 0.89f);
            var dark = new Color(0.12f, 0.14f, 0.15f);

            // With a photo the card itself is invisible and only catches the drag.
            var card = ui.CreateImage("Item_" + data.Id, parent, data.Sprite != null ? Color.clear : paper);
            card.raycastTarget = true;
            var rt = card.rectTransform;
            UiFactory.Place(rt, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);

            if (data.Sprite != null)
            {
                var art = ui.CreateImage("Art", rt, Color.white, false);
                art.sprite = data.Sprite;
                art.preserveAspect = true;
                UiFactory.Stretch(art.rectTransform, 14f, 14f, 2f, 58f);
                UiFactory.AddShadow(art, 4f, -6f, 0.4f);

                var tag = ui.CreateImage("NameTag", rt, paper);
                var trt = tag.rectTransform;
                trt.anchorMin = new Vector2(0f, 0f);
                trt.anchorMax = new Vector2(1f, 0f);
                trt.pivot = new Vector2(0.5f, 0f);
                trt.offsetMin = new Vector2(4f, 2f);
                trt.offsetMax = new Vector2(-4f, 64f);
                UiFactory.AddShadow(tag, 2f, -3f, 0.4f);

                var label = ui.CreateText("Name", trt, data.DisplayName, 28f, dark);
                UiFactory.Stretch(label.rectTransform, 8f, 8f, 2f, 2f);
                label.enableAutoSizing = true;
                label.fontSizeMin = 22f;
                label.fontSizeMax = 28f;
            }
            else
            {
                UiFactory.AddShadow(card, 4f, -6f, 0.4f);

                var label = ui.CreateText("Name", rt, data.DisplayName, 34f, dark, TextAlignmentOptions.Center,
                    FontStyles.Bold);
                UiFactory.Stretch(label.rectTransform, 14f, 14f, 14f, 14f);
                label.enableAutoSizing = true;
                label.fontSizeMin = 28f;
                label.fontSizeMax = 34f;
            }

            if (data.HasDeposit && panttiBadge != null)
            {
                var badge = ui.CreateImage("PanttiBadge", rt, Color.white, false);
                badge.sprite = panttiBadge;
                badge.preserveAspect = true;
                UiFactory.Place(badge.rectTransform, Vector2.one, Vector2.one, new Vector2(4f, 4f),
                    new Vector2(68f, 68f));
            }

            var item = card.gameObject.AddComponent<WasteItem>();
            item.Data = data;
            item.Mover = card.gameObject.AddComponent<ConveyorMover>();
            item.Drag = card.gameObject.AddComponent<DraggableItem>();
            item.Visual = card.gameObject.AddComponent<ItemVisual>();
            return item;
        }
    }
}
