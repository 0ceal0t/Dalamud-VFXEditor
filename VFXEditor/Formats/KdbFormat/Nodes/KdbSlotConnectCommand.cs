using VfxEditor.Data.Command;
using VfxEditor.Ui.NodeGraphViewer.Commands;
using VfxEditor.Ui.NodeGraphViewer.Nodes;

namespace VfxEditor.Formats.KdbFormat.Nodes {
    public class KdbSlotConnectCommand : ICommand {
        private readonly NodeSlotCommand Command;
        private readonly KdbSlotData Data;
        private readonly int PrevId;
        private readonly int Id;

        public KdbSlotConnectCommand( KdbSlot slot, Slot target ) {
            Command = new( slot, target, true );
            Data = slot.GetData( target );
            PrevId = Data.Id.Value;
            Id = slot.GetUsedIds( target ).Contains( PrevId ) ? slot.GetFreeId( target ) : PrevId;
            Data.Id.Value = Id;
        }

        public void Redo() {
            Command.Redo();
            Data.Id.Value = Id;
        }

        public void Undo() {
            Command.Undo();
            Data.Id.Value = PrevId;
        }
    }
}