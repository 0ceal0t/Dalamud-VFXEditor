using VfxEditor.Data.Command;

namespace VfxEditor.Ui.Components.Timeline {
    public class TimelineDragCommand : ICommand {
        private readonly TimelineItemRow Row;
        private readonly TimelineRange State;
        private readonly TimelineRange PrevState;

        public TimelineDragCommand( TimelineItemRow row, TimelineRange prevState, TimelineRange state ) {
            Row = row;
            State = state;
            PrevState = prevState;
            Row.Range = State;
        }

        public void Redo() => Row.Range = State;

        public void Undo() => Row.Range = PrevState;
    }
}