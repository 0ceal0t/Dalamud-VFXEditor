using Dalamud.Bindings.ImGui;
using System.Collections.Generic;

namespace VfxEditor.Ui.Interfaces {
    public interface IWorkspaceUiItem : IIndexUiItem {
        string GetWorkspaceId();

        string GetRenamed();

        void SetRenamed( string renamed );

        void DrawRename( string label );

        IEnumerable<IWorkspaceUiItem> GetWorkspaceChildren();

        static void DrawRenameInput( IWorkspaceUiItem item, string label, ref string renamed ) => ImGui.InputTextWithHint( label, item.GetDefaultText(), ref renamed, 255 );
    }
}