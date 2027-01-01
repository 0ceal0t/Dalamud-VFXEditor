using VfxEditor.FileManager;

namespace VfxEditor.Formats.SkpFormat {
    public class SkpManagerGroup : FileManagerGroup<SkpManager, SkpDocument, SkpFile> {
        public SkpManagerGroup() : base( "Skp Editor", "Skp" ) { }

        protected override SkpManager GetNewManager() => new( this );
    }
}