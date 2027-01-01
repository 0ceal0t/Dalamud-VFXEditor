using VfxEditor.FileManager;
using VfxEditor.Select;
using VfxEditor.Select.Formats;

namespace VfxEditor.Formats.PbdFormat {
    public class PbdManagerWindow : FileManagerWindow<PbdDocument, PbdFile> {
        public PbdManagerWindow( PbdManager manager ) : base( manager ) { }

        protected override PbdDocument GetNewDocument() => new( this, NewWriteLocation );

        protected override SelectDialog CreateSelectDialog( string title, bool isSource ) => new PbdSelectDialog( title, this, isSource );
    }
}