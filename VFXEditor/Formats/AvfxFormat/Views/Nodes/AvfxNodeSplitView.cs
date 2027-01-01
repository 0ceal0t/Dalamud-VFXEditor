using System.IO;
using VfxEditor.Formats.AvfxFormat.Nodes;
using VfxEditor.Ui.Components.SplitViews;

namespace VfxEditor.Formats.AvfxFormat.Views.Nodes {
    public abstract class AvfxNodeSplitView<T> : SplitView<T>, IAvfxNodeView<T> where T : AvfxNode {
        public AvfxFile File { get; }
        public NodeGroup<T> Group { get; }
        public string DefaultPath { get; }
        public bool AllowNew { get; }
        public bool AllowDelete { get; }

        public AvfxNodeSplitView( AvfxFile file, NodeGroup<T> group, string name, bool allowNew, bool allowDelete, string defaultPath ) : base( name, group.Items ) {
            File = file;
            Group = group;
            DefaultPath = Path.Combine( Plugin.RootLocation, "Files", defaultPath );
            AllowNew = allowNew;
            AllowDelete = allowDelete;
        }

        public abstract T Read( BinaryReader reader, int size );

        public override string GetText( T item, int idx ) => item.GetText();

        protected override void DrawControls() => IAvfxNodeView<T>.DrawControls( this );

        protected override void DrawSelected() => Selected.Draw();
    }
}