using VfxEditor.FileManager;

namespace VfxEditor.Formats.ShpkFormat {
    public class ShpkManager : FileManager<ShpkManagerWindow, ShpkDocument, ShpkFile> {
        public ShpkManager() : base( "Shpk Editor", "Shpk" ) { }

        protected override ShpkManagerWindow GetNewWindow() => new( this );
    }
}