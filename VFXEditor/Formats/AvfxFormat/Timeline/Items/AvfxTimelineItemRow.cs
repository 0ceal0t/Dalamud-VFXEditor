using VfxEditor.Data.Command;
using VfxEditor.Parsing;
using VfxEditor.Ui.Components.Timeline;

namespace VfxEditor.Formats.AvfxFormat.Timeline.Items {
    public class AvfxTimelineItemRow : TimelineBarRow {
        private readonly AvfxTimelineItem Item;

        public AvfxTimelineItemRow( AvfxTimelineItem item ) {
            Item = item;
        }

        public override string Text => Item.GetText();

        public override TimelineRange Range {
            get => new( Item.StartTime.Value, Item.EndTime.Value == -1 ? null : Item.EndTime.Value - Item.StartTime.Value + 1 );
            set {
                Item.StartTime.Value = value.Start;
                Item.EndTime.Value = value.HasEnd ? value.Start + value.Duration.Value - 1 : -1;
            }
        }

        public override bool? IsEnabled => Item.Enabled.Value == true;

        public override void Toggle() => CommandManager.Add( new ParsedSimpleCommand<bool?>( Item.Enabled.Parsed, Item.Enabled.Value != true ) );

        public override bool CanRemove => true;

        public override void Remove() => Item.Timeline.ItemCanvas.Remove( Item );

        public override void OnDoubleClick( ITimelineItem item ) => AvfxFile.SelectItem( Item.Timeline.File.EmitterView, Item.Emitter );

        public override void DrawSelected( ITimelineItem item ) => Item.Draw();
    }
}