using System.Collections.Generic;
using VfxEditor.Ui.Interfaces;

namespace VfxEditor.FileManager.Interfaces {
    public interface IMetaFile {
        IEnumerable<IWorkspaceUiItem> GetWorkspaceItems();
    }
}