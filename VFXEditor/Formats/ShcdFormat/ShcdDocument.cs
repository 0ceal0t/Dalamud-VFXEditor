using System.IO;
using VfxEditor.FileManager;

namespace VfxEditor.Formats.ShcdFormat {
    public class ShcdDocument : FileManagerDocument<ShcdFile> {
        public ShcdDocument( ShcdManagerWindow window, string writeLocation ) : base( window, writeLocation ) { }

        protected override ShcdFile FileFromReader( BinaryReader reader, string sourcePath, bool verify ) => new( reader, verify );
    }
}