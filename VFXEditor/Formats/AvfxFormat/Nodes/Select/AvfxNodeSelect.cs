using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using System;
using System.Collections.Generic;
using System.Numerics;
using VfxEditor.Data.Command;
using VfxEditor.Formats.AvfxFormat.Components.Int;
using VfxEditor.Ui.Interfaces;

namespace VfxEditor.Formats.AvfxFormat.Nodes.Select {
    public abstract class AvfxNodeSelect : IUiItem {
        public readonly AvfxFile File;
        public readonly AvfxNode Node;
        public readonly string Name;

        private readonly Func<string> OwnerLabel; // what the selector belongs to within the node, if anything. For example, a timeline item

        private bool Enabled = true;

        // Attached = linked to the selected nodes and following their indexes. Only the case if both the selector and its node are in use
        protected bool Attached { get; private set; } = false;

        public AvfxNodeSelect( AvfxNode node, string name, Func<string> ownerLabel ) {
            Node = node;
            File = node.File;
            Name = name;
            OwnerLabel = ownerLabel;
        }

        public abstract Vector4 GetColor();

        public abstract void UpdateLiteral();

        public abstract void Draw();

        protected abstract void OnAttach();

        protected abstract void OnDetach();

        // For using the selector without knowing which type of node it selects, such as in a graph
        public abstract int Count { get; }

        // False if the selection isn't used, such as when the selector or its value is unassigned
        public abstract bool IsActive { get; }

        public abstract AvfxNode GetSelectedNode( int idx );

        // False if it's the wrong type of node, or if it would create a cycle
        public abstract bool CanSelect( AvfxNode node );

        // Null = nothing selected. Commands are applied when they are constructed, so only get one if it's going to be used
        public abstract ICommand GetSelectCommand( AvfxNode node, int idx );

        public string GetLabel( int idx ) {
            var name = Name.TrimStart( '#' );
            if( Count > 1 ) name = $"{name} {idx + 1}";
            return OwnerLabel == null ? name : $"{OwnerLabel()}: {name}";
        }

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

        public AvfxNodeSelect( AvfxNode node, string name, NodeGroup<T> group, AvfxInt literal, Func<string> ownerLabel = null ) : base( node, name, group, literal, ownerLabel ) {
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