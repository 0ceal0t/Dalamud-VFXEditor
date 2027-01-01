using System.IO;
using VfxEditor.FileManager;

namespace VfxEditor.Formats.MdlFormat {
    public class MdlDocument : FileManagerDocument<MdlFile> {
        public MdlDocument( MdlManager manager, string writeLocation ) : base( manager, writeLocation ) { }

        protected override MdlFile FileFromReader( BinaryReader reader, string sourcePath, bool verify ) => new( reader, verify );
    }
}