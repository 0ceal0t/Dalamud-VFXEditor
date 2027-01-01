using Dalamud.Bindings.ImGui;
using System;
using System.Numerics;

namespace VfxEditor.Ui.Components.Timeline {
    public abstract class TimelineDotRow : TimelineItemRow {
        public override void DrawContent( TimelineContext ctx ) {
            var radius = Math.Min( ctx.Height / 2 - 3, 7 );
            var center = ctx.ToScreen( Range.Start, 0.5f );
            var min = center - new Vector2( radius );
            var max = center + new Vector2( radius );
            if( max.X < ctx.ContentMin.X || min.X > ctx.Max.X ) return;

            if( IsContentHovered( ctx, min, max ) ) ctx.Canvas.SetHovered( this, TimelineDragPart.Middle );

            var dotColor = ImGui.GetColorU32( Color ?? Plugin.Configuration.TimelineBarColor );
            ctx.DrawList.AddCircleFilled( center, radius, dotColor, 16 );
            var highlightEdge = ctx.Canvas.GetActivePart( this ) != null || ctx.Canvas.SelectedRow == this;
            ctx.DrawList.AddCircle( center, radius, highlightEdge ? TimelineColors.Highlight : TimelineColors.DotOutline, 16, 1.5f );
        }
    }
}