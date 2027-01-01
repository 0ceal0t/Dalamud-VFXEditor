using Dalamud.Interface.Utility.Raii;
using System.Collections.Generic;
using VfxEditor.Ui.Interfaces;

namespace VfxEditor.Ui.Components.SplitViews {
    public class UiSplitView<T> : SplitView<T> where T : class, IUiItem {
        public UiSplitView( string id, List<T> items ) : base( id, items ) { }

        protected override void DrawSelected() {
            using var _ = ImRaii.PushId( Items.IndexOf( Selected ) );
            Selected.Draw();
        }
    }
}