using VfxEditor.FileManager;

namespace VfxEditor.Formats.AvfxFormat {
    public class AvfxManagerGroup : FileManagerGroup<AvfxManager, AvfxDocument, AvfxFile> {
        public AvfxManagerGroup() : base( "VFXEditor", "Vfx", "avfx", "Docs", "VFX" ) { }

        protected override AvfxManager GetNewManager() => new( this );
    }
}