using System.IO;
using VfxEditor.FileManager;

namespace VfxEditor.Formats.KdbFormat {
    public class KdbDocument : FileManagerDocument<KdbFile> {
        public KdbDocument( KdbManagerWindow window, string writeLocation ) : base( window, writeLocation ) { }

        protected override KdbFile FileFromReader( BinaryReader reader, string sourcePath, bool verify ) => new( reader, sourcePath, verify );
    }
}