using VfxEditor.FileManager;
using VfxEditor.Select;
using VfxEditor.Select.Formats;

namespace VfxEditor.Formats.PapFormat {
    public class PapManager : FileManager<PapDocument, PapFile> {
        public PapManager( PapManagerGroup group ) : base( group ) { }

        protected override PapDocument GetNewDocument() => new( this, NewWriteLocation );

        protected override SelectDialog CreateSelectDialog( string title, bool isSource ) => new PapSelectDialog( title, this, isSource );
    }
}