using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace VfxEditor.Ui.Components.Timeline {
    public abstract class TimelineDotRow : TimelineRow {
        public abstract IReadOnlyList<ITimelineItem> Items { get; }

        protected virtual Vector4? GetColor( ITimelineItem item ) => null;

        public override IEnumerable<TimelineRange> Ranges => Items.Select( x => x.Range );

        public override void DrawContent( TimelineContext ctx ) {
            foreach( var item in Items ) DrawDot( item, ctx, GetColor( item ) );
        }
    }
}