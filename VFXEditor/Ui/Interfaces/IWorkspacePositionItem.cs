using System.Numerics;

namespace VfxEditor.Ui.Interfaces {
    public interface IWorkspacePositionItem : IWorkspaceUiItem {
        Vector2? GetPosition();

        void SetPosition( Vector2? position );
    }
}