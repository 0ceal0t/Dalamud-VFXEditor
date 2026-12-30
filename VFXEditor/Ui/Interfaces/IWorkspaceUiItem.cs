using Dalamud.Bindings.ImGui;
using System.Collections.Generic;

namespace VfxEditor.Ui.Interfaces {
    public interface IWorkspaceUiItem : IIndexedUiItem {
        string Renamed { get; set; } // empty if it hasn't been renamed

        string GetWorkspaceId();

        IEnumerable<IWorkspaceUiItem> GetWorkspaceChildren();
    }

    public static class WorkspaceUiItemExtensions {
        public static string GetRenamedText( this IWorkspaceUiItem item ) => string.IsNullOrEmpty( item.Renamed ) ? item.GetDefaultText() : item.Renamed;

        public static void DrawRename( this IWorkspaceUiItem item ) {
            var renamed = item.Renamed ?? "";
            ImGui.InputTextWithHint( "Name##Rename", item.GetDefaultText(), ref renamed, 255 );
            item.Renamed = renamed;
        }
    }
}