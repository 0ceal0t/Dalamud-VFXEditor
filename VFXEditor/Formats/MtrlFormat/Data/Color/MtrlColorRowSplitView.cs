using System.Collections.Generic;
using VfxEditor.Ui.Components.SplitViews;

namespace VfxEditor.Formats.MtrlFormat.Data.Color {
    public class MtrlColorRowSplitView<T> : UiSplitView<T> where T : MtrlColorRowBase {
        public MtrlColorRowSplitView( List<T> rows ) : base( "Row", rows ) { }

        protected override bool DrawLeftItem( T item, int idx ) {
            if( item.DrawLeftItem( idx, item == Selected ) ) Selected = item;
            return false;
        }
    }
}