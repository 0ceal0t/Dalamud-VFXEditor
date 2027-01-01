using VfxEditor.FileManager;

namespace VfxEditor.Formats.PapFormat {
    public class PapManagerGroup : FileManagerGroup<PapManager, PapDocument, PapFile> {
        public PapManagerGroup() : base( "Pap Editor", "Pap" ) { }

        protected override PapManager GetNewManager() => new( this );
    }
}