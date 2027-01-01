using Dalamud.Bindings.ImGui;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace VfxEditor.Ui.Components.Timeline {
    public abstract class TimelineFolderRow : TimelineRow {
        public abstract override IReadOnlyList<TimelineRow> SubRows { get; }

        public TimelineFolderRow() {
            IsExpanded = true;
        }

        public override void DrawContent( TimelineContext ctx ) {
            var ranges = GetAllRanges( this ).ToList();
            if( ranges.Count == 0 ) return;

            var y = ctx.Min.Y + ctx.Height / 2;
            var start = ctx.FrameToX( ranges.Min( x => x.Start ) );
            var end = ranges.All( x => x.HasEnd ) ? ctx.FrameToX( ranges.Max( x => x.End ) ) : ctx.Max.X;
            ctx.DrawList.AddRectFilled( new Vector2( start, y - 1 ), new Vector2( end, y + 2 ), ImGui.GetColorU32( Plugin.Configuration.TimelineBarColor with { W = 0.25f } ) );
        }

        private static IEnumerable<TimelineRange> GetAllRanges( TimelineRow row ) => row.SubRows.SelectMany( x => x is TimelineItemRow item ? [item.Range] : GetAllRanges( x ) );
    }
}