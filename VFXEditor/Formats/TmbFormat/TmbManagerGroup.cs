using VfxEditor.FileManager;

namespace VfxEditor.Formats.TmbFormat {
    public class TmbManagerGroup : FileManagerGroup<TmbManager, TmbDocument, TmbFile> {
        public TmbManagerGroup() : base( "Tmb Editor", "Tmb" ) { }

        protected override TmbManager GetNewManager() => new( this );
    }
}