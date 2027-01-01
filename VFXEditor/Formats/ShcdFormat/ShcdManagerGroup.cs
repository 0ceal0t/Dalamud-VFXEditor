using VfxEditor.FileManager;

namespace VfxEditor.Formats.ShcdFormat {
    public class ShcdManagerGroup : FileManagerGroup<ShcdManager, ShcdDocument, ShcdFile> {
        public ShcdManagerGroup() : base( "Shcd Editor", "Shcd" ) { }

        protected override ShcdManager GetNewManager() => new( this );
    }
}