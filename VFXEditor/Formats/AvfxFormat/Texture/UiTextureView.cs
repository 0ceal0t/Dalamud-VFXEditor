using System.IO;
using System.Numerics;
using VfxEditor.Formats.AvfxFormat.Nodes;
using VfxEditor.Formats.AvfxFormat.Views.Nodes;
using VfxEditor.Utils;

namespace VfxEditor.Formats.AvfxFormat.Texture {
    public class UiTextureView : AvfxNodeSplitView<AvfxTexture> {
        public UiTextureView( AvfxFile file, NodeGroup<AvfxTexture> group ) : base( file, group, "Texture", true, true, "default_texture.vfxedit2" ) { }

        public override AvfxTexture Read( BinaryReader reader, int size ) {
            var item = new AvfxTexture( File );
            item.Read( reader, size );
            return item;
        }

        protected override bool DoColor( AvfxTexture item, out Vector4 color ) {
            color = UiUtils.RED_COLOR;
            return !item.FileExists();
        }
    }
}