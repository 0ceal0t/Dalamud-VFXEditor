using System.IO;
using VfxEditor.FileManager;

namespace VfxEditor.Formats.UldFormat {
    public class UldDocument : FileManagerMetaDocument<UldFile> {
        public UldDocument( UldManager manager, string writeLocation ) : base( manager, writeLocation ) { }

        protected override UldFile FileFromReader( BinaryReader reader, string sourcePath, bool verify ) => new( reader, verify );
    }
}