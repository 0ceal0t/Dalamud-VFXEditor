using VfxEditor.FileManager;

namespace VfxEditor.Formats.MdlFormat {
    public class MdlManagerGroup : FileManagerGroup<MdlManager, MdlDocument, MdlFile> {
        public MdlManagerGroup() : base( "Mdl Editor", "Mdl" ) { }

        protected override MdlManager GetNewManager() => new( this );
    }
}