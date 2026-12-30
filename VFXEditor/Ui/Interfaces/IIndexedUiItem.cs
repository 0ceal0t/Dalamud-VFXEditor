using System.Collections.Generic;
using VfxEditor.Utils;

namespace VfxEditor.Ui.Interfaces {
    public interface IIndexedUiItem : INamedUiItem {
        public int GetIdx();

        public void SetIdx( int idx );

        public static void UpdateIdx<T>( List<T> items ) where T : IIndexedUiItem {
            foreach( var (item, idx) in items.WithIndex() ) item.SetIdx( idx );
        }
    }
}