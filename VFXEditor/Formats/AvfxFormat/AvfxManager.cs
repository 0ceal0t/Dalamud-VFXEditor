using VfxEditor.FileManager;

namespace VfxEditor.Formats.AvfxFormat {
    public class AvfxManager : FileManager<AvfxManagerWindow, AvfxDocument, AvfxFile> {
        public AvfxManager() : base( "VFXEditor", "Vfx", "avfx", "Docs", "VFX" ) { }

        protected override AvfxManagerWindow GetNewWindow() => new( this );
    }
}