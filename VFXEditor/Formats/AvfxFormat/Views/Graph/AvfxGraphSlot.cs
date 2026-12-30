using System;
using System.Collections.Generic;
using System.Numerics;
using VfxEditor.Data.Command;
using VfxEditor.Formats.AvfxFormat.Nodes.Select;
using VfxEditor.Ui.NodeGraphViewer.Nodes;

namespace VfxEditor.Formats.AvfxFormat.Views.Graph {
    public abstract class AvfxGraphSlot : Slot {
        public AvfxGraphSlot( string name ) : base( name ) { }
    }

    public class AvfxGraphInput : AvfxGraphSlot {
        private readonly AvfxGraphViewer Graph;
        private readonly AvfxNodeSelect Select;
        private readonly int SelectIdx;
        private string Label = "";

        public AvfxGraphInput( AvfxGraphViewer graph, AvfxNodeSelect select, int selectIdx ) : base( select.Name ) {
            Graph = graph;
            Select = select;
            SelectIdx = selectIdx;
        }

        public override string GetLabel() => Label;

        protected override Vector4? GetColor() => Select?.GetColor();

        public bool UpdateLabel() {
            var label = Select.GetLabel( SelectIdx );
            if( label == Label ) return false;
            Label = label;
            return true;
        }

        public override List<Slot> GetConnections() {
            var output = Graph.GetGraphNode( Select.GetSelectedNode( SelectIdx ) )?.Output;
            return output == null ? [] : [output];
        }

        public override bool CanConnect( Slot target ) =>
            target.Node is AvfxGraphNode node &&
            node.Item != Select.GetSelectedNode( SelectIdx ) && // already connected
            Select.CanSelect( node.Item );

        public override ICommand GetConnectCommand( Slot target ) => Select.GetSelectCommand( ( ( AvfxGraphNode )target.Node ).Item, SelectIdx );

        public override ICommand GetDisconnectCommand( Slot target ) => Select.GetSelectCommand( null, SelectIdx );
    }

    public class AvfxGraphOutput : AvfxGraphSlot {
        public AvfxGraphOutput() : base( "" ) { }

        public override List<Slot> GetConnections() => [];

        public override bool CanConnect( Slot target ) => false;

        public override ICommand GetConnectCommand( Slot target ) => throw new NotSupportedException();

        public override ICommand GetDisconnectCommand( Slot target ) => throw new NotSupportedException();
    }
}