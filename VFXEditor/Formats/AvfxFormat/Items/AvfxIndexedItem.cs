using VfxEditor.Ui.Interfaces;

namespace VfxEditor.Formats.AvfxFormat.Items {
    public abstract class AvfxIndexedItem : AvfxItem, IIndexedUiItem {
        private int Idx;

        public AvfxIndexedItem( string avfxName ) : base( avfxName ) { }

        public int GetIdx() => Idx;

        public void SetIdx( int idx ) { Idx = idx; }
    }
}