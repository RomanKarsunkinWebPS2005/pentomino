using UnityEngine;
using UnityEngine.UI;

namespace Mosaic
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class HintOutline : MaskableGraphic
    {
        [SerializeField, Min(1)] private float thickness = 4;
        private int[] cells;
        private int size;
        private int piece = -1;

        internal void Show(int[] board, int width, int suggested)
        {
            cells = board;
            size = width;
            piece = suggested;
            enabled = piece >= 0;
            if (enabled) SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (piece < 0 || cells == null) return;

            Rect bounds = rectTransform.rect;
            float w = bounds.width / size, h = bounds.height / size;
            float radius = thickness * 0.5f;
            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i] != piece) continue;
                int x = i % size, y = i / size;
                float left = bounds.xMin + x * w, top = bounds.yMax - y * h;
                float right = left + w, bottom = top - h;

                // Extend each segment by half a stroke so concave corners meet.
                if (x == 0 || cells[i - 1] != piece) Edge(left, bottom, left, top);
                if (x == size - 1 || cells[i + 1] != piece) Edge(right, bottom, right, top);
                if (y == 0 || cells[i - size] != piece) Edge(left, top, right, top);
                if (y == size - 1 || cells[i + size] != piece) Edge(left, bottom, right, bottom);
            }

            void Edge(float x1, float y1, float x2, float y2)
            {
                int start = mesh.currentVertCount;
                mesh.AddVert(new Vector3(x1 - radius, y1 - radius), color, Vector2.zero);
                mesh.AddVert(new Vector3(x1 - radius, y2 + radius), color, Vector2.zero);
                mesh.AddVert(new Vector3(x2 + radius, y2 + radius), color, Vector2.zero);
                mesh.AddVert(new Vector3(x2 + radius, y1 - radius), color, Vector2.zero);
                mesh.AddTriangle(start, start + 1, start + 2);
                mesh.AddTriangle(start, start + 2, start + 3);
            }
        }
    }
}
