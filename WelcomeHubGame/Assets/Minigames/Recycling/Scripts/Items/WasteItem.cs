using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>One waste item on screen (sticker and name tag). Links its data, conveyor movement and drag logic.</summary>
    [RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
    public sealed class WasteItem : MonoBehaviour
    {
        /// <summary>The item's data.</summary>
        public WasteItemData Data { get; private set; }

        /// <summary>Moves the card along the conveyor.</summary>
        public ConveyorMover Mover { get; private set; }

        /// <summary>Drag-and-drop handler.</summary>
        public DraggableItem Drag { get; private set; }

        /// <summary>Pop, tilt, lean and leaving animations.</summary>
        public ItemVisual Visual { get; private set; }

        /// <summary>
        /// Builds the item under <paramref name="parent"/>: its photo as a die-cut sticker with a paper name tag,
        /// or a plain paper card with the name when the item has no picture.
        /// </summary>
        /// <param name="panttiBadge">Shown in the top-right corner of deposit items (like the mark on a real can); may be null.</param>
        public static WasteItem Create(UiFactory ui, RectTransform parent, WasteItemData data, Vector2 size,
            Sprite panttiBadge)
        {
            var paper = new Color(0.97f, 0.95f, 0.89f);
            var dark = new Color(0.12f, 0.14f, 0.15f);
            var shadowColor = new Color(0f, 0f, 0f, 0.4f);

            // With a picture the root is only an invisible drag area; without one it is the paper card itself.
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
                var artShadow = art.gameObject.AddComponent<Shadow>();
                artShadow.effectColor = shadowColor;
                artShadow.effectDistance = new Vector2(4f, -6f);

                var tag = ui.CreateImage("NameTag", rt, paper);
                var trt = tag.rectTransform;
                trt.anchorMin = new Vector2(0f, 0f);
                trt.anchorMax = new Vector2(1f, 0f);
                trt.pivot = new Vector2(0.5f, 0f);
                trt.offsetMin = new Vector2(4f, 2f);
                trt.offsetMax = new Vector2(-4f, 64f);
                var tagShadow = tag.gameObject.AddComponent<Shadow>();
                tagShadow.effectColor = shadowColor;
                tagShadow.effectDistance = new Vector2(2f, -3f);

                var label = ui.CreateText("Name", trt, data.DisplayName, 28f, dark);
                UiFactory.Stretch(label.rectTransform, 8f, 8f, 2f, 2f);
                label.enableAutoSizing = true;
                label.fontSizeMin = 22f;
                label.fontSizeMax = 28f;
            }
            else
            {
                var shadow = card.gameObject.AddComponent<Shadow>();
                shadow.effectColor = shadowColor;
                shadow.effectDistance = new Vector2(4f, -6f);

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
