using System.IO;
using VfxEditor.FileManager;

namespace VfxEditor.Formats.MtrlFormat {
    public class MtrlDocument : FileManagerDocument<MtrlFile> {
        public MtrlDocument( MtrlManagerWindow window, string writeLocation ) : base( window, writeLocation ) { }

        protected override MtrlFile FileFromReader( BinaryReader reader, string sourcePath, bool verify ) => new( reader, verify );
    }
}