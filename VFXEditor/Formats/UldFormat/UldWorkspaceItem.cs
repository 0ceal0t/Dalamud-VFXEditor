using System.Collections.Generic;
using VfxEditor.Parsing;
using VfxEditor.Parsing.Int;
using VfxEditor.Ui.Interfaces;

namespace VfxEditor.Formats.UldFormat {
    public abstract class UldWorkspaceItem : IWorkspaceUiItem {
        public readonly ParsedUInt Id = new( "Id", 1, size: 4 );
        public string Renamed { get; set; } = "";

        public UldWorkspaceItem( uint id ) {
            Id.Value = id;
        }

        public int GetIdx() => ( int )Id.Value;

        public void SetIdx( int idx ) { Id.Value = ( uint )idx; }

        public abstract void Draw();

        public string GetText() => this.GetRenamedText();

        public abstract string GetDefaultText();

        public abstract string GetWorkspaceId();

        public virtual IEnumerable<IWorkspaceUiItem> GetWorkspaceChildren() => [];

        public static uint GetNextId<T>( List<T> items, uint defaultId = 1 ) where T : UldWorkspaceItem {
            if( items.Count == 0 ) return defaultId;
            return items[^1].Id.Value + 1;
        }
    }
}