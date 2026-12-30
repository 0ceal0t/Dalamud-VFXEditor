using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using VfxEditor.Data.Command;
using VfxEditor.Formats.AvfxFormat.Nodes;
using VfxEditor.Formats.AvfxFormat.Views.Nodes;
using VfxEditor.Ui.NodeGraphViewer;
using VfxEditor.Ui.NodeGraphViewer.Commands;
using VfxEditor.Utils;

namespace VfxEditor.Formats.AvfxFormat.Views.Graph {
    public class AvfxGraphViewer : NodeGraphViewer<AvfxGraphNode, AvfxGraphSlot> {
        private static readonly Vector2 OrganizePadding = new( 30, 30 );

        private readonly AvfxFile File;

        private readonly Dictionary<AvfxNode, AvfxGraphNode> GraphNodes = [];

        private bool ShowEmpty = true;
        private bool Initialized = false;
        private bool OrganizeRequested = false;

        public AvfxGraphViewer( AvfxFile file ) {
            File = file;
        }

        public AvfxGraphNode GetGraphNode( AvfxNode item ) => item == null ? null : GraphNodes.GetValueOrDefault( item );

        // Null if the node hasn't been added to the graph yet
        public Vector2? GetPosition( AvfxNode item ) => GetGraphNode( item ) is AvfxGraphNode node ? Canvas.Map.GetNodeRelaPos( node ) : null;

        protected override void PreDraw() {
            var items = File.NodeGroupSet.GetNodes();

            var existing = items.ToHashSet();
            foreach( var node in Canvas.Nodes.Where( x => !existing.Contains( x.Item ) ).ToList() ) Canvas.DetachNode( node );

            var displayed = Canvas.Nodes.ToHashSet();
            List<AvfxGraphNode> placed = []; // saved in the workspace, or was in the graph before
            List<AvfxGraphNode> unplaced = [];
            foreach( var item in items ) {
                if( !GraphNodes.TryGetValue( item, out var node ) ) {
                    node = new( this, item );
                    GraphNodes[item] = node;
                }
                node.Update( ShowEmpty );
                if( displayed.Contains( node ) ) continue;

                var position = item.GetPosition();
                if( position != null ) Canvas.Map.SetNodePosition( node, position.Value );
                ( position == null ? unplaced : placed ).Add( node );
            }

            // Add these first, so that the rest can be placed around them
            foreach( var node in placed ) AddNode( node );
            if( !Initialized && placed.Count > 0 ) FocusTopLeft();

            var organizeNew = !Initialized && placed.Count == 0;
            foreach( var node in unplaced ) {
                if( organizeNew ) Canvas.Map.SetNodePosition( node, Vector2.Zero ); // about to be moved anyway
                AddNode( node );
            }

            if( Canvas.Nodes.Count == 0 ) return;
            if( organizeNew ) Organize();
            else if( OrganizeRequested ) {
                var prevState = Canvas.Map.GetState();
                Organize();
                CommandManager.Add( new NodeMapDragCommand( Canvas.Map, prevState ) );
            }
            Initialized = true;
            OrganizeRequested = false;
        }

        private void AddNode( AvfxGraphNode node ) => Canvas.AddNodeWithinView( node, ImGui.GetContentRegionAvail(), false );

        private void Organize() {
            Canvas.Organize();
            FocusTopLeft();
        }

        // Move the top left node to the top left of the view
        private void FocusTopLeft() {
            var first = Canvas.Nodes.OrderBy( x => Canvas.Map.GetNodeRelaPos( x ).Value.X ).ThenBy( x => Canvas.Map.GetNodeRelaPos( x ).Value.Y ).First();
            Canvas.MarkUnneedInitOfs();
            Canvas.Map.FocusOnNode( first, ( ImGui.GetContentRegionAvail() * -0.5f + OrganizePadding ) / Canvas.GetScaling() );
        }

        protected override void DrawUtilsBar() {
            using( var font = ImRaii.PushFont( UiBuilder.IconFont ) ) {
                if( ImGui.Button( FontAwesomeIcon.Plus.ToIconString() ) ) ImGui.OpenPopup( "NewPopup" );
            }

            using( var popup = ImRaii.Popup( "NewPopup" ) ) {
                if( popup ) {
                    DrawNew( File.TimelineView, "Timeline" );
                    DrawNew( File.EmitterView, "Emitter" );
                    DrawNew( File.ParticleView, "Particle" );
                    DrawNew( File.EffectorView, "Effector" );
                    DrawNew( File.BinderView, "Binder" );
                    DrawNew( File.TextureView, "Texture" );
                    DrawNew( File.ModelView, "Model" );
                    ImGui.Separator();
                    if( ImGui.Selectable( "Import" ) ) File.ShowImportDialog();
                }
            }

            ImGui.SameLine();
            using( var font = ImRaii.PushFont( UiBuilder.IconFont ) ) {
                if( ImGui.Button( FontAwesomeIcon.ProjectDiagram.ToIconString() ) ) OrganizeRequested = true;
            }
            UiUtils.Tooltip( "Organize nodes" );

            ImGui.SameLine();
            base.DrawUtilsBar();

            ImGui.SameLine();
            ImGui.Checkbox( "Show Empty Inputs", ref ShowEmpty );
        }

        private void DrawNew<T>( IAvfxNodeView<T> view, string name ) where T : AvfxNode {
            if( ImGui.Selectable( name ) ) File.Import( view.GetDefaultPath() );
        }
    }
}