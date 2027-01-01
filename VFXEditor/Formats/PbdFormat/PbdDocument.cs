using System.IO;
using VfxEditor.FileManager;

namespace VfxEditor.Formats.PbdFormat {
    public class PbdDocument : FileManagerDocument<PbdFile> {
        public PbdDocument( PbdManagerWindow window, string writeLocation ) : base( window, writeLocation ) { }

        protected override PbdFile FileFromReader( BinaryReader reader, string sourcePath, bool verify ) => new( reader, verify );
    }
}