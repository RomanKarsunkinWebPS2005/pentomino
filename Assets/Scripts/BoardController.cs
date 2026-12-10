using UnityEngine;
using UnityEngine.EventSystems;

namespace Mosaic
{
    [DisallowMultipleComponent]
    public sealed class BoardController : MonoBehaviour
    {
        [SerializeField, Min(1)] private float swipeDistance = 35;
        [SerializeField] private Color selected, available, matched, empty, single;
        private GameSession session;
        private MosaicCell[] tiles;
        private (BoardState board, int version, int chosen, int hint) displayed;
        private int? pointer;
        private Vector2 origin;

        internal void Bind(GameSession game)
        {
            pointer = null;
            session = game;
            tiles = GetComponentsInChildren<MosaicCell>(true);
            foreach (var tile in tiles) tile.Bind(this);
        }

        private void OnDisable() => pointer = null;

        internal void Press(PointerEventData e)
        {
            if (pointer.HasValue || session.Screen != GameScreen.Play ||
                e.button != PointerEventData.InputButton.Left) return;
            pointer = e.pointerId;
            origin = e.position;
        }

        internal void Release(PointerEventData e, Vector2Int position, bool inside)
        {
            if (pointer != e.pointerId) return;
            pointer = null;
            if (session.Screen != GameScreen.Play) return;
            Vector2 delta = (e.position - origin) / transform.lossyScale.x;
            if (delta.magnitude <= swipeDistance)
            {
                if (inside) session.TapCell(position.x, position.y);
            }
            else if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
            {
                if (delta.x > 0) session.Undo();
                else session.Redo();
            }
            else if (delta.y < 0) session.UseHint();
        }

        internal void Show(RectTransform slot)
        {
            if (transform.parent != slot) transform.SetParent(slot, false);
            var current = (session.Board, session.Board.Version, session.SelectedSingle, session.HintPiece);
            if (displayed == current) return;
            RefreshBoard(session.Board, session.SelectedSingle, session.HintPiece);
            displayed = current;
        }

        private void RefreshBoard(BoardState state, int chosen, int suggested)
        {
            int n = state.Puzzle.Size;
            var cells = state.CreateDisplayCells();
            for (int i = 0; i < tiles.Length; i++)
            {
                var t = tiles[i];
                t.gameObject.SetActive(i < cells.Length);
                if (i >= cells.Length) continue;
                int id = cells[i];
                Color color = id < 0 ? single : state.IsJoined(id) ? matched : empty;
                if (id >= 0 && state.CanJoin(chosen, id)) color = id == suggested ? selected : available;
                if (id <= -2 && id == -chosen-2) color = selected;
                t.Display(i, n, cells, color);
            }
        }
    }
}
