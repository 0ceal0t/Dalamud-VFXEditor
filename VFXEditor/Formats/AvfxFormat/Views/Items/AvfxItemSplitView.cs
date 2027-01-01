using Dalamud.Bindings.ImGui;
using System.Collections.Generic;
using VfxEditor.Data.Command;
using VfxEditor.Ui.Components.SplitViews;
using VfxEditor.Ui.Interfaces;

namespace VfxEditor.Formats.AvfxFormat.Views.Items {
    public abstract class AvfxItemSplitView<T> : SplitView<T> where T : class, IIndexedUiItem {
        protected virtual bool AllowNew => true;

        public AvfxItemSplitView( string id, List<T> items ) : base( id, items ) {
            UpdateIdx();
        }

        public virtual void OnChange() { }

        public abstract T CreateNewAvfx();

        public virtual void Enable( T item ) { }

        public virtual void Disable( T item ) { }

        public override string GetText( T item, int idx ) => item.GetText();

        protected override void DrawControls() {
            if( AllowNew ) {
                DrawNewControl( () => CommandManager.Add( new AvfxItemSplitViewAddCommand<T>( this, Items ) ) );
                if( Selected != null ) ImGui.SameLine();
            }

            if( Selected != null ) DrawDeleteControl( item => CommandManager.Add( new AvfxItemSplitViewRemoveCommand<T>( this, Items, item ) ) );
        }

        protected override void DrawSelected() => Selected.Draw();

        public void UpdateIdx() => IIndexedUiItem.UpdateIdx( Items );
    }
}