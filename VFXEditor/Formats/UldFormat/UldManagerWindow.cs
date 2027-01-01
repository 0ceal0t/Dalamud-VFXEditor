using VfxEditor.FileManager;
using VfxEditor.Select;
using VfxEditor.Select.Formats;

namespace VfxEditor.Formats.UldFormat {
    public unsafe class UldManagerWindow : FileManagerWindow<UldDocument, UldFile> {
        public UldManagerWindow( UldManager manager ) : base( manager ) { }

        protected override UldDocument GetNewDocument() => new( this, NewWriteLocation );

        protected override SelectDialog CreateSelectDialog( string title, bool isSource ) => new UldSelectDialog( title, this, isSource );
    }
}