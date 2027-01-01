using System.Collections.Generic;
using System.Linq;
using VfxEditor.Data.Command;
using VfxEditor.Data.Command.ListCommands;
using VfxEditor.Ui.Components.Timeline;
using VfxEditor.Ui.Interfaces;

namespace VfxEditor.Formats.AvfxFormat.Timeline.Items {
    public class AvfxTimelineCanvas : TimelineCanvas {
        public readonly AvfxTimeline Timeline;
        public readonly List<AvfxTimelineItem> Items;

        protected override IReadOnlyList<TimelineRow> Rows => [.. Items.Select( x => x.Row )];

        public AvfxTimelineCanvas( List<AvfxTimelineItem> items, AvfxTimeline timeline ) {
            Items = items;
            Timeline = timeline;
            UpdateIdx();
        }

        public void UpdateIdx() => IIndexedUiItem.UpdateIdx( Items );

        protected override bool CanAdd => true;

        protected override void OnAdd() {
            var item = new AvfxTimelineItem( Timeline, true );
            item.Enabled.Value = false;
            item.EmitterIdx.Value = -1;
            item.EffectorIdx.Value = -1;
            item.BinderIdx.Value = -1;
            item.Platform.Value = 0;
            item.EndTime.Value = 1;
            item.StartTime.Value = 0;

            CommandManager.Add( new ListAddCommand<AvfxTimelineItem>( Items, item, OnItemAddedOrRemoved ) );
            Select( item.Row, item.Row );
        }

        public void Remove( AvfxTimelineItem item ) => CommandManager.Add( new ListRemoveCommand<AvfxTimelineItem>( Items, item, OnItemAddedOrRemoved ) );

        private void OnItemAddedOrRemoved( AvfxTimelineItem item, bool added ) {
            UpdateIdx();
            item.SetSelectorsEnabled( added );
            if( !added && SelectedRow == item.Row ) ClearSelected();
        }
    }
}