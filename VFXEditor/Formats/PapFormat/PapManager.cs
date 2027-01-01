using VfxEditor.FileManager;

namespace VfxEditor.Formats.PapFormat {
    public class PapManager : FileManager<PapManagerWindow, PapDocument, PapFile> {
        public PapManager() : base( "Pap Editor", "Pap" ) { }

        protected override PapManagerWindow GetNewWindow() => new( this );
    }
}