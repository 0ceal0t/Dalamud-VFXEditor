using VfxEditor.FileManager;
using VfxEditor.Select;
using VfxEditor.Select.Formats;

namespace VfxEditor.Formats.TmbFormat {
    public partial class TmbManager : FileManager<TmbDocument, TmbFile> {
        public TmbManager( TmbManagerGroup group ) : base( group ) { }

        protected override TmbDocument GetNewDocument() => new( this, NewWriteLocation );

        protected override SelectDialog CreateSelectDialog( string title, bool isSource ) => new TmbSelectDialog( title, this, isSource );
    }
}