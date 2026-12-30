using Dalamud.Interface;
using Dalamud.Bindings.ImGui;
using System.Numerics;
using VfxEditor.Formats.AvfxFormat.Views.Graph;
using VfxEditor.Ui.Interfaces;
using VfxEditor.Ui.NodeGraphViewer.Nodes;
using VfxEditor.Ui.NodeGraphViewer.Utils;
using VfxEditor.Utils;

namespace VfxEditor.Formats.AvfxFormat.Nodes {
    public class UiNodeGraphView : IUiItem {
        public AvfxFile File;
        public AvfxNode Node;
        private static readonly Vector2 BoxSize = new( 160, 30 );
        private static readonly Vector2 Spacing = new( 200, 100 );
        private static readonly Vector2 TextOffset = new( 10, 5 );
        // Same sides as AvfxGraphNode, the nodes which use this one are to the right of it
        private static readonly Vector2 InputOffset = new( 0, 15 );
        private static readonly Vector2 OutputOffset = new( 160, 15 );

        private readonly NodeStyle Style = new( BoxSize, Vector2.Zero );

        private bool ViewDrag = false;
        private Vector2 LastDragPos;
        private Vector2 Offset = new( 20, 20 );

        public UiNodeGraphView( AvfxFile file, AvfxNode node ) {
            File = file;
            Node = node;
        }

        public void Draw() {
            if( File.GraphView.IsDrawingNode ) return;

            if( Node.Graph == null || Node.Graph.Outdated ) {
                Node.Graph = new UiNodeGraph( Node );
            }
            if( Node.Graph.Cycle ) {
                ImGui.TextColored( UiUtils.RED_COLOR, "WARNING: CYCLICAL" );
                return;
            }

            if( !ImGui.CollapsingHeader( "Node Graph", ImGuiTreeNodeFlags.DefaultOpen ) ) return;

            // now the fun (tm) begins
            var space = ImGui.GetContentRegionAvail();
            var Size = new Vector2( space.X, 150 );
            var drawList = ImGui.GetWindowDrawList();

            ImGui.BeginGroup();

            ImGui.InvisibleButton( "##NodeEmpty", Size );
            var canvasTopLeft = ImGui.GetItemRectMin();
            var canvasBottomRight = ImGui.GetItemRectMax();
            drawList.PushClipRect( canvasTopLeft, canvasBottomRight, true );

            var origin = canvasTopLeft + Offset;
            NodeDrawing.DrawGrid( drawList, new( canvasTopLeft, Size ), origin, 1f );
            drawList.AddRect( canvasTopLeft, canvasBottomRight, ImGui.GetColorU32( ImGuiCol.Border ) );

            var edgeColor = NodeDrawing.GetColor( NodeUtils.Colors.NodeEdge, 0.5f );
            var edgeThickness = Plugin.Configuration.NodeGraphEdgeThickness;

            foreach( var item in Node.Graph.Graph.Values ) {
                var start = origin + GetPos( item ) + OutputOffset;
                foreach( var next in item.Next ) {
                    var nextItem = Node.Graph.Graph[next];
                    var end = origin + GetPos( nextItem ) + InputOffset;

                    if( nextItem.Level - item.Level > 1 && nextItem.Level2 == item.Level2 ) { // go around the nodes in between
                        var diff = end.X - start.X;
                        drawList.AddBezierCubic( start, start + new Vector2( diff * 0.1f, 50 ), start + new Vector2( diff * 0.9f, 50 ), end, edgeColor, edgeThickness );
                    }
                    else NodeDrawing.DrawEdge( drawList, start, end, edgeColor, edgeThickness );
                }
            }

            foreach( var (node, item) in Node.Graph.Graph ) {
                var pos = origin + GetPos( item );
                var current = node == Node;

                AvfxGraphNode.SetStyle( Style, node );
                NodeDrawing.DrawNode( drawList, pos, pos + BoxSize, 1f, Style, current );
                NodeDrawing.DrawHandle( drawList, pos, pos + BoxSize, Style, current );

                drawList.AddText( pos + TextOffset, ImGui.GetColorU32( ImGuiCol.Text ), TrimText( node.GetText() ) );

                var buttonPos = pos + new Vector2( BoxSize.X - 22, TextOffset.Y + 3 );
                var buttonOver = ImGui.IsMouseHoveringRect( canvasTopLeft, canvasBottomRight ) && ImGui.IsMouseHoveringRect( buttonPos, buttonPos + new Vector2( 20 ) );

                drawList.AddText( UiBuilder.IconFont, 12, buttonPos, buttonOver ? ImGui.ColorConvertFloat4ToU32( Style.ColorBg ) : 0xFFFFFFFF, FontAwesomeIcon.Share.ToIconString() );
                if( buttonOver && ImGui.IsMouseClicked( ImGuiMouseButton.Left ) && ImGui.IsItemFocused() ) {
                    File.SelectItem( node ); // navigate to node
                }

                if( item.Level > 0 ) NodeDrawing.DrawSlot( drawList, pos + InputOffset, Style.AccentColor, Style, current );
                if( item.Next.Count > 0 ) NodeDrawing.DrawSlot( drawList, pos + OutputOffset, Style.AccentColor, Style, current );
            }

            // HOW ABOUT DRAGGING THE VIEW?
            if( ImGui.IsItemActive() && ImGui.IsMouseDragging( ImGuiMouseButton.Left ) ) {
                var d = ImGui.GetMouseDragDelta();
                if( ViewDrag ) {
                    var delta = d - LastDragPos;
                    Offset += delta;
                }
                ViewDrag = true;
                LastDragPos = d;
            }
            else {
                ViewDrag = false;
            }

            drawList.PopClipRect();
            ImGui.EndGroup();
            ImGui.SetCursorPosY( ImGui.GetCursorPosY() + 5 );
        }

        private static string TrimText( string text ) {
            var allowedWidth = BoxSize.X - TextOffset.X - 25;
            if( ImGui.CalcTextSize( text ).X <= allowedWidth ) return text;

            var ellipWidth = ImGui.CalcTextSize( "..." ).X;
            for( var i = 0; i < text.Length; i++ ) {
                var subText = text[0..^i];
                if( ( ellipWidth + ImGui.CalcTextSize( subText ).X ) <= allowedWidth ) return subText + "...";
            }

            return "";
        }

        private static Vector2 GetPos( UiNodeGraphItem item ) => new( Spacing.X * item.Level, Spacing.Y * item.Level2 );
    }
}