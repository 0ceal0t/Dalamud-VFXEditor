using VfxEditor.FileManager;
using VfxEditor.Select;
using VfxEditor.Select.Formats;

namespace VfxEditor.Formats.PhybFormat {
    public class PhybManagerWindow : FileManagerWindow<PhybDocument, PhybFile> {
        public PhybManagerWindow( PhybManager manager ) : base( manager ) { }

        protected override PhybDocument GetNewDocument() => new( this, NewWriteLocation );

        protected override SelectDialog CreateSelectDialog( string title, bool isSource ) => new PhybSelectDialog( title, this, isSource );
    }
}