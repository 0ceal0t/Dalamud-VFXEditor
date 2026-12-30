using VfxEditor.Formats.AvfxFormat.Nodes;

namespace VfxEditor.Formats.AvfxFormat.Views.Nodes {
    public class AvfxNodeRemover<T> where T : AvfxNode {
        private readonly NodeGroup<T> Group;
        private readonly IAvfxNodeView<T> View;
        private readonly T Item;
        private readonly int Idx;

        public AvfxNodeRemover( IAvfxNodeView<T> view, NodeGroup<T> group, T item ) {
            View = view;
            Group = group;
            Item = item;
            Idx = Group.Items.IndexOf( Item );
        }

        // Update the node first, since changing the group causes all of the selectors to update their indexes

        public void Add() {
            Item.Reconnect();
            Group.AddAndUpdate( Item, Idx );
        }

        public void Remove() {
            Item.Disconnect();
            Group.RemoveAndUpdate( Item );
            View.ClearSelected();
        }
    }
}