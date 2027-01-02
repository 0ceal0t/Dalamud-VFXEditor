using VfxEditor.FileManager;
using VfxEditor.Formats.PapFormat.Mlt;

namespace VfxEditor.Formats.PapFormat {
    public class PapManager : FileManager<PapManagerWindow, PapDocument, PapFile> {
        public readonly MltFile MltFile;

        public PapManager() : base( "Pap Editor", "Pap" ) {
            MltFile = Dalamud.DataManager.GetFile<MltFile>( "chara/xls/animation/MotionLineTable.mlt" );
        }

        protected override PapManagerWindow GetNewWindow() => new( this );
    }
}