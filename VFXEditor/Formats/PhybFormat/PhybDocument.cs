using System.IO;
using VfxEditor.FileManager;

namespace VfxEditor.Formats.PhybFormat {
    public class PhybDocument : FileManagerDocument<PhybFile> {
        public PhybDocument( PhybManagerWindow window, string writeLocation ) : base( window, writeLocation ) { }

        protected override PhybFile FileFromReader( BinaryReader reader, string sourcePath, bool verify ) => new( reader, sourcePath, verify );
    }
}