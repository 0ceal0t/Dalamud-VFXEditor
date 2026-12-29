using System.Collections.Generic;
using VfxEditor.Data.Command;

namespace VfxEditor.Formats.AvfxFormat.Nodes.Select {
    public class AvfxNodeSelectCommand<T> : ICommand where T : AvfxNode {
        private readonly AvfxNodeSelectBase<T> Item;
        private readonly List<T> State;
        private readonly List<T> PrevState;

        public AvfxNodeSelectCommand( AvfxNodeSelectBase<T> item, List<T> state ) {
            Item = item;
            State = state;
            PrevState = Item.GetState();

            Item.SetState( State );
        }

        public void Redo() => Item.SetState( State );

        public void Undo() => Item.SetState( PrevState );
    }
}