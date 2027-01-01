using VfxEditor.FileManager;

namespace VfxEditor.Formats.PhybFormat {
    public class PhybManager : FileManager<PhybManagerWindow, PhybDocument, PhybFile> {
        public PhybManager() : base( "Phyb Editor", "Phyb" ) { }

        protected override PhybManagerWindow GetNewWindow() => new( this );
    }
}