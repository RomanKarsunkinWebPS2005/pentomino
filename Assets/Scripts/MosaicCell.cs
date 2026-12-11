using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace Mosaic
{
    [DisallowMultipleComponent, RequireComponent(typeof(Image))]
    public sealed class MosaicCell : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private Image face, right, bottom, decoration;
        [SerializeField] private Text mark;
        [SerializeField] private string dot = "•";
        [SerializeField] private string obstacle = "×";

        private BoardController board;
        private Vector2Int position;

        internal void Bind(BoardController controller) => board = controller;

        public void OnPointerDown(PointerEventData e) => board?.Press(e);

        public void OnPointerUp(PointerEventData e) =>
            board?.Release(e, position, RectTransformUtility.RectangleContainsScreenPoint(
                face.rectTransform, e.position, e.pressEventCamera));

        internal void Display(int index, int size, int[] cells, Color color, Sprite pattern)
        {
            int x = index % size, y = index / size, id = cells[index];
            position = new Vector2Int(x, y);
            var rect = face.rectTransform;
            rect.anchorMin = new Vector2((float)x / size, 1f - (y + 1f) / size);
            rect.anchorMax = new Vector2((x + 1f) / size, 1f - (float)y / size);
            face.color = color;
            decoration.sprite = pattern;
            decoration.enabled = pattern != null;
            mark.text = id == -1 ? obstacle : id <= -2 ? dot : "";
            right.enabled = x + 1 < size && id != cells[index + 1];
            bottom.enabled = y + 1 < size && id != cells[index + size];
        }
    }
}
