using System.Collections.Generic;
using System.IO;
using VfxEditor.Formats.AvfxFormat.Assign;
using VfxEditor.Formats.AvfxFormat.Base;
using VfxEditor.Formats.AvfxFormat.Components.UiComponents;
using VfxEditor.Formats.AvfxFormat.Items;
using VfxEditor.Formats.AvfxFormat.Nodes.Select;

namespace VfxEditor.Formats.AvfxFormat.Particle {
    public abstract class AvfxParticleAttribute : AvfxOptional {
        public readonly AvfxParticle Particle;
        public readonly List<AvfxNodeSelect> NodeSelects = [];
        public readonly List<AvfxItem> DisplayTabs;
        public readonly UiDisplayList Display;

        protected List<AvfxBase> Parsed = [];

        public AvfxParticleAttribute( string avfxName, AvfxParticle particle, bool locked = false ) : base( avfxName, locked ) {
            Particle = particle;
            DisplayTabs = [
                ( Display = new UiDisplayList( "Parameters" ) )
            ];
        }

        // Selectors register themselves with the particle, so this should only be called once
        protected abstract List<AvfxNodeSelect> CreateNodeSelects();

        protected void InitNodeSelects() {
            NodeSelects.AddRange( CreateNodeSelects() );
            UpdateNodeSelects();
            NodeSelects.ForEach( Display.Add );
        }

        private void UpdateNodeSelects() => NodeSelects.ForEach( x => x.SetEnabled( IsAssigned() ) );

        public override void SetAssigned( bool assigned, bool recurse = false ) {
            base.SetAssigned( assigned, recurse );
            UpdateNodeSelects();
        }

        public override void ReadContents( BinaryReader reader, int size ) {
            ReadNested( reader, Parsed, size );
            UpdateNodeSelects();
        }

        public override void WriteContents( BinaryWriter writer ) => WriteNested( writer, Parsed );

        protected override IEnumerable<AvfxBase> GetChildren() => Parsed;

        public override void DrawBody() => DrawNamedItems( DisplayTabs );
    }
}