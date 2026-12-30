using System.Collections.Generic;
using VfxEditor.Formats.AvfxFormat.Items;
using VfxEditor.Ui.Interfaces;

namespace VfxEditor.Formats.AvfxFormat.Workspace {
    public abstract class AvfxWorkspaceItem : AvfxSelectableItem, IWorkspaceUiItem {
        public string Renamed = "";

        public AvfxWorkspaceItem( string avfxName ) : base( avfxName ) { }

        public override string GetText() => string.IsNullOrEmpty( Renamed ) ? GetDefaultText() : Renamed;

        public abstract string GetWorkspaceId();

        public string GetRenamed() => Renamed;

        public void SetRenamed( string renamed ) => Renamed = renamed;

        public virtual IEnumerable<IWorkspaceUiItem> GetWorkspaceChildren() => [];

        public void DrawRename( string label = "Name##Rename" ) => IWorkspaceUiItem.DrawRenameInput( this, label, ref Renamed );
    }
}