using VfxEditor.FileManager;

namespace VfxEditor.Formats.PbdFormat {
    public class PbdManager : FileManager<PbdManagerWindow, PbdDocument, PbdFile> {
        public PbdManager() : base( "Pbd Editor", "Pbd" ) { }

        protected override PbdManagerWindow GetNewWindow() => new( this );
    }
}