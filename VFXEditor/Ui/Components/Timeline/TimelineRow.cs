using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using System;
using System.Collections.Generic;
using System.Numerics;
using VfxEditor.Utils;

namespace VfxEditor.Ui.Components.Timeline {
    public abstract class TimelineRow {
        protected static readonly int[] ButtonOffsets = [0, 28, 48];

        public bool IsExpanded = false;

        public abstract string Text { get; }

        protected virtual Vector4? TextColor => null;

        public virtual float Height => 20f;

        public virtual IEnumerable<TimelineRange> Ranges => [];

        public virtual IReadOnlyList<TimelineRow> SubRows => [];

        public virtual bool? IsEnabled => null;

        public virtual void Toggle() { }

        public virtual bool CanRemove => false;

        public virtual bool CanAdd => false;

        public virtual void Remove() { }

        public virtual void OnAdd() { }

        // For popups opened in OnAdd
        public virtual void DrawAddPopup() { }

        public virtual void OnDoubleClick( ITimelineItem item ) { }

        public virtual void DrawSelected( ITimelineItem item ) { }

        public abstract void DrawContent( TimelineContext ctx );

        public virtual void DrawLegend( TimelineContext ctx ) {
            var checkPos = ctx.LegendMin + new Vector2( 3, 2 );

            var buttonCount = ( CanRemove ? 1 : 0 ) + ( CanAdd ? 1 : 0 );
            var buttonPos = new Vector2( ctx.LegendMax.X - ButtonOffsets[buttonCount], ctx.Min.Y + 2 );
            var addPos = buttonPos; // Always on the left
            var removePos = buttonPos with { X = ctx.LegendMax.X - ButtonOffsets[1] };

            var textPos = ctx.LegendMin + new Vector2( IsEnabled == null ? 5 : 28, 1 );
            var textMax = buttonPos.X;
            var textColor = ctx.Canvas.SelectedRow == this ? Plugin.Configuration.TimelineSelectedColor : TextColor;
            ctx.DrawList.AddText( textPos, textColor == null ? TimelineColors.Text : ImGui.GetColorU32( textColor.Value ), TrimText( Text, textMax - textPos.X - 3 ) );

            if( IsEnabled != null && DrawCheckbox( ctx, checkPos, IsEnabled.Value ) ) Toggle();
            else if( CanAdd && DrawAddRemove( ctx, addPos, true ) ) {
                ctx.Canvas.AddAfterDraw( this );
            }
            else if( CanRemove && DrawAddRemove( ctx, removePos, false ) ) {
                ctx.Canvas.RemoveAfterDraw( this );
            }
            else if( ctx.IsClicked( ctx.LegendMin, ctx.LegendMax ) ) {
                var item = this as ITimelineItem;
                ctx.Canvas.Select( this, item );
                if( ImGui.IsMouseDoubleClicked( ImGuiMouseButton.Left ) ) OnDoubleClick( item );
            }
        }

        // ====== ITEMS ==========

        protected void DrawBar( ITimelineItem item, TimelineContext ctx, Vector4? color = null ) {
            var range = item.Range;
            var hovered = ctx.Canvas.GetActivePart( item );
            var min = new Vector2( ctx.FrameToX( range.Start ), ctx.Min.Y + 3 );
            var max = new Vector2( range.HasEnd ? ctx.FrameToX( range.End ) : Math.Max( min.X, ctx.Max.X ) + 10, ctx.Max.Y - 2 );
            max.X = Math.Max( max.X, min.X + 2 ); // still visible when zoomed out

            if( max.X >= ctx.ContentMin.X && min.X <= ctx.Max.X ) {
                var barColor = color ?? Plugin.Configuration.TimelineBarColor;
                barColor.W = 1;
                if( hovered != null && item != ctx.Canvas.SelectedItem ) barColor = Vector4.Min( barColor + new Vector4( 0.125f ), new Vector4( 1 ) );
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
                    ctx.Canvas.SetHovered( this, item, part );
                }

                if( hovered == TimelineDragPart.Left ) DrawHandle( ctx.DrawList, min, leftMax );
                if( hovered == TimelineDragPart.Right ) DrawHandle( ctx.DrawList, rightMin, max );
            }

            if( !range.HasEnd ) {
                ctx.DrawList.AddText( UiBuilder.IconFont, 12, new Vector2( ctx.Max.X - 22, ctx.Min.Y + 5 ), TimelineColors.Infinity, FontAwesomeIcon.Infinity.ToIconString() );
            }
        }

        protected static void DrawHandle( ImDrawListPtr drawList, Vector2 startPos, Vector2 endPos ) {
            drawList.AddRectFilled( startPos, endPos, TimelineColors.Highlight, 2 );
            drawList.AddRect( startPos, endPos, TimelineColors.Outline, 2 );
        }

        protected void DrawDot( ITimelineItem item, TimelineContext ctx, Vector4? color = null ) {
            var radius = Math.Min( ctx.Height / 2 - 3, 7 );
            var center = ctx.ToScreen( item.Range.Start, 0.5f );
            var min = center - new Vector2( radius );
            var max = center + new Vector2( radius );
            if( max.X < ctx.ContentMin.X || min.X > ctx.Max.X ) return;

            if( IsContentHovered( ctx, min, max ) ) ctx.Canvas.SetHovered( this, item, TimelineDragPart.Middle );

            var dotColor = ImGui.GetColorU32( color ?? Plugin.Configuration.TimelineBarColor );
            ctx.DrawList.AddCircleFilled( center, radius, dotColor, 16 );
            var highlightEdge = ctx.Canvas.GetActivePart( item ) != null || item == ctx.Canvas.SelectedItem;
            ctx.DrawList.AddCircle( center, radius, highlightEdge ? TimelineColors.Highlight : TimelineColors.DotOutline, 16, 1.5f );
        }

        private static bool IsContentHovered( TimelineContext ctx, Vector2 min, Vector2 max ) =>
            ctx.IsHovered( ctx.ContentMin, ctx.Max ) && UiUtils.MouseOver( min, max );

        private static readonly Vector2 ButtonSize = new( 16 );

        private static string TrimText( string text, float width ) {
            if( ImGui.CalcTextSize( text ).X <= width ) return text;
            var length = text.Length;
            while( length > 0 && ImGui.CalcTextSize( text[..length] + "..." ).X > width ) length--;
            return text[..length] + "...";
        }

        private static uint GetButtonColor( TimelineContext ctx, Vector2 pos ) =>
            ctx.IsHovered( pos, pos + ButtonSize ) ? ImGui.GetColorU32( Plugin.Configuration.TimelineSelectedColor ) : TimelineColors.Button;

        public static bool DrawAddRemove( TimelineContext ctx, Vector2 pos, bool add ) {
            var max = pos + ButtonSize;
            var mid = pos + ButtonSize / 2 - new Vector2( 0.5f );
            var color = GetButtonColor( ctx, pos );
            ctx.DrawList.AddRect( pos, max, color, 4 );
            ctx.DrawList.AddLine( new Vector2( pos.X + 3, mid.Y ), new Vector2( max.X - 3, mid.Y ), color, 2 );
            if( add ) ctx.DrawList.AddLine( new Vector2( mid.X, pos.Y + 3 ), new Vector2( mid.X, max.Y - 3 ), color, 2 );
            return ctx.IsClicked( pos, max );
        }

        public static bool DrawCheckbox( TimelineContext ctx, Vector2 pos, bool on ) {
            var max = pos + ButtonSize;
            var color = GetButtonColor( ctx, pos );
            ctx.DrawList.AddRect( pos, max, color, 4 );
            if( on ) ctx.DrawList.AddRectFilled( pos + new Vector2( 2 ), max - new Vector2( 2 ), color, 4 );
            return ctx.IsClicked( pos, max );
        }
    }
}