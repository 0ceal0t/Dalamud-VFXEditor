using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using System;
using System.Numerics;
using VfxEditor.Utils;

namespace VfxEditor.Ui.Components.Timeline {
    public abstract class TimelineBarRow : TimelineItemRow {
        public override void DrawContent( TimelineContext ctx ) {
            var range = Range;
            var hovered = ctx.Canvas.GetActivePart( this );
            var min = new Vector2( ctx.FrameToX( range.Start ), ctx.Min.Y + 3 );
            var max = new Vector2( range.HasEnd ? ctx.FrameToX( range.End ) : Math.Max( min.X, ctx.Max.X ) + 10, ctx.Max.Y - 2 );
            max.X = Math.Max( max.X, min.X + 2 ); // still visible when zoomed out

            if( max.X >= ctx.ContentMin.X && min.X <= ctx.Max.X ) {
                var barColor = Color ?? Plugin.Configuration.TimelineBarColor;
                barColor.W = 1;
                if( hovered != null && ctx.Canvas.SelectedRow != this ) barColor = Vector4.Min( barColor + new Vector4( 0.125f ), new Vector4( 1 ) );
                ctx.DrawList.AddRectFilled( min, max, ImGui.GetColorU32( barColor ), 2 );
                ctx.DrawList.AddRect( min, max, TimelineColors.Outline, 2 );

                // Always leave some space in the middle for moving
                var handle = Math.Min( ctx.Viewport.PixelsPerFrame / 2, ( max.X - min.X ) / 3 );
                var leftMax = new Vector2( min.X + handle, max.Y );
                var rightMin = new Vector2( max.X - handle, min.Y );

                if( IsContentHovered( ctx, min, max ) ) {
                    var part = TimelineDragPart.Middle;
                    if( UiUtils.MouseOver( min, leftMax ) ) part = TimelineDragPart.Left;
                    else if( range.HasEnd && UiUtils.MouseOver( rightMin, max ) ) part = TimelineDragPart.Right;
                    ctx.Canvas.SetHovered( this, part );
                }

                if( hovered == TimelineDragPart.Left ) DrawHandle( ctx.DrawList, min, leftMax );
                if( hovered == TimelineDragPart.Right ) DrawHandle( ctx.DrawList, rightMin, max );
            }

            if( !range.HasEnd ) {
                ctx.DrawList.AddText( UiBuilder.IconFont, 12, new Vector2( ctx.Max.X - 22, ctx.Min.Y + ( ctx.Height - 12 ) / 2 + 1 ), TimelineColors.Infinity, FontAwesomeIcon.Infinity.ToIconString() );
            }
        }

        private static void DrawHandle( ImDrawListPtr drawList, Vector2 startPos, Vector2 endPos ) {
            drawList.AddRectFilled( startPos, endPos, TimelineColors.Highlight, 2 );
            drawList.AddRect( startPos, endPos, TimelineColors.Outline, 2 );
        }
    }
}