using System.Collections.Generic;
using System.Linq;
using VfxEditor.Ui.Components.Timeline;

namespace VfxEditor.Formats.TmbFormat.Components.Timeline {
    // Actors > tracks > entries
    public class TmbTimelineCanvas : TimelineCanvas {
        public readonly TmbFile File;

        protected override float LegendWidth => 300f; // extra room for the indents

        protected override IReadOnlyList<TimelineRow> Rows => [.. File.Actors.Select( x => x.Row )];

        public TmbTimelineCanvas( TmbFile file ) {
            File = file;
        }

        protected override bool CanAdd => true;

        protected override void OnAdd() {
            var actor = File.ActorsDropdown.Add();
            Select( actor.Row, null );
        }
    }
}