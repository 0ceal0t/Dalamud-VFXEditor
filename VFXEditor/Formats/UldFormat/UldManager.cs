using VfxEditor.FileManager;
using VfxEditor.Select;
using VfxEditor.Select.Formats;

namespace VfxEditor.Formats.UldFormat {
    public unsafe class UldManager : FileManager<UldDocument, UldFile> {
        public UldManager( UldManagerGroup group ) : base( group ) { }

        protected override UldDocument GetNewDocument() => new( this, NewWriteLocation );

        protected override SelectDialog CreateSelectDialog( string title, bool isSource ) => new UldSelectDialog( title, this, isSource );
    }
}