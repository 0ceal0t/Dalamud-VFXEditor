using VfxEditor.FileManager;
using VfxEditor.Select;
using VfxEditor.Select.Formats;

namespace VfxEditor.Formats.KdbFormat {
    public class KdbManagerWindow : FileManagerWindow<KdbDocument, KdbFile> {
        public KdbManagerWindow( KdbManager manager ) : base( manager ) { }

        protected override KdbDocument GetNewDocument() => new( this, NewWriteLocation );

        protected override SelectDialog CreateSelectDialog( string title, bool isSource ) => new KdbSelectDialog( title, this, isSource );
    }
}