using VfxEditor.FileManager;
using VfxEditor.Select;
using VfxEditor.Select.Formats;

namespace VfxEditor.Formats.AtchFormat {
    public unsafe class AtchManager : FileManager<AtchDocument, AtchFile> {
        public AtchManager( AtchManagerGroup group ) : base( group ) { }

        protected override AtchDocument GetNewDocument() => new( this, NewWriteLocation );

        protected override SelectDialog CreateSelectDialog( string title, bool isSource ) => new AtchSelectDialog( title, this, isSource );
    }
}