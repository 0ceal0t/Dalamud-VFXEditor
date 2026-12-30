using System.Collections.Generic;
using VfxEditor.Data.Command;
using VfxEditor.Ui.Interfaces;

namespace VfxEditor.Formats.AvfxFormat.Views.Items {
    public class AvfxItemSplitViewAddCommand<T> : ICommand where T : class, IIndexedUiItem {
        private readonly AvfxItemSplitView<T> View;
        private readonly List<T> Group;
        private readonly int Idx;
        private readonly T Item;

        public AvfxItemSplitViewAddCommand( AvfxItemSplitView<T> view, List<T> group ) {
            View = view;
            Group = group;
            Idx = Group.Count;
            Item = View.CreateNewAvfx();

            Add();
        }

        public void Redo() => Add();

        public void Undo() {
            if( Item == null ) return;
            Group.Remove( Item );
            View.Disable( Item );
            View.UpdateIdx();
            View.ClearSelected();
            View.OnChange();
        }

        private void Add() {
            if( Item == null ) return;
            Group.Insert( Idx, Item );
            View.Enable( Item );
            View.UpdateIdx();
            View.OnChange();
        }
    }
}