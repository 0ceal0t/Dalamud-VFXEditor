using System.Collections.Generic;
using System.Linq;
using VfxEditor.Formats.AvfxFormat.Nodes.Select;
using VfxEditor.Formats.AvfxFormat.Texture;
using VfxEditor.Ui.Interfaces;

namespace VfxEditor.Formats.AvfxFormat.Particle.Texture {
    public class TextureNodeSelectDraw : IUiItem {
        private readonly List<AvfxNodeSelect> NodeSelects;

        public TextureNodeSelectDraw( List<AvfxNodeSelect> nodeSelects ) {
            NodeSelects = nodeSelects;
        }

        public void Draw() {
            foreach( var select in NodeSelects.OfType<AvfxNodeSelectBase<AvfxTexture>>() ) {
                foreach( var texture in select.AllSelected ) texture.GetTexture()?.DrawImage();
            }
        }
    }
}