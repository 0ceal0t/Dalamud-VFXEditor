using VfxEditor.FileManager;

namespace VfxEditor.Formats.EidFormat {
    public class EidManager : FileManager<EidManagerWindow, EidDocument, EidFile> {
        public EidManager() : base( "Eid Editor", "Eid" ) { }

        protected override EidManagerWindow GetNewWindow() => new( this );
    }
}