using VfxEditor.FileManager;

namespace VfxEditor.Formats.TmbFormat {
    public class TmbManager : FileManager<TmbManagerWindow, TmbDocument, TmbFile> {
        public TmbManager() : base( "Tmb Editor", "Tmb" ) { }

        protected override TmbManagerWindow GetNewWindow() => new( this );
    }
}