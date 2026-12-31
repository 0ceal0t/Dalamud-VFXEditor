using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Interface.Utility.Raii;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using FFXIVClientStructs.FFXIV.Client.Graphics.Scene;
using VfxEditor.Ui.Tools.Files;
using SceneObjectType = FFXIVClientStructs.FFXIV.Client.Graphics.Scene.ObjectType;

namespace VfxEditor.Ui.Tools.Loaded {
    public unsafe class LoadedTab : ToolFileTab<LoadedFileNode> {
        protected override void DrawFiles() {
            var anyDrawn = false;
            foreach( var item in Dalamud.Objects ) {
                if( item != null && DrawObject( item ) ) anyDrawn = true;
            }
            if( !anyDrawn ) ImGui.TextDisabled( "No loaded files found" );
        }

        private bool DrawObject( IGameObject item ) {
            var gameObject = ( GameObject* )item.Address;
            if( gameObject == null || gameObject->EntityId == 0 ) return false;

            var drawObject = gameObject->DrawObject;
            if( drawObject == null || drawObject->Object.GetObjectType() != SceneObjectType.CharacterBase ) return false;

            if( Filtered && !GetFiles( drawObject ).Matches( Search ) ) return false;

            using var _ = ImRaii.PushId( $"{item.Address:X8}" );

            var name = item.Name.ToString();
            if( string.IsNullOrEmpty( name ) ) name = "[Unnamed]";
            if( !ImGui.CollapsingHeader( $"{name} ({item.ObjectKind} #{item.ObjectIndex})###Header" ) ) return true;

            using var indent = ImRaii.PushIndent();

            ImGui.TextDisabled( $"[{gameObject->EntityId:X8}] 0x{item.Address:X8}" );
            ImGui.SameLine();
            if( ImGui.SmallButton( "Copy" ) ) ImGui.SetClipboardText( $"{item.Address:X8}" );

            DrawChildren( GetFiles( drawObject ) );
            return true;
        }

        private LoadedFileNode GetFiles( DrawObject* drawObject ) =>
            GetCached( ( nint )drawObject, () => LoadedFileNode.FromCharacter( ( CharacterBase* )drawObject ) );

        private void DrawChildren( LoadedFileNode parent ) {
            for( var idx = 0; idx < parent.Children.Count; idx++ ) {
                var node = parent.Children[idx];
                if( Filtered && !node.Matches( Search ) ) continue;

                using var _ = ImRaii.PushId( $"{node.Label}{node.File?.FilePath}{( node.File != null ? idx : "" )}" );
                DrawNode( node );
            }
        }

        private void DrawNode( LoadedFileNode node ) {
            if( node.File != null ) {
                node.File.DrawOpen();
                ImGui.SameLine();
            }

            if( node.Children.Count == 0 ) {
                ImGui.TextDisabled( node.Label );
                DrawPath( node );
                return;
            }

            if( Filtered ) ImGui.SetNextItemOpen( true );
            using var tree = ImRaii.TreeNode( $"{node.Label}###Node" );
            DrawPath( node );
            if( tree ) DrawChildren( node );
        }

        private static void DrawPath( LoadedFileNode node ) {
            if( node.File == null ) return;
            ImGui.SameLine();
            node.File.DrawPath();
        }
    }
}