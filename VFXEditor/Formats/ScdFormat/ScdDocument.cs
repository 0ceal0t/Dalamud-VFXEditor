using System.IO;
using VfxEditor.FileManager;

namespace VfxEditor.Formats.ScdFormat {
    public class ScdDocument : FileManagerDocument<ScdFile> {
        public ScdDocument( ScdManagerWindow window, string writeLocation ) : base( window, writeLocation ) { }

        protected override ScdFile FileFromReader( BinaryReader reader, string sourcePath, bool verify ) => new( reader, verify );
    }
}