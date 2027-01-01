using System.IO;
using VfxEditor.FileManager;

namespace VfxEditor.Formats.PhybFormat {
    public class PhybDocument : FileManagerDocument<PhybFile> {
        public PhybDocument( PhybManager manager, string writeLocation ) : base( manager, writeLocation ) { }

        protected override PhybFile FileFromReader( BinaryReader reader, string sourcePath, bool verify ) => new( reader, sourcePath, verify );
    }
}