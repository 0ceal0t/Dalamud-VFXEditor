using System.IO;
using VfxEditor.FileManager;

namespace VfxEditor.Formats.MtrlFormat {
    public class MtrlDocument : FileManagerDocument<MtrlFile> {
        public MtrlDocument( MtrlManager manager, string writeLocation ) : base( manager, writeLocation ) { }

        protected override MtrlFile FileFromReader( BinaryReader reader, string sourcePath, bool verify ) => new( reader, verify );
    }
}