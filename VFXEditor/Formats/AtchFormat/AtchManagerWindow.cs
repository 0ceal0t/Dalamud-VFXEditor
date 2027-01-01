using VfxEditor.FileManager;
using VfxEditor.Select;
using VfxEditor.Select.Formats;

namespace VfxEditor.Formats.AtchFormat {
    public unsafe class AtchManagerWindow : FileManagerWindow<AtchDocument, AtchFile> {
        public AtchManagerWindow( AtchManager manager ) : base( manager ) { }

        protected override AtchDocument GetNewDocument() => new( this, NewWriteLocation );

        protected override SelectDialog CreateSelectDialog( string title, bool isSource ) => new AtchSelectDialog( title, this, isSource );
    }
}