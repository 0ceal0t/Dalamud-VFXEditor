using System.Collections.Generic;
using VfxEditor.Ui.Interfaces;

namespace VfxEditor.FileManager.Interfaces {
    public interface IWorkspaceItemFile {
        IEnumerable<IWorkspaceUiItem> GetWorkspaceItems();
    }
}