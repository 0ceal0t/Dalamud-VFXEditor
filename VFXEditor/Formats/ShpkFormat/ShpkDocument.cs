using System.IO;
using VfxEditor.FileManager;

namespace VfxEditor.Formats.ShpkFormat {
    public class ShpkDocument : FileManagerDocument<ShpkFile> {
        public ShpkDocument( ShpkManager manager, string writeLocation ) : base( manager, writeLocation ) { }

        protected override ShpkFile FileFromReader( BinaryReader reader, string sourcePath, bool verify ) => new( reader, verify );
    }
}