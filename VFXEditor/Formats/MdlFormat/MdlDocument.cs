using System.IO;
using VfxEditor.FileManager;

namespace VfxEditor.Formats.MdlFormat {
    public class MdlDocument : FileManagerDocument<MdlFile> {
        public MdlDocument( MdlManagerWindow window, string writeLocation ) : base( window, writeLocation ) { }

        protected override MdlFile FileFromReader( BinaryReader reader, string sourcePath, bool verify ) => new( reader, verify );
    }
}