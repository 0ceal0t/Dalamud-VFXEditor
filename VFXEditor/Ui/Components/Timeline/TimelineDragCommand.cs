using VfxEditor.Data.Command;

namespace VfxEditor.Ui.Components.Timeline {
    public class TimelineDragCommand : ICommand {
        private readonly ITimelineItem Item;
        private readonly TimelineRange State;
        private readonly TimelineRange PrevState;

        public TimelineDragCommand( ITimelineItem item, TimelineRange prevState, TimelineRange state ) {
            Item = item;
            State = state;
            PrevState = prevState;
            Item.Range = State;
        }

        public void Redo() => Item.Range = State;

        public void Undo() => Item.Range = PrevState;
    }
}