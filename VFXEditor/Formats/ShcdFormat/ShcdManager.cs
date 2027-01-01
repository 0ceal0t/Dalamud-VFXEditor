using VfxEditor.FileManager;
using VfxEditor.Select;
using VfxEditor.Select.Formats;

namespace VfxEditor.Formats.ShcdFormat {
    public unsafe class ShcdManager : FileManager<ShcdDocument, ShcdFile> {
        public ShcdManager( ShcdManagerGroup group ) : base( group ) { }

        protected override ShcdDocument GetNewDocument() => new( this, NewWriteLocation );

        protected override SelectDialog CreateSelectDialog( string title, bool isSource ) => new ShcdSelectDialog( title, this, isSource );
    }
}