using VfxEditor.FileManager;

namespace VfxEditor.Formats.KdbFormat {
    public class KdbManager : FileManager<KdbManagerWindow, KdbDocument, KdbFile> {
        public KdbManager() : base( "Kdb Editor", "Kdb" ) { }

        protected override KdbManagerWindow GetNewWindow() => new( this );
    }
}