using VfxEditor.FileManager;
using VfxEditor.Select;
using VfxEditor.Select.Formats;

namespace VfxEditor.Formats.SklbFormat {
    public class SklbManager : FileManager<SklbDocument, SklbFile> {
        public SklbManager( SklbManagerGroup group ) : base( group ) { }

        protected override SklbDocument GetNewDocument() => new( this, NewWriteLocation );

        protected override SelectDialog CreateSelectDialog( string title, bool isSource ) => new SklbSelectDialog( title, this, isSource );
    }
}