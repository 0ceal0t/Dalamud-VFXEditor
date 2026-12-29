using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using System;
using System.Collections.Generic;
using VfxEditor.Formats.AvfxFormat.Components.Int;
using VfxEditor.Ui.Interfaces;

namespace VfxEditor.Formats.AvfxFormat.Nodes.Select {
    public abstract class AvfxNodeSelect : IUiItem {
        public readonly AvfxFile File;
        public readonly AvfxNode Node;

        private bool Enabled = true;

        // Attached = linked to the selected nodes and following their indexes. Only the case if both the selector and its node are in use
        protected bool Attached { get; private set; } = false;

        public AvfxNodeSelect( AvfxNode node ) {
            Node = node;
            File = node.File;
        }

        public abstract void UpdateLiteral();

        public abstract void Draw();

        protected abstract void OnAttach();

        protected abstract void OnDetach();

        // For when something happens to the selector

        public void Enable() => SetEnabled( true );

        public void Disable() => SetEnabled( false );

        public void SetEnabled( bool enabled ) {
            Enabled = enabled;
            UpdateAttached();
        }

        public void UpdateAttached() {
            var attached = Enabled && !Node.IsDeleted;
            if( attached == Attached ) return;
            Attached = attached;

            if( Attached ) OnAttach();
            else OnDetach();
        }

        // Nodes which select themselves are not linked

        public void LinkParentChild( AvfxNode node ) {
            if( node == null || node == Node || node.IsDeleted ) return;

            Node.ChildNodes.Add( node );
            node.Parents.Add( this );
            node.GraphOutdated();
        }

        public void UnlinkParentChild( AvfxNode node ) {
            if( node == null || !node.Parents.Remove( this ) ) return;

            Node.ChildNodes.Remove( node );
            node.GraphOutdated();
        }
    }

    public class AvfxNodeSelect<T> : AvfxNodeSelectBase<T> where T : AvfxNode {
        private readonly AvfxInt Literal;

        public T Selected => GetSelected( 0 );

        public AvfxNodeSelect( AvfxNode node, string name, NodeGroup<T> group, AvfxInt literal ) : base( node, name, group, literal ) {
            Literal = literal;
            Setup();
        }

        protected override List<int> ReadLiteral() => [Literal.Value];

        protected override void WriteLiteral( List<int> indexes ) => Literal.Value = indexes[0];

        protected override void DrawBody( float inputWidth ) {
            using var group = ImRaii.Group();

            CopyPaste( Name, 0 );
            DrawCombo( 0, inputWidth );

            using var style = ImRaii.PushStyle( ImGuiStyleVar.ItemSpacing, ImGui.GetStyle().ItemInnerSpacing );
            DrawNavigate( 0 );

            if( !Name.StartsWith( "##", StringComparison.Ordinal ) ) {
                ImGui.SameLine();
                ImGui.Text( Name );
            }
        }

        public string GetText() => GetText( 0 );
    }
}