using VfxEditor.FileManager;
using VfxEditor.Select;
using VfxEditor.Select.Formats;

namespace VfxEditor.Formats.TmbFormat {
    public partial class TmbManagerWindow : FileManagerWindow<TmbDocument, TmbFile> {
        public TmbManagerWindow( TmbManager manager ) : base( manager ) { }

        protected override TmbDocument GetNewDocument() => new( this, NewWriteLocation );

        protected override SelectDialog CreateSelectDialog( string title, bool isSource ) => new TmbSelectDialog( title, this, isSource );
    }
}