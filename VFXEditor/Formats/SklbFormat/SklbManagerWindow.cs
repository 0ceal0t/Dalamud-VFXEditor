using VfxEditor.FileManager;
using VfxEditor.Select;
using VfxEditor.Select.Formats;

namespace VfxEditor.Formats.SklbFormat {
    public class SklbManagerWindow : FileManagerWindow<SklbDocument, SklbFile> {
        public SklbManagerWindow( SklbManager manager ) : base( manager ) { }

        protected override SklbDocument GetNewDocument() => new( this, NewWriteLocation );

        protected override SelectDialog CreateSelectDialog( string title, bool isSource ) => new SklbSelectDialog( title, this, isSource );
    }
}