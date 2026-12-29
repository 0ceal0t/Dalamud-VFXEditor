using System.Collections.Generic;
using VfxEditor.Data.Command;
using VfxEditor.Ui.NodeGraphViewer.Commands;

namespace VfxEditor.Ui.NodeGraphViewer.Nodes {
    public abstract class StoredSlot : Slot {
        public readonly bool AcceptMultiple;
        private Slot SingleConnection;
        private readonly List<Slot> MultiConnections = [];

        public StoredSlot( string name, bool acceptMultiple ) : base( name ) {
            AcceptMultiple = acceptMultiple;
        }

        public override List<Slot> GetConnections() => AcceptMultiple ? [.. MultiConnections] : ( SingleConnection == null ? [] : [SingleConnection] );

        public override ICommand GetConnectCommand( Slot target ) => new NodeSlotCommand( this, target, true );

        public override ICommand GetDisconnectCommand( Slot target ) => new NodeSlotCommand( this, target, false );

        public override bool CanConnect( Slot target ) =>
            !GetConnections().Contains( target ) &&   // already connected
            !target.Node.HasAncestor( Node );         // would create a cycle

        public void Connect( Slot slot ) {
            if( AcceptMultiple ) {
                if( !MultiConnections.Contains( slot ) ) MultiConnections.Add( slot );
                return;
            }
            SingleConnection = slot;
        }

        public void Unconnect( Slot slot ) {
            if( AcceptMultiple ) MultiConnections.Remove( slot );
            else if( SingleConnection == slot ) SingleConnection = null;
        }

        public void Unconnect( Node node ) {
            if( AcceptMultiple ) MultiConnections.RemoveAll( x => x.Node == node );
            else if( SingleConnection?.Node == node ) SingleConnection = null;
        }

        public void SetConnections( List<Slot> slots ) {
            if( AcceptMultiple ) {
                MultiConnections.Clear();
                MultiConnections.AddRange( slots );
                return;
            }
            SingleConnection = slots.Count == 0 ? null : slots[0];
        }
    }
}