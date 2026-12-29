using VfxEditor.Data.Command;
using VfxEditor.Formats.AvfxFormat.Base;

namespace VfxEditor.Formats.AvfxFormat.Assign {
    public class AvfxAssignCommand : ICommand {
        private readonly AvfxBase Item;
        private readonly bool State;
        private readonly bool Recurse;
        private readonly bool ToggleState;
        private readonly bool PrevState;

        public AvfxAssignCommand( AvfxBase item, bool assigned, bool recurse = false, bool toggleState = false ) {
            Item = item;
            State = assigned;
            Recurse = recurse;
            ToggleState = toggleState;
            PrevState = ToggleState ? !State : Item.IsAssigned();

            SetState( State );
        }

        public void Redo() => SetState( State );

        public void Undo() => SetState( PrevState );

        private void SetState( bool state ) => Item.SetAssigned( state, Recurse );
    }
}