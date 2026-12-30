using System.Collections.Generic;
using VfxEditor.Ui.Interfaces;

namespace VfxEditor.Formats.AvfxFormat.Workspace {
    // For items which are part of another item, and don't have an AVFX name of their own
    public abstract class AvfxWorkspaceSubItem : IWorkspaceUiItem {
        private int Idx;
        public string Renamed { get; set; } = "";

        public int GetIdx() => Idx;

        public void SetIdx( int idx ) { Idx = idx; }

        public abstract void Draw();

        public abstract string GetDefaultText();

        public string GetText() => this.GetRenamedText();

        public abstract string GetWorkspaceId();

        public virtual IEnumerable<IWorkspaceUiItem> GetWorkspaceChildren() => [];
    }
}