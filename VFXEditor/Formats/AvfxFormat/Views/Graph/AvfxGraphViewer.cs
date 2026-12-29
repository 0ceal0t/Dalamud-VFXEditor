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
        private bool Organized = false;
        private bool OrganizeRequested = false;

        public AvfxGraphViewer( AvfxFile file ) {
            File = file;
        }

        public AvfxGraphNode GetGraphNode( AvfxNode item ) => item == null ? null : GraphNodes.GetValueOrDefault( item );

        protected override void PreDraw() {
            var items = File.NodeGroupSet.GetNodes();

            var existing = items.ToHashSet();
            foreach( var node in Canvas.Nodes.Where( x => !existing.Contains( x.Item ) ).ToList() ) Canvas.DetachNode( node );

            var displayed = Canvas.Nodes.ToHashSet();
            foreach( var item in items ) {
                if( !GraphNodes.TryGetValue( item, out var node ) ) {
                    node = new( this, item );
                    GraphNodes[item] = node;
                }
                node.Update( ShowEmpty );
                if( displayed.Contains( node ) ) continue;

                if( !Organized ) Canvas.Map.SetNodePosition( node, Vector2.Zero ); // about to be moved anyway
                AddToCanvas( node, false );
            }

            if( Canvas.Nodes.Count == 0 ) return;
            if( !Organized ) Organize();
            else if( OrganizeRequested ) {
                var prevState = Canvas.Map.GetState();
                Organize();
                CommandManager.Add( new NodeMapDragCommand( Canvas.Map, prevState ) );
            }
            Organized = true;
            OrganizeRequested = false;
        }

        private void Organize() {
            Canvas.Organize();

            // Move the top left node to the top left of the view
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

        private void DrawNew<T>( IUiNodeView<T> view, string name ) where T : AvfxNode {
            if( ImGui.Selectable( name ) ) File.Import( view.GetDefaultPath() );
        }
    }
}