using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using System;
using System.Collections.Generic;
using VfxEditor.Data.Command;
using VfxEditor.Data.Command.ListCommands;
using VfxEditor.Ui.Interfaces;
using VfxEditor.Utils;

namespace VfxEditor.Ui.Components {
    public class CommandListView<T> where T : class, IUiItem {
        private readonly List<T> Items;
        private readonly Func<T> NewAction;
        private readonly bool DeleteButtonFirst;

        public CommandListView( List<T> items, Func<T> newAction, bool deleteButtonFirst = false ) {
            Items = items;
            NewAction = newAction;
            DeleteButtonFirst = deleteButtonFirst;
        }

        public void Draw() {
            foreach( var (item, idx) in Items.WithIndex() ) {
                using var _ = ImRaii.PushId( idx );

                if( DeleteButtonFirst ) {
                    if( DrawDelete( item ) ) break;
                    SameLineInner();
                }

                ImGui.SetNextItemWidth( UiUtils.GetOffsetInputSize( FontAwesomeIcon.Trash ) );
                item.Draw();

                if( !DeleteButtonFirst ) {
                    SameLineInner();
                    if( DrawDelete( item ) ) break;
                }
            }

            if( UiUtils.IconButton( FontAwesomeIcon.Plus, "New" ) ) {
                CommandManager.Add( new ListAddCommand<T>( Items, NewAction.Invoke() ) );
            }
        }

        private bool DrawDelete( T item ) {
            using var font = ImRaii.PushFont( UiBuilder.IconFont );
            if( !UiUtils.RemoveButton( FontAwesomeIcon.Trash.ToIconString() ) ) return false;

            CommandManager.Add( new ListRemoveCommand<T>( Items, item ) );
            return true;
        }

        private static void SameLineInner() {
            using var style = ImRaii.PushStyle( ImGuiStyleVar.ItemSpacing, ImGui.GetStyle().ItemInnerSpacing );
            ImGui.SameLine();
        }
    }
}