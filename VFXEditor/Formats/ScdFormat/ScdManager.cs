using VfxEditor.FileManager;
using VfxEditor.Select;
using VfxEditor.Select.Formats;

namespace VfxEditor.Formats.ScdFormat {
    public class ScdManager : FileManager<ScdDocument, ScdFile> {
        public ScdManager( ScdManagerGroup group ) : base( group ) { }

        protected override ScdDocument GetNewDocument() => new( this, NewWriteLocation );

        protected override SelectDialog CreateSelectDialog( string title, bool isSource ) => new ScdSelectDialog( title, this, isSource );
    }
}