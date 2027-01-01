using VfxEditor.FileManager;

namespace VfxEditor.Formats.PbdFormat {
    public class PbdManagerGroup : FileManagerGroup<PbdManager, PbdDocument, PbdFile> {
        public PbdManagerGroup() : base( "Pbd Editor", "Pbd" ) { }

        protected override PbdManager GetNewManager() => new( this );
    }
}