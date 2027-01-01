using VfxEditor.FileManager;
using VfxEditor.Select;
using VfxEditor.Select.Formats;

namespace VfxEditor.Formats.PapFormat {
    public class PapManagerWindow : FileManagerWindow<PapDocument, PapFile> {
        public PapManagerWindow( PapManager manager ) : base( manager ) { }

        protected override PapDocument GetNewDocument() => new( this, NewWriteLocation );

        protected override SelectDialog CreateSelectDialog( string title, bool isSource ) => new PapSelectDialog( title, this, isSource );
    }
}