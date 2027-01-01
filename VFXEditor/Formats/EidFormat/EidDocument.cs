using System.IO;
using VfxEditor.FileManager;

namespace VfxEditor.Formats.EidFormat {
    public class EidDocument : FileManagerDocument<EidFile> {
        public EidDocument( EidManager manager, string writeLocation ) : base( manager, writeLocation ) { }

        protected override EidFile FileFromReader( BinaryReader reader, string sourcePath, bool verify ) => new( reader, sourcePath, verify );
    }
}