using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>The on-screen card of one waste item. Links its data, conveyor movement and drag logic.</summary>
    [RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
    public sealed class WasteItem : MonoBehaviour
    {
        /// <summary>The item's data.</summary>
        public WasteItemData Data { get; private set; }

        /// <summary>Moves the card along the conveyor.</summary>
        public ConveyorMover Mover { get; private set; }

        /// <summary>Drag-and-drop handler.</summary>
        public DraggableItem Drag { get; private set; }

        /// <summary>Builds a placeholder card for <paramref name="data"/> under <paramref name="parent"/>.</summary>
        /// <param name="panttiBadge">Shown in the top-right corner of deposit items (like the mark on a real can); may be null.</param>
        public static WasteItem Create(UiFactory ui, RectTransform parent, WasteItemData data, Vector2 size,
            Sprite panttiBadge)
        {
            var card = ui.CreateImage("Item_" + data.Id, parent, Color.white);
            card.raycastTarget = true;
            var rt = card.rectTransform;
            UiFactory.Place(rt, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);

            var shadow = card.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.35f);
            shadow.effectDistance = new Vector2(4f, -6f);

            var dark = new Color(0.13f, 0.15f, 0.18f);
            if (data.Sprite != null)
            {
                var art = ui.CreateImage("Art", rt, Color.white, false);
                art.sprite = data.Sprite;
                art.preserveAspect = true;
                UiFactory.Stretch(art.rectTransform, 14f, 14f, 12f, 76f);

                var label = ui.CreateText("Name", rt, data.DisplayName, 28f, dark);
                var lrt = label.rectTransform;
                lrt.anchorMin = new Vector2(0f, 0f);
                lrt.anchorMax = new Vector2(1f, 0f);
                lrt.pivot = new Vector2(0.5f, 0f);
                lrt.offsetMin = new Vector2(8f, 6f);
                lrt.offsetMax = new Vector2(-8f, 76f);
                label.enableAutoSizing = true;
                label.fontSizeMin = 22f;
                label.fontSizeMax = 28f;
            }
            else
            {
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
                UiFactory.Place(badge.rectTransform, Vector2.one, Vector2.one, new Vector2(10f, 10f),
                    new Vector2(72f, 72f));
            }

            var item = card.gameObject.AddComponent<WasteItem>();
            item.Data = data;
            item.Mover = card.gameObject.AddComponent<ConveyorMover>();
            item.Drag = card.gameObject.AddComponent<DraggableItem>();
            return item;
        }
    }
}
