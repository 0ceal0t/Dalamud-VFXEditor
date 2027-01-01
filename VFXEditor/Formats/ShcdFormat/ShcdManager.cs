using VfxEditor.FileManager;

namespace VfxEditor.Formats.ShcdFormat {
    public class ShcdManager : FileManager<ShcdManagerWindow, ShcdDocument, ShcdFile> {
        public ShcdManager() : base( "Shcd Editor", "Shcd" ) { }

        protected override ShcdManagerWindow GetNewWindow() => new( this );
    }
}