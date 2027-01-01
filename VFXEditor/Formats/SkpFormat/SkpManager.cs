using VfxEditor.FileManager;

namespace VfxEditor.Formats.SkpFormat {
    public class SkpManager : FileManager<SkpManagerWindow, SkpDocument, SkpFile> {
        public SkpManager() : base( "Skp Editor", "Skp" ) { }

        protected override SkpManagerWindow GetNewWindow() => new( this );
    }
}