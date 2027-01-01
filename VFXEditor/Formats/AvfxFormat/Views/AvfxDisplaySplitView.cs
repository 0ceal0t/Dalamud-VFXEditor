using Dalamud.Interface.Utility.Raii;
using System.Collections.Generic;
using System.Linq;
using VfxEditor.Formats.AvfxFormat.Assign;
using VfxEditor.Formats.AvfxFormat.Items;
using VfxEditor.Ui.Components.SplitViews;

namespace VfxEditor.Formats.AvfxFormat.Views {
    public class AvfxDisplaySplitView<T> : SplitView<T> where T : AvfxItem {
        public AvfxDisplaySplitView( string id, List<T> items ) : base( id, items ) { }

        public override string GetText( T item, int idx ) => item.GetText();

        protected override void DrawLeftColumn() {
            var idx = 0;
            foreach( var item in Items.Where( x => x.IsAssigned() ) ) {
                using( var _ = ImRaii.PushId( idx ) ) {
                    if( item is AvfxOptional assignable ) assignable.AssignedCopyPaste( assignable.GetDefaultText() );
                    DrawSelectable( item, idx );
                }
                idx++;
            }

            // not assigned, can be added
            foreach( var item in Items.Where( x => !x.IsAssigned() ) ) item.Draw();
        }

        protected override void DrawSelected() {
            if( Selected.IsAssigned() ) Selected.Draw();
        }
    }
}