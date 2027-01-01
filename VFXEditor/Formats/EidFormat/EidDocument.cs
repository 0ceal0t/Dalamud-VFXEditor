using System.IO;
using VfxEditor.FileManager;

namespace VfxEditor.Formats.EidFormat {
    public class EidDocument : FileManagerDocument<EidFile> {
        public EidDocument( EidManagerWindow window, string writeLocation ) : base( window, writeLocation ) { }

        protected override EidFile FileFromReader( BinaryReader reader, string sourcePath, bool verify ) => new( reader, sourcePath, verify );
    }
}