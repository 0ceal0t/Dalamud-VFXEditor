using VfxEditor.FileManager;
using VfxEditor.Select;
using VfxEditor.Select.Formats;

namespace VfxEditor.Formats.MdlFormat {
    public unsafe class MdlManager : FileManager<MdlDocument, MdlFile> {
        public MdlManager( MdlManagerGroup group ) : base( group ) { }

        protected override MdlDocument GetNewDocument() => new( this, NewWriteLocation );

        protected override SelectDialog CreateSelectDialog( string title, bool isSource ) => new MdlSelectDialog( title, this, isSource );
    }
}