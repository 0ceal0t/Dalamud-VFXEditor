using System.Numerics;
using VfxEditor.FileManager;
using VfxEditor.Select;
using VfxEditor.Select.Formats;

namespace VfxEditor.Formats.MtrlFormat {
    public class MtrlStain {
        public string Name;
        public uint Id;
        public Vector3 Color;
    }

    public unsafe class MtrlManagerWindow : FileManagerWindow<MtrlDocument, MtrlFile> {
        public MtrlManagerWindow( MtrlManager manager ) : base( manager ) { }

        protected override MtrlDocument GetNewDocument() => new( this, NewWriteLocation );

        protected override SelectDialog CreateSelectDialog( string title, bool isSource ) => new MtrlSelectDialog( title, this, isSource );
    }
}