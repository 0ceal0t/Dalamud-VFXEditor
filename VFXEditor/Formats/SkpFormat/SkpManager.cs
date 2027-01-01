using VfxEditor.FileManager;
using VfxEditor.Select;
using VfxEditor.Select.Formats;

namespace VfxEditor.Formats.SkpFormat {
    public unsafe class SkpManager : FileManager<SkpDocument, SkpFile> {
        public SkpManager( SkpManagerGroup group ) : base( group ) { }

        protected override SkpDocument GetNewDocument() => new( this, NewWriteLocation );

        protected override SelectDialog CreateSelectDialog( string title, bool isSource ) => new SkpSelectDialog( title, this, isSource );
    }
}