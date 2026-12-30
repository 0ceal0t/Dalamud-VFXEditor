using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using System.Linq;
using VfxEditor.Formats.AvfxFormat.Scheduler;
using VfxEditor.Ui.Interfaces;
using VfxEditor.Utils;

namespace VfxEditor.Formats.AvfxFormat.Views.Graph {
    // The graph of every node in the file, with the selected one below it
    public class AvfxGraphView : IUiItem {
        public readonly AvfxFile File;
        public readonly AvfxGraphViewer Graph;

        // So that nodes don't display their own smaller graph as well
        public bool IsDrawingNode { get; private set; } = false;

        public AvfxGraphView( AvfxFile file ) {
            File = file;
            Graph = new( file );
        }

        public void Draw() {
            using var _ = ImRaii.PushId( "Graph" );

            var selectedCount = Graph.Canvas.SelectedNodes.Count;
            var footerSize = selectedCount == 0 ? 0 : ( ImGui.GetContentRegionAvail().Y / 2f );

            using( var graphChild = ImRaii.Child( "GraphChild", new( -1, ImGui.GetContentRegionAvail().Y - footerSize ) ) ) {
                Graph.Draw();
            }

            if( selectedCount == 0 ) return;
            using var selectedChild = ImRaii.Child( "SelectedChild" );
            DrawSelected();
        }

        private void DrawSelected() {
            var selected = Graph.Canvas.SelectedNodes.Select( x => x.Item ).ToList();
            if( selected.Count == 0 ) return;

            ImGui.SetCursorPosY( ImGui.GetCursorPosY() + 5 );

            var removable = selected.Where( x => x is not AvfxScheduler ).ToList();
            using( var font = ImRaii.PushFont( UiBuilder.IconFont ) )
            using( var disabled = ImRaii.Disabled( removable.Count == 0 ) ) {
                if( UiUtils.RemoveButton( FontAwesomeIcon.Trash.ToIconString() ) ) {
                    File.RemoveNodes( removable );
                    return;
                }
            }

            ImGui.SameLine();
            if( selected.Count > 1 ) {
                ImGui.Text( $"{selected.Count} nodes selected" );
                return;
            }

            var item = selected[0];
            using( var font = ImRaii.PushFont( UiBuilder.IconFont ) ) {
                if( ImGui.Button( FontAwesomeIcon.Share.ToIconString() ) ) File.SelectItem( item );
            }
            UiUtils.Tooltip( "Navigate to selected node" );

            ImGui.Separator();

            using var id = ImRaii.PushId( Graph.GetGraphNode( item ).Id );
            IsDrawingNode = true;
            try {
                item.Draw();
            }
            finally {
                IsDrawingNode = false;
            }
        }
    }
}