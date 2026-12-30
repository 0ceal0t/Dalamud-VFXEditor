using Dalamud.Bindings.ImGui;
using System;
using System.Numerics;
using VfxEditor.Data;
using VfxEditor.Ui.NodeGraphViewer.Canvas;
using VfxEditor.Ui.NodeGraphViewer.Nodes;

namespace VfxEditor.Ui.NodeGraphViewer.Utils {
    public static class NodeDrawing {
        private const float FocusPadding = 20f;

        public static void DrawGrid( ImDrawListPtr drawList, Area area, Vector2 origin, float scaling, GridSnapData snapData = null ) {
            drawList.AddRectFilled( area.Start, area.End, GetColor( NodeUtils.Colors.Grid, 0.13f ) );

            DrawGridLines( drawList, area, origin, Plugin.Configuration.NodeGraphUnitGridSmall, scaling, 1f, null );
            DrawGridLines( drawList, area, origin, Plugin.Configuration.NodeGraphUnitGridLarge, scaling, 2f, snapData );
        }

        private static void DrawGridLines( ImDrawListPtr drawList, Area area, Vector2 origin, float size, float scaling, float thickness, GridSnapData snapData ) {
            var color = GetColor( NodeUtils.Colors.Grid, 0.05f );
            var step = Math.Max( size, Configuration.NodeGraphMinGrid ) * scaling;
            var start = area.Start + new Vector2( ( origin.X - area.Start.X ) % step, ( origin.Y - area.Start.Y ) % step );

            for( var i = 0; i < ( area.End.X - start.X ) / step; i++ ) {
                var x = start.X + i * step;
                drawList.AddLine( new( x, area.Start.Y ), new( x, area.End.Y ), color, thickness );
                snapData?.X.Add( x );
            }
            for( var i = 0; i < ( area.End.Y - start.Y ) / step; i++ ) {
                var y = start.Y + i * step;
                drawList.AddLine( new( area.Start.X, y ), new( area.End.X, y ), color, thickness );
                snapData?.Y.Add( y );
            }
        }

        public static void DrawNode( ImDrawListPtr drawList, Vector2 start, Vector2 end, float scaling, NodeStyle style, bool selected ) {
            // outline
            drawList.AddRect( start, end, GetColor( style.ColorFg, selected ? 0.7f : 0.2f ), 1, ImDrawFlags.None, ( selected ? 6.5f : 4f ) * scaling );
            // backdrop
            drawList.AddRectFilled( start, end, ImGui.ColorConvertFloat4ToU32( style.ColorBg ) );
        }

        // Shrinks towards the node and fades out as the percent goes from 0 to 1
        public static void DrawFocus( ImDrawListPtr drawList, Vector2 start, Vector2 end, NodeStyle style, float percent ) {
            var remaining = 1f - percent;
            var padding = new Vector2( FocusPadding * remaining );
            drawList.AddRect( start - padding, end + padding, GetColor( style.ColorFg, remaining ), 0, ImDrawFlags.None, 2f );
        }

        public static void DrawHandle( ImDrawListPtr drawList, Vector2 start, Vector2 end, NodeStyle style, bool selected ) =>
            drawList.AddRectFilled( start, end, GetColor( style.AccentColor, selected ? style.HandleOpacity.Selected : style.HandleOpacity.Normal ) );

        public static void DrawSlot( ImDrawListPtr drawList, Vector2 position, Vector4 color, NodeStyle style, bool selected, bool hovered = false, bool active = false ) {
            var enlarged = hovered || active;
            var innerRadius = Slot.SlotRadius * ( enlarged ? 2.5f : 1 );
            drawList.AddCircleFilled( position, Slot.SlotRadius * ( enlarged ? 2f : 1 ), GetColor( style.ColorFg, ( selected || enlarged ) ? 1f : 0.7f ) );
            drawList.AddCircleFilled( position, innerRadius * 0.7f, ImGui.ColorConvertFloat4ToU32( style.ColorBg ) );
            drawList.AddCircleFilled( position, innerRadius * 0.5f, GetColor( color, ( selected || active ) ? style.SlotOpacity.Selected : style.SlotOpacity.Normal ) );
        }

        public static void DrawEdge( ImDrawListPtr drawList, Vector2 start, Vector2 end, uint color, float thickness ) {
            var midX = start.X + ( end.X - start.X ) * 0.5f;
            drawList.AddBezierCubic( start, new( midX, start.Y ), new( midX, end.Y ), end, color, thickness );
        }

        public static uint GetColor( Vector4 color, float transparency ) => ImGui.ColorConvertFloat4ToU32( NodeUtils.AdjustTransparency( color, transparency ) );
    }
}