using System.Collections.Generic;
using VfxEditor.Formats.AvfxFormat.Views.Items;

namespace VfxEditor.Formats.AvfxFormat.Particle.UvSet {
    public class UiUvSetSplitView : AvfxItemSplitView<AvfxParticleUvSet> {
        protected override bool AllowNew => Items.Count < 4; // only allow up to 4 items

        public UiUvSetSplitView( List<AvfxParticleUvSet> items ) : base( "UVSet", items ) { }

        public override AvfxParticleUvSet CreateNewAvfx() => new();
    }
}