using VfxEditor.FileManager;

namespace VfxEditor.Formats.ShpkFormat {
    public class ShpkManagerGroup : FileManagerGroup<ShpkManager, ShpkDocument, ShpkFile> {
        public ShpkManagerGroup() : base( "Shpk Editor", "Shpk" ) { }

        protected override ShpkManager GetNewManager() => new( this );
    }
}