using System.Collections.Generic;
using VfxEditor.Ui.Interfaces;

namespace VfxEditor.Ui.Components.Dropdowns {
    public class UiDropdown<T> : Dropdown<T> where T : class, IUiItem {
        public UiDropdown( string id, List<T> items ) : base( id, items ) { }

        protected override void DrawSelected() => Selected.Draw();
    }
}