using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using VfxEditor.Formats.TmbFormat.Actor;
using VfxEditor.Formats.TmbFormat.Entries;
using VfxEditor.Formats.TmbFormat.Track;
using VfxEditor.Ui.Components.Timeline;

namespace VfxEditor.Formats.TmbFormat.Components.Timeline {
    public class TmbTrackRow : TimelineFolderRow {
        private readonly Tmtr Track;

        private Tmac Actor => Track.File.Actors.Find( x => x.Tracks.Contains( Track ) );

        public TmbTrackRow( Tmtr track ) {
            Track = track;
        }

        public override string Text => $"Track {Actor?.Tracks.IndexOf( Track )}";

        protected override Vector4? TextColor => TmbEntry.DoColor( Track.MaxDanger, out var color ) ? color : null;

        public override IReadOnlyList<TimelineRow> SubRows => [.. Track.Entries.Select( x => x.Row )];

        public override bool CanRemove => true;

        public override bool CanAdd => true;

        public override void Remove() => Actor?.DeleteTrack( Track );

        public override void OnAdd() => ImGui.OpenPopup( "TimelineNewEntry" );

        public override void DrawAddPopup( TimelineCanvas canvas ) {
            using var popup = ImRaii.Popup( "TimelineNewEntry" );
            if( !popup || !Track.DrawNewPopup( out var entry ) ) return;

            IsExpanded = true; // Otherwise the new entry would be hidden
            canvas.Select( entry.Row );
        }

        public override void DrawSelected() => Track.DrawBasic();

        public override void PostDrawText() => Track.DragDrop();
    }
}