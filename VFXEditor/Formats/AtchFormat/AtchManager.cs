using VfxEditor.FileManager;

namespace VfxEditor.Formats.AtchFormat {
    public class AtchManager : FileManager<AtchManagerWindow, AtchDocument, AtchFile> {
        public AtchManager() : base( "Atch Editor", "Atch" ) { }

        protected override AtchManagerWindow GetNewWindow() => new( this );
    }
}