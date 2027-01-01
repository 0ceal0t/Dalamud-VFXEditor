using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using VfxEditor.Data.Command;
using VfxEditor.Ui.Interfaces;
using VfxEditor.Utils;

namespace VfxEditor.Ui.Components.Timeline {
    public abstract class TimelineCanvas : IUiItem {
        private record class Hit( TimelineItemRow Row, TimelineRange Range, TimelineDragPart Part );

        protected virtual float HeaderHeight => 25f;
        protected virtual float LegendWidth => 200f;
        private const float MinHeight = 100f;
        private const float ScrollBarHeight = 14f;
        private const float IndentWidth = 16f;
        private const float CellPadding = 2f;

        public readonly TimelineViewport Viewport = new();
        private readonly TimelineScrollBar ScrollBar = new();

        public TimelineRow SelectedRow { get; protected set; }

        private Hit Hovered; // From the previous frame
        private Hit NextHovered;
        private Hit DragHit;
        private TimelineRange CurrentDragRange;
        private float DragFrame;
        private bool DragMoved;

        private TimelineRow ToRemove;
        private TimelineRow ToAdd;
        private TimelineRow LastAdd;

        private bool IsSplit = false; // If the selected row is displayed below
        private bool ScrollToSelected = false;

        private bool Panning = false;
        private float PanMouse;
        private float PanFrame;

        protected abstract IReadOnlyList<TimelineRow> Rows { get; }

        protected virtual bool CanAdd => false;

        protected virtual void OnAdd() { }

        protected virtual void DrawOverlay( TimelineContext ctx ) { }

        public virtual void Select( TimelineRow row ) {
            SelectedRow = row;
        }

        public void ClearSelected() => Select( null );

        public TimelineDragPart? GetActivePart( TimelineItemRow row ) {
            var hit = DragHit ?? Hovered;
            return hit?.Row == row ? hit?.Part : null;
        }

        public void SetHovered( TimelineItemRow row, TimelineDragPart part ) => NextHovered = new( row, row.Range, part );

        public void RemoveAfterDraw( TimelineRow row ) => ToRemove = row;

        public void AddAfterDraw( TimelineRow row ) => ToAdd = row;

        public void Draw() {
            UpdateSplit();

            var height = ImGui.GetContentRegionAvail().Y;
            DrawCanvas( MathF.Floor( Math.Max( IsSplit ? height / 2 : height, MinHeight ) ) );

            if( ToRemove != null ) {
                ToRemove.Remove();
                ToRemove = null;
            }

            if( ToAdd != null ) {
                ToAdd.OnAdd();
                LastAdd = ToAdd;
                ToAdd = null;
            }

            if( LastAdd != null && !GetAllRows().Contains( LastAdd ) ) LastAdd = null;
            LastAdd?.DrawAddPopup( this );

            if( SelectedRow != null && !GetAllRows().Contains( SelectedRow ) ) ClearSelected();

            if( SelectedRow == null || !IsSplit ) return;

            ImGui.SetCursorPosY( ImGui.GetCursorPosY() + 5 );
            using var child = ImRaii.Child( "Child" );
            SelectedRow.DrawSelected();
        }

        private void UpdateSplit() {
            if( SelectedRow == null ) IsSplit = false;
            else if( !IsSplit ) {
                IsSplit = true;
                ScrollToSelected = true;
            }
        }

        private void DrawCanvas( float height ) {
            using var _ = ImRaii.PushId( "Timeline" );
            using var style = ImRaii.PushStyle( ImGuiStyleVar.ItemSpacing, new Vector2( 0 ) );

            using var padding = ImRaii.PushStyle( ImGuiStyleVar.WindowPadding, new Vector2( 0 ) );
            using var canvas = ImRaii.Child( "Canvas", new Vector2( -1, height ), true, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse );
            padding.Pop(); // Only for the border
            if( !canvas ) return;

            var pos = ImGui.GetCursorScreenPos();
            var width = Math.Max( ImGui.GetContentRegionAvail().X, LegendWidth + 1 ); // always leave some room for the timeline
            var rowsSize = new Vector2( width, height - HeaderHeight - ScrollBarHeight );
            var rows = TimelineRowTree.GetRows( Rows, x => x.SubRows, x => x.IsExpanded );
            var hasScroll = rows.Sum( x => x.Row.Height ) > rowsSize.Y;
            var contentWidth = Math.Max( width - ( hasScroll ? ImGui.GetStyle().ScrollbarSize : 0 ), LegendWidth + 1 );

            UpdateFrames( contentWidth - LegendWidth );
            UpdatePanning( pos, pos + new Vector2( width, height ) );

            ScrollBar.Draw( Viewport, LegendWidth, ScrollBarHeight );
            DrawHeader( contentWidth );

            using( var child = ImRaii.Child( "Rows", rowsSize, false ) ) {
                var rowsMin = pos.Y + ScrollBarHeight + HeaderHeight;
                if( child ) DrawRows( rows, contentWidth, rowsMin, rowsMin + rowsSize.Y );
            }
        }

        private IEnumerable<TimelineRow> GetAllRows() => TimelineRowTree.GetRows( Rows, x => x.SubRows, _ => true ).Select( x => x.Row );

        private void UpdateFrames( float width ) {
            var min = 0;
            var max = 1;
            foreach( var range in GetAllRows().OfType<TimelineItemRow>().Select( x => x.Range ) ) {
                min = Math.Min( min, range.Start );
                max = Math.Max( max, range.End );
            }

            if( DragHit != null ) { // Don't shrink, since then the view would scroll away from the mouse
                min = Math.Min( min, Viewport.MinFrame );
                max = Math.Max( max, Viewport.MaxFrame );
            }

            Viewport.Update( min, max, width );
        }

        private void UpdatePanning( Vector2 min, Vector2 max ) {
            var io = ImGui.GetIO();
            if( !ImGui.IsMouseDown( ImGuiMouseButton.Right ) || !io.KeyAlt ) Panning = false;
            else if( ImGui.IsMouseClicked( ImGuiMouseButton.Right ) && ImGui.IsWindowHovered( ImGuiHoveredFlags.ChildWindows ) && UiUtils.MouseOver( min, max ) ) {
                Panning = true;
                PanMouse = io.MousePos.X;
                PanFrame = Viewport.FirstFrame;
            }

            if( Panning ) Viewport.ScrollTo( PanFrame - ( io.MousePos.X - PanMouse ) / Viewport.PixelsPerFrame );
        }

        private void DrawHeader( float width ) {
            var min = ImGui.GetCursorScreenPos();
            var max = min + new Vector2( width, HeaderHeight );
            var ctx = new TimelineContext( this, ImGui.GetWindowDrawList(), min, max, LegendWidth, 0, false );
            ctx.DrawList.AddRectFilled( min, max, ImGui.GetColorU32( ImGuiCol.TableHeaderBg ) );

            if( CanAdd ) {
                var size = HeaderHeight - 2;
                ImGui.SetCursorScreenPos( new Vector2( ctx.LegendMax.X - size - CellPadding, min.Y + 1 ) );
                if( TimelineRow.DrawIconButton( FontAwesomeIcon.Plus, TimelineColors.Button, new Vector2( size ) ) ) OnAdd();
            }
            ImGui.SetCursorScreenPos( min );
            ImGui.Dummy( max - min );

            ctx.DrawList.PushClipRect( ctx.ContentMin, max, true );
            var labelStep = Viewport.GetLabelStep( 150 );
            foreach( var frame in GetTicks( labelStep ) ) {
                var isLabel = frame % labelStep == 0;
                var x = MathF.Floor( ctx.FrameToX( frame ) );
                var top = HeaderHeight - ( isLabel ? 16 : ( frame % ( labelStep / 2 ) == 0 ? 10 : 6 ) );
                ctx.DrawList.AddLine( new Vector2( x, min.Y + top ), new Vector2( x, max.Y - 1 ), TimelineColors.HeaderLine, 1 );
                if( isLabel ) ctx.DrawList.AddText( new Vector2( x + 3, min.Y ), TimelineColors.HeaderText, $"{frame}" );
            }
            ctx.DrawList.PopClipRect();

            DrawDivider( ctx.DrawList, ctx.ContentMin.X, min.Y, max.Y );
        }

        private static void DrawDivider( ImDrawListPtr drawList, float x, float minY, float maxY ) =>
            drawList.AddRectFilled( new Vector2( x - 1, minY ), new Vector2( x, maxY ), ImGui.GetColorU32( ImGuiCol.TableBorderStrong ) );

        private IEnumerable<int> GetTicks( int labelStep ) {
            var step = labelStep / 10;
            var first = ( int )MathF.Floor( Viewport.PixelToFrame( 0 ) / labelStep ) * labelStep;
            for( var i = first; i <= Viewport.LastFrame; i += step ) {
                if( i >= Viewport.MinFrame ) yield return i;
            }
        }

        private void DrawRows( List<TimelineRowEntry<TimelineRow>> rows, float width, float visibleMin, float visibleMax ) {
            var heights = rows.Select( x => x.Row.Height ).ToList();

            var min = ImGui.GetCursorScreenPos();
            var max = min + new Vector2( width, Math.Max( heights.Sum(), 1 ) );
            var mouse = ImGui.GetIO().MousePos;

            ImGui.SetCursorScreenPos( min with { X = min.X + LegendWidth } );
            ImGui.InvisibleButton( "Content", max - min - new Vector2( LegendWidth, 0 ) );
            var canInteract = ImGui.IsItemHovered() && DragHit == null;

            var drawList = ImGui.GetWindowDrawList();
            var all = new TimelineContext( this, drawList, min, max, LegendWidth, 0, canInteract );

            DrawLegend( rows, heights, min, width, visibleMin, visibleMax );

            drawList.PushClipRect( all.ContentMin, max, true );
            foreach( var frame in GetTicks( Viewport.GetLabelStep( 150 ) ) ) {
                var x = MathF.Floor( all.FrameToX( frame ) );
                drawList.AddLine( new Vector2( x, min.Y ), new Vector2( x, max.Y ), TimelineColors.GridLine, 1 );
            }
            drawList.PopClipRect();

            // ====== ROWS =========

            NextHovered = null;
            var y = min.Y;
            for( var i = 0; i < rows.Count; i++ ) {
                var row = rows[i].Row;
                var rowMin = new Vector2( min.X, y );
                var rowMax = new Vector2( max.X, y + heights[i] );
                y = rowMax.Y;

                if( row == SelectedRow && ScrollToSelected ) {
                    if( rowMin.Y < visibleMin ) ImGui.SetScrollY( rowMin.Y - min.Y );
                    else if( rowMax.Y > visibleMax ) ImGui.SetScrollY( rowMax.Y - min.Y - ( visibleMax - visibleMin ) );
                }

                if( rowMax.Y < visibleMin || rowMin.Y > visibleMax ) continue;

                var rowHovered = canInteract && mouse.Y >= rowMin.Y && mouse.Y < rowMax.Y;
                var ctx = new TimelineContext( this, drawList, rowMin, rowMax, LegendWidth, 0, rowHovered );

                drawList.PushClipRect( ctx.ContentMin, rowMax, true );
                row.DrawContent( ctx );
                drawList.PopClipRect();
            }

            drawList.PushClipRect( all.ContentMin, max, true );
            DrawOverlay( all );
            drawList.PopClipRect();

            DrawDivider( drawList, all.ContentMin.X, visibleMin, visibleMax );

            ScrollToSelected = false;
            UpdateDragging( all );
        }

        private void DrawLegend( List<TimelineRowEntry<TimelineRow>> rows, List<float> heights, Vector2 min, float width, float visibleMin, float visibleMax ) {
            if( rows.Count == 0 ) return;

            using var padding = ImRaii.PushStyle( ImGuiStyleVar.CellPadding, new Vector2( CellPadding, 0 ) );
            ImGui.SetCursorScreenPos( min );
            using var table = ImRaii.Table( "Legend", 4, ImGuiTableFlags.RowBg | ImGuiTableFlags.NoSavedSettings, new Vector2( width, 0 ) );
            if( !table ) return;

            var buttonSize = heights.Min() - 2;
            ImGui.TableSetupColumn( "Text", ImGuiTableColumnFlags.WidthStretch );
            ImGui.TableSetupColumn( "Add", ImGuiTableColumnFlags.WidthFixed, rows.Any( x => x.Row.CanAdd ) ? buttonSize : 1 );
            ImGui.TableSetupColumn( "Remove", ImGuiTableColumnFlags.WidthFixed, rows.Any( x => x.Row.CanRemove ) ? buttonSize : 1 );
            ImGui.TableSetupColumn( "Content", ImGuiTableColumnFlags.WidthFixed, Math.Max( width - LegendWidth - CellPadding, 1 ) ); // Empty, only for the row backgrounds

            var arrowWidth = rows.Any( x => x.HasSubRows ) ? IndentWidth : 0; // Keep everything lined up, even if only some rows have arrows
            var y = min.Y;
            for( var i = 0; i < rows.Count; i++ ) {
                var (row, depth, hasSubRows) = rows[i];
                var rowMin = new Vector2( min.X, y );
                var rowMax = new Vector2( min.X + width, y + heights[i] );
                y = rowMax.Y;

                ImGui.TableNextRow( ImGuiTableRowFlags.None, heights[i] );
                if( rowMax.Y < visibleMin || rowMin.Y > visibleMax ) continue;

                using var _ = ImRaii.PushId( i );
                ImGui.TableNextColumn();
                var ctx = new TimelineContext( this, ImGui.GetWindowDrawList(), rowMin, rowMax, LegendWidth, depth * IndentWidth + arrowWidth, false );
                if( hasSubRows ) DrawArrow( row, ctx );
                row.DrawLegend( ctx );
            }
        }

        private static void DrawArrow( TimelineRow row, TimelineContext ctx ) {
            ImGui.SetCursorScreenPos( ctx.LegendMin + new Vector2( -IndentWidth + CellPadding, 1 ) );
            using var _ = ImRaii.PushId( "Arrow" );
            var icon = row.IsExpanded ? FontAwesomeIcon.CaretDown : FontAwesomeIcon.CaretRight;
            if( TimelineRow.DrawIconButton( icon, TimelineColors.Arrow, new Vector2( IndentWidth, ctx.Height - 2 ) ) ) row.IsExpanded = !row.IsExpanded;
        }

        private void UpdateDragging( TimelineContext ctx ) {
            Hovered = NextHovered;
            var frame = ctx.XToFrame( ImGui.GetIO().MousePos.X );

            if( DragHit == null ) {
                if( Hovered == null ) {
                    if( IsEmptyClicked( ctx ) ) ClearSelected();
                    return;
                }
                if( ImGui.IsMouseDoubleClicked( ImGuiMouseButton.Left ) ) Hovered.Row.OnDoubleClick();
                if( !ImGui.IsMouseClicked( ImGuiMouseButton.Left ) ) return;

                DragHit = Hovered;
                CurrentDragRange = Hovered.Range;
                DragFrame = frame;
                DragMoved = false;
                return;
            }

            DragMoved |= ImGui.IsMouseDragging( ImGuiMouseButton.Left );

            var range = DragHit.Range.Drag( DragHit.Part, DragMoved ? ( int )MathF.Round( frame - DragFrame ) : 0 );
            if( range != CurrentDragRange ) {
                CurrentDragRange = range;
                DragHit.Row.Range = range;
            }

            if( ImGui.IsMouseDown( ImGuiMouseButton.Left ) ) return;
            var dragged = DragHit;
            DragHit = null;
            if( !DragMoved ) Select( dragged.Row );
            else if( CurrentDragRange != dragged.Range ) CommandManager.Add( new TimelineDragCommand( dragged.Row, dragged.Range, CurrentDragRange ) );
        }

        private static bool IsEmptyClicked( TimelineContext ctx ) {
            if( !ImGui.IsMouseClicked( ImGuiMouseButton.Left ) ) return false;
            if( !ImGui.IsWindowHovered( ImGuiHoveredFlags.AllowWhenBlockedByActiveItem ) ) return false; // The rows are active, since they were just clicked

            var mouse = ImGui.GetIO().MousePos;
            return mouse.X < ctx.Max.X && ( mouse.X >= ctx.ContentMin.X || mouse.Y >= ctx.Max.Y ); // Not the scroll bar
        }
    }
}