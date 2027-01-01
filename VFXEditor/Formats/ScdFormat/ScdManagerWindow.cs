using VfxEditor.FileManager;
using VfxEditor.Select;
using VfxEditor.Select.Formats;

namespace VfxEditor.Formats.ScdFormat {
    public class ScdManagerWindow : FileManagerWindow<ScdDocument, ScdFile> {
        public ScdManagerWindow( ScdManager manager ) : base( manager ) { }

        protected override ScdDocument GetNewDocument() => new( this, NewWriteLocation );

        protected override SelectDialog CreateSelectDialog( string title, bool isSource ) => new ScdSelectDialog( title, this, isSource );
    }
}