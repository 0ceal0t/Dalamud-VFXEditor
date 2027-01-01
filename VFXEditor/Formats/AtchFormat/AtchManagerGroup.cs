using VfxEditor.FileManager;

namespace VfxEditor.Formats.AtchFormat {
    public class AtchManagerGroup : FileManagerGroup<AtchManager, AtchDocument, AtchFile> {
        public AtchManagerGroup() : base( "Atch Editor", "Atch" ) { }

        protected override AtchManager GetNewManager() => new( this );
    }
}