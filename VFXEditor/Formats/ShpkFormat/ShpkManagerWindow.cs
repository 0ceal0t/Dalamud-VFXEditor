using VfxEditor.FileManager;
using VfxEditor.Select;
using VfxEditor.Select.Formats;

namespace VfxEditor.Formats.ShpkFormat {
    public unsafe class ShpkManagerWindow : FileManagerWindow<ShpkDocument, ShpkFile> {
        public ShpkManagerWindow( ShpkManager manager ) : base( manager ) { }

        protected override ShpkDocument GetNewDocument() => new( this, NewWriteLocation );

        protected override SelectDialog CreateSelectDialog( string title, bool isSource ) => new ShpkSelectDialog( title, this, isSource );
    }
}