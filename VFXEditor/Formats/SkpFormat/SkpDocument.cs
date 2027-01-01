using System.IO;
using VfxEditor.FileManager;

namespace VfxEditor.Formats.SkpFormat {
    public class SkpDocument : FileManagerDocument<SkpFile> {
        public SkpDocument( SkpManager manager, string writeLocation ) : base( manager, writeLocation ) { }

        protected override SkpFile FileFromReader( BinaryReader reader, string sourcePath, bool verify ) => new( reader, verify );
    }
}