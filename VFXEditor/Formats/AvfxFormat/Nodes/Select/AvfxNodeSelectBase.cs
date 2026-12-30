using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using VfxEditor.Data.Command;
using VfxEditor.Data.Copy;
using VfxEditor.Formats.AvfxFormat.Base;
using VfxEditor.Utils;

namespace VfxEditor.Formats.AvfxFormat.Nodes.Select {
    public abstract class AvfxNodeSelectBase<T> : AvfxNodeSelect where T : AvfxNode {
        public readonly NodeGroup<T> Group; // the group being selected from

        private readonly AvfxBase LiteralItem;
        private bool Initialized = false;

        // Null = nothing selected. Deleted nodes are left in place, but are treated the same as null everywhere.
        // This way positions don't shift, and undoing the deletion restores the selection (even if the selector was disabled at the time)
        private List<T> SelectedNodes = [];

        public override int Count => SelectedNodes.Count;

        public override bool IsActive => Attached && Initialized && LiteralItem.IsAssigned();

        public IEnumerable<T> AllSelected => SelectedNodes.Where( IsSelectable );

        public AvfxNodeSelectBase( AvfxNode node, string name, NodeGroup<T> group, AvfxBase literal, Func<string> ownerLabel ) : base( node, name, ownerLabel ) {
            Group = group;
            LiteralItem = literal;
        }

        // ======= LITERAL ========

        // -1 = nothing selected
        protected abstract List<int> ReadLiteral();

        protected abstract void WriteLiteral( List<int> indexes );

        // Call at the end of the constructor, once the literal can be read
        protected void Setup() {
            Node.Selectors.Add( this );
            UpdateAttached();

            if( Group.ImportInProgress ) Group.OnImportFinish += ImportFinished;
            else if( Group.IsInitialized ) Initialize(); // already good to go
            else Group.OnInit += Initialize;
        }

        private void Initialize() => Initialize( 0 );

        private void Initialize( int offset ) {
            SelectedNodes = [.. ReadLiteral().Select( x => x < 0 ? null : GetGroupItem( x + offset ) )];
            Initialized = true;
            if( Attached ) LinkAll();
        }

        private void ImportFinished() {
            Initialize( Group.PreImportSize );
            UpdateLiteral();
        }

        // The indexes changed, for example if an item was removed from the group. This shouldn't affect whether the literal is assigned
        public override void UpdateLiteral() {
            if( !Initialized ) return; // don't overwrite a value which hasn't been used yet
            var assigned = LiteralItem.IsAssigned();
            WriteLiteral( GetIndexes() );
            LiteralItem.SetAssigned( assigned );
        }

        private T GetGroupItem( int idx ) => idx >= 0 && idx < Group.Items.Count ? Group.Items[idx] : null;

        private static bool IsSelectable( T node ) => node != null && !node.IsDeleted;

        private List<int> GetIndexes() => [.. SelectedNodes.Select( x => IsSelectable( x ) ? x.GetIdx() : -1 )];

        // ======= SELECTION ========

        public T GetSelected( int idx ) => idx < SelectedNodes.Count && IsSelectable( SelectedNodes[idx] ) ? SelectedNodes[idx] : null;

        public override AvfxNode GetSelectedNode( int idx ) => GetSelected( idx );

        public override bool CanSelect( AvfxNode node ) => node is T && node.File == File && !node.IsDeleted && !Node.IsChildOf( node );

        public override ICommand GetSelectCommand( AvfxNode node, int idx ) => SelectCommand( ( T )node, idx );

        public string GetText( int idx ) => GetSelected( idx )?.GetText() ?? "[NONE]";

        public override Vector4 GetColor() => Group.GraphColor;

        // Including any deleted nodes, for undo/redo
        public List<T> GetState() => [.. SelectedNodes];

        public void SetState( List<T> state ) {
            if( Attached ) UnlinkAll();
            SelectedNodes = [.. state];
            if( Attached ) LinkAll();
            WriteLiteral( GetIndexes() );
        }

        private AvfxNodeSelectCommand<T> SelectCommand( T node, int idx ) {
            var state = GetState();
            state[idx] = node;
            return new( this, state );
        }

        // ======= LINKS ========

        protected override void OnAttach() {
            Group.OnChange += UpdateLiteral;
            LinkAll();
            UpdateLiteral(); // indexes may have changed while detached
        }

        protected override void OnDetach() {
            Group.OnChange -= UpdateLiteral;
            UnlinkAll();
        }

        private void LinkAll() => SelectedNodes.ForEach( LinkParentChild );

        private void UnlinkAll() => SelectedNodes.ForEach( UnlinkParentChild );

        // ======= DRAWING ========

        public override void Draw() => Draw( UiUtils.GetOffsetInputSize( FontAwesomeIcon.Share ) );

        public void Draw( float inputWidth ) {
            if( !Initialized ) return;
            using var _ = ImRaii.PushId( $"Node{Name}" );

            // Unassigned
            LiteralItem.AssignedCopyPaste( Name );
            if( LiteralItem.DrawAssignButton( Name ) ) return;

            DrawBody( inputWidth );
        }

        protected abstract void DrawBody( float inputWidth );

        protected void CopyPaste( string id, int idx ) {
            if( CopyManager.IsCopying ) CopyManager.TrySetValue( this, id, GetIndexes()[idx] );
            if( CopyManager.TryGetValue<int>( this, id, out var val ) ) {
                var node = GetGroupItem( val );
                if( node != null && !CanSelect( node ) ) return;
                CommandManager.Paste( SelectCommand( node, idx ) );
            }
        }

        protected void DrawCombo( int idx, float inputWidth ) {
            ImGui.SetNextItemWidth( inputWidth );
            DrawComboItems( idx );
            LiteralItem.DrawUnassignPopup( Name );
        }

        private void DrawComboItems( int idx ) {
            using var combo = ImRaii.Combo( "##Combo", GetText( idx ) );
            if( !combo ) return;

            var selected = GetSelected( idx );
            if( ImGui.Selectable( "[NONE]", selected == null ) ) CommandManager.Add( SelectCommand( null, idx ) );

            foreach( var (item, itemIdx) in Group.Items.WithIndex() ) {
                using var _ = ImRaii.PushId( itemIdx ); // renamed items can have the same text

                var canSelect = CanSelect( item );
                using var disabled = ImRaii.Disabled( !canSelect );

                if( ImGui.Selectable( item.GetText(), selected == item ) && canSelect ) CommandManager.Add( SelectCommand( item, idx ) );
                if( ImGui.IsItemHovered() ) item.ShowTooltip();
            }
        }

        protected void DrawNavigate( int idx ) {
            var selected = GetSelected( idx );

            ImGui.SameLine();
            using( var font = ImRaii.PushFont( UiBuilder.IconFont ) ) {
                using var dimmed = ImRaii.PushStyle( ImGuiStyleVar.Alpha, 0.5f, selected == null );
                if( ImGui.Button( FontAwesomeIcon.Share.ToIconString() ) ) File.SelectItem( selected );
            }

            UiUtils.Tooltip( "Navigate to selected node" );
        }
    }
}