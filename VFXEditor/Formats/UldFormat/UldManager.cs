using VfxEditor.FileManager;

namespace VfxEditor.Formats.UldFormat {
    public class UldManager : FileManager<UldManagerWindow, UldDocument, UldFile> {
        public UldManager() : base( "Uld Editor", "Uld" ) { }

        protected override UldManagerWindow GetNewWindow() => new( this );
    }
}