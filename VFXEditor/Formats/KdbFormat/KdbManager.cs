using VfxEditor.FileManager;
using VfxEditor.Select;
using VfxEditor.Select.Formats;

namespace VfxEditor.Formats.KdbFormat {
    public class KdbManager : FileManager<KdbDocument, KdbFile> {
        public KdbManager( KdbManagerGroup group ) : base( group ) { }

        protected override KdbDocument GetNewDocument() => new( this, NewWriteLocation );

        protected override SelectDialog CreateSelectDialog( string title, bool isSource ) => new KdbSelectDialog( title, this, isSource );
    }
}