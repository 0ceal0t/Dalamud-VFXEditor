using System.IO;
using VfxEditor.FileManager;

namespace VfxEditor.Formats.ShpkFormat {
    public class ShpkDocument : FileManagerDocument<ShpkFile> {
        public ShpkDocument( ShpkManagerWindow window, string writeLocation ) : base( window, writeLocation ) { }

        protected override ShpkFile FileFromReader( BinaryReader reader, string sourcePath, bool verify ) => new( reader, verify );
    }
}