using VfxEditor.FileManager;

namespace VfxEditor.Formats.EidFormat {
    public class EidManagerGroup : FileManagerGroup<EidManager, EidDocument, EidFile> {
        public EidManagerGroup() : base( "Eid Editor", "Eid" ) { }

        protected override EidManager GetNewManager() => new( this );
    }
}