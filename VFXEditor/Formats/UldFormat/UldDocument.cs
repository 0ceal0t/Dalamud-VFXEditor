using System.IO;
using VfxEditor.FileManager;

namespace VfxEditor.Formats.UldFormat {
    public class UldDocument : FileManagerMetaDocument<UldFile> {
        public UldDocument( UldManagerWindow window, string writeLocation ) : base( window, writeLocation ) { }

        protected override UldFile FileFromReader( BinaryReader reader, string sourcePath, bool verify ) => new( reader, verify );
    }
}