using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using VfxEditor.Formats.TmbFormat.Actor;
using VfxEditor.Formats.TmbFormat.Entries;
using VfxEditor.Ui.Components.Timeline;

namespace VfxEditor.Formats.TmbFormat.Components.Timeline {
    public class TmbActorRow : TimelineFolderRow {
        private readonly Tmac Actor;

        public TmbActorRow( Tmac actor ) {
            Actor = actor;
        }

        public override string Text => $"Actor {Actor.File.Actors.IndexOf( Actor )}";

        protected override Vector4? TextColor => TmbEntry.DoColor( Actor.MaxDanger, out var color ) ? color : null;

        public override IReadOnlyList<TimelineRow> SubRows => [.. Actor.Tracks.Select( x => x.Row )];

        public override bool CanRemove => true;

        public override bool CanAdd => true;

        public override void Remove() => Actor.File.ActorsDropdown.Delete( Actor );

        public override void OnAdd() => Actor.AddTrack();

        public override void DrawSelected( ITimelineItem item ) => Actor.Draw();
    }
}