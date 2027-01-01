using VfxEditor.FileManager;
using VfxEditor.Select;
using VfxEditor.Select.Formats;

namespace VfxEditor.Formats.SkpFormat {
    public unsafe class SkpManagerWindow : FileManagerWindow<SkpDocument, SkpFile> {
        public SkpManagerWindow( SkpManager manager ) : base( manager ) { }

        protected override SkpDocument GetNewDocument() => new( this, NewWriteLocation );

        protected override SelectDialog CreateSelectDialog( string title, bool isSource ) => new SkpSelectDialog( title, this, isSource );
    }
}