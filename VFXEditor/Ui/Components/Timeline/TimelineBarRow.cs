using System.Collections.Generic;
using System.Numerics;

namespace VfxEditor.Ui.Components.Timeline {
    public abstract class TimelineBarRow : TimelineRow, ITimelineItem {
        public abstract TimelineRange Range { get; set; }

        protected virtual Vector4? Color => null;

        public override IEnumerable<TimelineRange> Ranges => [Range];

        public override void DrawContent( TimelineContext ctx ) => DrawBar( this, ctx, Color );
    }
}