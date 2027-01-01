using VfxEditor.FileManager;

namespace VfxEditor.Formats.MdlFormat {
    public class MdlManager : FileManager<MdlManagerWindow, MdlDocument, MdlFile> {
        public MdlManager() : base( "Mdl Editor", "Mdl" ) { }

        protected override MdlManagerWindow GetNewWindow() => new( this );
    }
}