using VfxEditor.FileManager;

namespace VfxEditor.Formats.UldFormat {
    public class UldManagerGroup : FileManagerGroup<UldManager, UldDocument, UldFile> {
        public UldManagerGroup() : base( "Uld Editor", "Uld" ) { }

        protected override UldManager GetNewManager() => new( this );
    }
}