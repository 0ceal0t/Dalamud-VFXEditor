using System.Collections.Generic;
using System.Numerics;
using VfxEditor.Ui.Interfaces;

namespace VfxEditor.Utils {
    public class WorkspaceItemMeta {
        public readonly Dictionary<string, string> Renaming;
        public readonly Dictionary<string, Vector2> Position;

        // Either can be missing in older workspaces
        public WorkspaceItemMeta( Dictionary<string, string> renaming, Dictionary<string, Vector2> position ) {
            Renaming = renaming ?? [];
            Position = position ?? [];
        }

        public WorkspaceItemMeta( IEnumerable<IWorkspaceUiItem> items ) : this( null, null ) => Read( items );

        private void Read( IEnumerable<IWorkspaceUiItem> items ) {
            foreach( var item in items ) {
                var id = item.GetWorkspaceId();
                if( !string.IsNullOrEmpty( item.GetRenamed() ) ) Renaming[id] = item.GetRenamed();
                if( item is IWorkspacePositionItem positionItem && positionItem.GetPosition() is Vector2 position ) Position[id] = position;
                Read( item.GetWorkspaceChildren() );
            }
        }

        public void ApplyTo( IEnumerable<IWorkspaceUiItem> items ) {
            foreach( var item in items ) {
                var id = item.GetWorkspaceId();
                if( Renaming.TryGetValue( id, out var renamed ) ) item.SetRenamed( renamed );
                if( item is IWorkspacePositionItem positionItem && Position.TryGetValue( id, out var position ) ) positionItem.SetPosition( position );
                ApplyTo( item.GetWorkspaceChildren() );
            }
        }
    }
}