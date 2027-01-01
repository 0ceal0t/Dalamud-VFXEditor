using VfxEditor.FileManager;
using VfxEditor.Select;
using VfxEditor.Select.Formats;

namespace VfxEditor.Formats.PbdFormat {
    public class PbdManager : FileManager<PbdDocument, PbdFile> {
        public PbdManager( PbdManagerGroup group ) : base( group ) { }

        protected override PbdDocument GetNewDocument() => new( this, NewWriteLocation );

        protected override SelectDialog CreateSelectDialog( string title, bool isSource ) => new PbdSelectDialog( title, this, isSource );
    }
}