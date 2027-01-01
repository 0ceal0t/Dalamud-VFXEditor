using SharpDX.Direct3D11;
using System.IO;
using System.Numerics;
using VfxEditor.Formats.MdlFormat.Utils;
using VfxEditor.Ui.Interfaces;

namespace VfxEditor.Formats.MdlFormat.Mesh.Base {
    public abstract class MdlMeshData : MdlMeshDrawable, IUiItem {
        public MdlMeshData( MdlFile file ) : base( file ) { }

        public abstract Vector4[] GetData( int indexCount, byte[] rawIndexData );

        public override void RefreshBuffer( Device device ) {
            Data?.Dispose();
            var data = GetData( ( int )IndexCount, RawIndexData );
            Data = Buffer.Create( device, BindFlags.VertexBuffer, data );
        }

        protected void PopulateIndexData( MdlFileData data, BinaryReader reader, int lod ) {
            if( IndexCount == 0 ) return;

            var size = IndexCount * 2;
            var end = data.GetIndexDataEnd( lod, _IndexOffset );
            if( end > _IndexOffset + size ) size = end - _IndexOffset; // include padding

            reader.BaseStream.Position = data.IndexBufferOffsets[lod] + _IndexOffset;
            RawIndexData = reader.ReadBytes( ( int )size );
        }

        public abstract void Draw();
    }
}