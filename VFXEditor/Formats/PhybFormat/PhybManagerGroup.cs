using VfxEditor.FileManager;

namespace VfxEditor.Formats.PhybFormat {
    public class PhybManagerGroup : FileManagerGroup<PhybManager, PhybDocument, PhybFile> {
        public PhybManagerGroup() : base( "Phyb Editor", "Phyb" ) { }

        protected override PhybManager GetNewManager() => new( this );
    }
}