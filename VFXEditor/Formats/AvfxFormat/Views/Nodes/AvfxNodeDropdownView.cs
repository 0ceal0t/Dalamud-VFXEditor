using Dalamud.Bindings.ImGui;
using System.IO;
using VfxEditor.Formats.AvfxFormat.Nodes;
using VfxEditor.Ui.Components.Dropdowns;
using VfxEditor.Utils;

namespace VfxEditor.Formats.AvfxFormat.Views.Nodes {
    public abstract class AvfxNodeDropdownView<T> : Dropdown<T>, IAvfxNodeView<T> where T : AvfxNode {
        public AvfxFile File { get; }
        public NodeGroup<T> Group { get; }
        public string DefaultPath { get; }
        public bool AllowNew { get; }
        public bool AllowDelete { get; }

        protected override string Placeholder => $"Select {UiUtils.GetArticle( Id )} {Id}";

        public AvfxNodeDropdownView( AvfxFile file, NodeGroup<T> group, string name, bool allowNew, bool allowDelete, string defaultPath ) : base( name, group.Items ) {
            File = file;
            Group = group;
            DefaultPath = Path.Combine( Plugin.RootLocation, "Files", defaultPath );
            AllowNew = allowNew;
            AllowDelete = allowDelete;
        }

        public abstract T Read( BinaryReader reader, int size );

        public override string GetText( T item, int idx ) => item.GetText();

        protected override void DrawControls() {
            if( AllowNew ) ImGui.SameLine();
            IAvfxNodeView<T>.DrawControls( this );
        }

        // Don't push the item index, so that the open tab is kept when switching between nodes
        protected override void DrawBody() => Selected?.Draw();

        protected override void DrawSelected() => Selected.Draw();
    }
}