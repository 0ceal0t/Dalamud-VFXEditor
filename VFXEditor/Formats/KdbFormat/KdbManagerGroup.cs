using VfxEditor.FileManager;

namespace VfxEditor.Formats.KdbFormat {
    public class KdbManagerGroup : FileManagerGroup<KdbManager, KdbDocument, KdbFile> {
        public KdbManagerGroup() : base( "Kdb Editor", "Kdb" ) { }

        protected override KdbManager GetNewManager() => new( this );
    }
}