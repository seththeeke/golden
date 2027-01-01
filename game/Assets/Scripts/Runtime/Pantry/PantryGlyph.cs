using UnityEngine;
using UnityEngine.UIElements;

namespace Golden.Runtime.Pantry
{
    /// <summary>A cell's corner badge (docs/specs/29-pantry-menu.md rule 3.2.4): a gold check for an owned cell, a grey lock for a locked one, drawn as vector paths.</summary>
    public sealed class PantryGlyph : VisualElement
    {
        private static readonly Color Gold = new Color32(0xE8, 0xB0, 0x4A, 0xFF);
        private static readonly Color Dark = new Color32(0x15, 0x17, 0x1C, 0xFF);
        private static readonly Color Grey = new Color32(0x9A, 0xA0, 0xAA, 0xFF);

        /// <summary>Creates a badge; <paramref name="check"/> draws the check, otherwise the lock.</summary>
        public PantryGlyph(bool check)
        {
            IsCheck = check;
            pickingMode = PickingMode.Ignore;
            AddToClassList("pantry-cell-badge");
            generateVisualContent += Draw;
        }

        /// <summary>True for the owned check, false for the lock.</summary>
        public bool IsCheck { get; }

        private void Draw(MeshGenerationContext context)
        {
            var size = Mathf.Min(contentRect.width, contentRect.height);
            if (size <= 0f)
            {
                return;
            }

            var painter = context.painter2D;
            var center = new Vector2(size / 2f, size / 2f);
            painter.fillColor = IsCheck ? Gold : Dark;
            painter.BeginPath();
            painter.Arc(center, size / 2f, 0f, 360f);
            painter.Fill();
            if (IsCheck)
            {
                painter.strokeColor = Dark;
                painter.lineWidth = size * 0.14f;
                painter.lineCap = LineCap.Round;
                painter.lineJoin = LineJoin.Round;
                painter.BeginPath();
                painter.MoveTo(new Vector2(size * 0.28f, size * 0.52f));
                painter.LineTo(new Vector2(size * 0.44f, size * 0.68f));
                painter.LineTo(new Vector2(size * 0.73f, size * 0.34f));
                painter.Stroke();
                return;
            }

            painter.strokeColor = Grey;
            painter.lineWidth = size * 0.1f;
            painter.BeginPath();
            painter.Arc(new Vector2(size * 0.5f, size * 0.44f), size * 0.15f, 180f, 360f);
            painter.Stroke();
            painter.fillColor = Grey;
            painter.BeginPath();
            painter.MoveTo(new Vector2(size * 0.3f, size * 0.44f));
            painter.LineTo(new Vector2(size * 0.7f, size * 0.44f));
            painter.LineTo(new Vector2(size * 0.7f, size * 0.74f));
            painter.LineTo(new Vector2(size * 0.3f, size * 0.74f));
            painter.ClosePath();
            painter.Fill();
        }
    }
}
