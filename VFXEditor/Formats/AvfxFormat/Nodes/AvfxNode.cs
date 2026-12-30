using Dalamud.Bindings.ImGui;
using System.Collections.Generic;
using System.Numerics;
using VfxEditor.Formats.AvfxFormat.Nodes.Select;
using VfxEditor.Formats.AvfxFormat.Workspace;
using VfxEditor.Ui.Interfaces;
using VfxEditor.Ui.NodeGraphViewer.Nodes;

namespace VfxEditor.Formats.AvfxFormat.Nodes {
    public abstract class AvfxNode : AvfxWorkspaceItem, IWorkspacePositionItem {
        public readonly AvfxFile File;
        public uint GraphColor;
        public UiNodeGraph Graph = null;
        private Vector2? SavedPosition = null; // from the workspace, until the node is added to the graph

        // One entry per link, so the same node can appear more than once
        public readonly List<AvfxNode> ChildNodes = [];
        public readonly List<AvfxNodeSelect> Parents = [];

        public readonly List<AvfxNodeSelect> Selectors = [];

        public bool IsDeleted { get; private set; } = false;
        private readonly List<AvfxNodeSelect> DisconnectedParents = []; // to restore when the deletion is undone

        public AvfxNode( AvfxFile file, string avfxName, uint graphColor ) : base( avfxName ) {
            File = file;
            GraphColor = graphColor;
        }

        // When the node is deleted. Parents keep this node selected, but treat it as "nothing selected" until it is reconnected
        public void Disconnect() {
            if( IsDeleted ) return;
            IsDeleted = true;
            Selectors.ForEach( x => x.UpdateAttached() );

            DisconnectedParents.AddRange( Parents );
            DisconnectedParents.ForEach( x => x.UnlinkParentChild( this ) );
        }

        // When the deletion is undone
        public void Reconnect() {
            if( !IsDeleted ) return;
            IsDeleted = false;
            Selectors.ForEach( x => x.UpdateAttached() );

            DisconnectedParents.ForEach( x => x.LinkParentChild( this ) );
            DisconnectedParents.Clear();
        }

        public virtual void ShowTooltip() { }

        public bool IsChildOf( AvfxNode parent ) => IsChildOf( parent, [] );

        private bool IsChildOf( AvfxNode parent, HashSet<AvfxNode> visited ) {
            if( this == parent ) return true;
            if( !visited.Add( this ) ) return false; // already checked, or the file contains a cycle

            foreach( var p in Parents ) {
                if( p.Node.IsChildOf( parent, visited ) ) return true;
            }

            return false;
        }

        public void GraphOutdated() => GraphOutdated( [] );

        private void GraphOutdated( HashSet<AvfxNode> visited ) {
            if( !visited.Add( this ) ) return;
            Graph?.NowOutdated();
            ChildNodes.ForEach( x => x.GraphOutdated( visited ) );
        }

        public Vector2? GetPosition() => File.GraphView.Graph.GetPosition( this ) ?? SavedPosition;

        public void SetPosition( Vector2? position ) => SavedPosition = position;

        public virtual void DrawNodeBody( ImDrawListPtr drawList, float canvasScaling, Vector2 nodePos, Vector2 nodeSize, NodeStyle style ) { }

        public virtual Vector2? GetNodeBodySize() => null;
    }
}