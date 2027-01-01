using System;
using System.Numerics;
using VfxEditor.Formats.TmbFormat.Entries;
using VfxEditor.Formats.TmbFormat.Track;
using VfxEditor.Ui.Components.Timeline;

namespace VfxEditor.Formats.TmbFormat.Components.Timeline {
    public class TmbEntryRow : TimelineDotRow {
        private readonly TmbEntry Entry;

        private Tmtr Track => Entry.File.AllTracks.Find( x => x.Entries.Contains( Entry ) );

        public TmbEntryRow( TmbEntry entry ) {
            Entry = entry;
        }

        public override string Text => Entry.Text;

        private Vector4? DangerColor => TmbEntry.DoColor( Entry.Danger, out var color ) ? color : null;

        protected override Vector4? TextColor => DangerColor;

        protected override Vector4? Color => DangerColor;

        public override TimelineRange Range {
            get => new( Entry.Time.Value, 1 );
            set => Entry.Time.Value = Math.Min( value.Start, short.MaxValue );
        }

        public override bool CanRemove => true;

        public override void Remove() => Track?.DeleteEntry( Entry );

        public override void DrawSelected() => Entry.DrawBody();

        public override void PostDrawText() => Entry.DragDrop();
    }
}