using System.IO;
using VfxEditor.FileManager;

namespace VfxEditor.Formats.ScdFormat {
    public class ScdDocument : FileManagerDocument<ScdFile> {
        public ScdDocument( ScdManager manager, string writeLocation ) : base( manager, writeLocation ) { }

        protected override ScdFile FileFromReader( BinaryReader reader, string sourcePath, bool verify ) => new( reader, verify );
    }
}