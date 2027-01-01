using Dalamud.Bindings.ImGui;
using System.Numerics;
using VfxEditor.Utils;

namespace VfxEditor.Ui.Components.Timeline {
    public readonly struct TimelineContext {
        public readonly TimelineCanvas Canvas;
        public readonly ImDrawListPtr DrawList;
        public readonly Vector2 Min;
        public readonly Vector2 Max;
        public readonly float LegendWidth;
        public readonly float Indent; // Space on the left of the legend for nested rows and their arrows
        public readonly bool CanInteract; // False if something else is on top, or is already being dragged

        public TimelineContext( TimelineCanvas canvas, ImDrawListPtr drawList, Vector2 min, Vector2 max, float legendWidth, float indent, bool canInteract ) {
            Canvas = canvas;
            DrawList = drawList;
            Min = min;
            Max = max;
            LegendWidth = legendWidth;
            Indent = indent;
            CanInteract = canInteract;
        }

        public TimelineViewport Viewport => Canvas.Viewport;

        public Vector2 LegendMin => new( Min.X + Indent, Min.Y );

        public Vector2 LegendMax => new( Min.X + LegendWidth, Max.Y );

        public Vector2 ContentMin => new( Min.X + LegendWidth, Min.Y );

        public float Height => Max.Y - Min.Y;

        public float FrameToX( float frame ) => ContentMin.X + Viewport.FrameToPixel( frame );

        public float XToFrame( float x ) => Viewport.PixelToFrame( x - ContentMin.X );

        // Y goes from 0 (top) to 1 (bottom)
        public Vector2 ToScreen( float frame, float y ) => new( FrameToX( frame ), Min.Y + y * Height );

        public bool IsHovered( Vector2 min, Vector2 max ) => CanInteract && UiUtils.MouseOver( min, max );

        public bool IsClicked( Vector2 min, Vector2 max ) => IsHovered( min, max ) && ImGui.IsMouseClicked( ImGuiMouseButton.Left );
    }
}