using System.Collections.Generic;
using VfxEditor.Formats.AvfxFormat.Items;
using VfxEditor.Ui.Interfaces;

namespace VfxEditor.Formats.AvfxFormat.Workspace {
    public abstract class AvfxWorkspaceItem : AvfxIndexedItem, IWorkspaceUiItem {
        public string Renamed { get; set; } = "";

        public AvfxWorkspaceItem( string avfxName ) : base( avfxName ) { }

        public override string GetText() => this.GetRenamedText();

        public abstract string GetWorkspaceId();

        public virtual IEnumerable<IWorkspaceUiItem> GetWorkspaceChildren() => [];
    }
}