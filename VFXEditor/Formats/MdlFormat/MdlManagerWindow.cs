using VfxEditor.FileManager;
using VfxEditor.Select;
using VfxEditor.Select.Formats;

namespace VfxEditor.Formats.MdlFormat {
    public unsafe class MdlManagerWindow : FileManagerWindow<MdlDocument, MdlFile> {
        public MdlManagerWindow( MdlManager manager ) : base( manager ) { }

        protected override MdlDocument GetNewDocument() => new( this, NewWriteLocation );

        protected override SelectDialog CreateSelectDialog( string title, bool isSource ) => new MdlSelectDialog( title, this, isSource );
    }
}