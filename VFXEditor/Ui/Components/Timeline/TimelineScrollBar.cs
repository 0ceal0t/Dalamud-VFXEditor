using Dalamud.Bindings.ImGui;
using System;
using System.Numerics;
using VfxEditor.Utils;

namespace VfxEditor.Ui.Components.Timeline {
    public class TimelineScrollBar {
        private const float HandleWidth = 14f;
        private const float MinThumbWidth = 44f;

        private TimelineDragPart? Dragging = null;
        private float DragMouse;
        private float DragFirst;
        private float DragLast;

        public void Draw( TimelineViewport viewport, float legendWidth, float height ) {
            var min = ImGui.GetCursorScreenPos() + new Vector2( legendWidth, 0 );
            var max = min + new Vector2( viewport.Width, height );
            ImGui.InvisibleButton( "ScrollBar", new Vector2( legendWidth + viewport.Width, height ) );

            var hovered = ImGui.IsItemHovered();
            var mouse = ImGui.GetIO().MousePos.X;

            var thumbWidth = Math.Min( Math.Max( viewport.VisibleFrames / viewport.FrameCount * viewport.Width, MinThumbWidth ), viewport.Width );
            var scrollFrames = Math.Max( viewport.FrameCount - viewport.VisibleFrames, 0 );
            var scrollPixels = viewport.Width - thumbWidth;
            var thumbOffset = scrollFrames > 0 ? ( viewport.FirstFrame - viewport.MinFrame ) / scrollFrames * scrollPixels : 0;

            var thumbMin = new Vector2( min.X + thumbOffset, min.Y + 1 );
            var thumbMax = new Vector2( thumbMin.X + thumbWidth, max.Y - 1 );
            var leftMax = new Vector2( thumbMin.X + HandleWidth, thumbMax.Y );
            var rightMin = new Vector2( thumbMax.X - HandleWidth, thumbMin.Y );

            var onLeft = hovered && UiUtils.MouseOver( thumbMin, leftMax );
            var onRight = hovered && UiUtils.MouseOver( rightMin, thumbMax );
            var onThumb = hovered && UiUtils.MouseOver( thumbMin, thumbMax );

            if( ImGui.IsItemActivated() && onThumb ) {
                Dragging = onLeft ? TimelineDragPart.Left : ( onRight ? TimelineDragPart.Right : TimelineDragPart.Middle );
                DragMouse = mouse;
                DragFirst = viewport.FirstFrame;
                DragLast = Math.Min( viewport.LastFrame, viewport.MaxFrame );
            }
            if( !ImGui.IsItemActive() ) Dragging = null;

            var diff = mouse - DragMouse;
            if( Dragging == TimelineDragPart.Middle ) {
                if( scrollPixels > 0 ) viewport.ScrollTo( DragFirst + diff / scrollPixels * scrollFrames );
            }
            else if( Dragging != null && diff != 0 ) {
                var frames = diff / viewport.Width * viewport.FrameCount;
                if( Dragging == TimelineDragPart.Left ) viewport.ShowFrames( Math.Clamp( DragFirst + frames, viewport.MinFrame, DragLast ), DragLast );
                else viewport.ShowFrames( DragFirst, Math.Clamp( DragLast + frames, DragFirst, viewport.MaxFrame ) );
            }

            var drawList = ImGui.GetWindowDrawList();
            drawList.AddRectFilled( min, max, TimelineColors.ScrollBar, 8 );
            drawList.AddRectFilled( thumbMin, thumbMax, onThumb || Dragging == TimelineDragPart.Middle ? TimelineColors.ScrollThumbActive : TimelineColors.ScrollThumb, 6 );
            drawList.AddRectFilled( thumbMin, leftMax, onLeft || Dragging == TimelineDragPart.Left ? TimelineColors.ScrollHandleActive : TimelineColors.ScrollHandle, 6 );
            drawList.AddRectFilled( rightMin, thumbMax, onRight || Dragging == TimelineDragPart.Right ? TimelineColors.ScrollHandleActive : TimelineColors.ScrollHandle, 6 );
        }
    }
}