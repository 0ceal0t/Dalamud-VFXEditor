using System.IO;
using VfxEditor.FileManager;

namespace VfxEditor.Formats.KdbFormat {
    public class KdbDocument : FileManagerDocument<KdbFile> {
        public KdbDocument( KdbManager manager, string writeLocation ) : base( manager, writeLocation ) { }

        protected override KdbFile FileFromReader( BinaryReader reader, string sourcePath, bool verify ) => new( reader, sourcePath, verify );
    }
}