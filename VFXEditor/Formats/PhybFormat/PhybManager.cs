using VfxEditor.FileManager;
using VfxEditor.Select;
using VfxEditor.Select.Formats;

namespace VfxEditor.Formats.PhybFormat {
    public class PhybManager : FileManager<PhybDocument, PhybFile> {
        public PhybManager( PhybManagerGroup group ) : base( group ) { }

        protected override PhybDocument GetNewDocument() => new( this, NewWriteLocation );

        protected override SelectDialog CreateSelectDialog( string title, bool isSource ) => new PhybSelectDialog( title, this, isSource );
    }
}