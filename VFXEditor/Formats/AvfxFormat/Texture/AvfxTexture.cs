using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using VfxEditor.Data.Command;
using VfxEditor.Formats.AvfxFormat.Base;
using VfxEditor.Formats.AvfxFormat.Components.String;
using VfxEditor.Formats.AvfxFormat.Nodes;
using VfxEditor.Formats.TextureFormat.Textures;
using VfxEditor.Library.Texture;
using VfxEditor.Parsing;
using VfxEditor.Ui.Interfaces;
using VfxEditor.Ui.NodeGraphViewer.Nodes;

namespace VfxEditor.Formats.AvfxFormat.Texture {
    public class AvfxTexture : AvfxNode {
        public const string NAME = "Tex";

        public readonly AvfxString Path = new( "Path", "Path", false, false );
        public readonly UiNodeGraphView NodeView;

        public string PathTrimmed => Path.Value.Trim( '\0' );

        public AvfxTexture( AvfxFile file ) : base( file, NAME, AvfxNodeGroupSet.TextureColor ) {
            NodeView = new( file, this );
        }

        public override void ReadContents( BinaryReader reader, int size ) => Path.ReadContents( reader, size );

        public override void WriteContents( BinaryWriter writer ) => Path.WriteContents( writer );

        protected override IEnumerable<AvfxBase> GetChildren() {
            yield break;
        }

        public override void Draw() {
            using var _ = ImRaii.PushId( "Texture" );
            NodeView.Draw();
            this.DrawRename();

            var preCombo = ImGui.GetCursorPosX();

            Plugin.LibraryManager.DrawTextureCombo( Path.Value, texture => {
                if( texture.DrawSelectable() ) {
                    var newValue = texture.GetPath().Trim().Trim( '\0' );
                    CommandManager.Add( new ParsedSimpleCommand<string>( Path.Parsed, newValue ) );
                }
            } );

            var imguiStyle = ImGui.GetStyle();
            using( var style = ImRaii.PushStyle( ImGuiStyleVar.ItemSpacing, new Vector2( imguiStyle.ItemInnerSpacing.X, imguiStyle.ItemSpacing.Y ) ) ) {
                ImGui.SameLine();
                Path.Draw( ImGui.GetCursorPosX() - preCombo );
            }

            ImGui.SetCursorPosY( ImGui.GetCursorPosY() + 2 );
            GetTexture()?.Draw();
        }

        public override void ShowTooltip() {
            ImGui.BeginTooltip();
            GetTexture()?.DrawFullImage();
            ImGui.EndTooltip();
        }

        public bool CanConvertToCustom() => Plugin.TextureManager.CanConvertToCustom( PathTrimmed );

        public void ConvertToCustom( List<ICommand> commands ) {
            if( Plugin.TextureManager.ConvertToCustom( PathTrimmed, out var newPath ) ) {
                commands.Add( new ParsedSimpleCommand<string>( Path.Parsed, Path.Value, newPath ) );
            }
        }

        public bool FileExists() => Plugin.TextureManager.FileExists( PathTrimmed );

        public TextureDrawable GetTexture() => Plugin.TextureManager.GetTexture( Path.Value );

        public override string GetDefaultText() => $"Texture {GetIdx()}";

        public override string GetWorkspaceId() => $"Tex{GetIdx()}";

        private TexturePreview GetNodePreview() => GetTexture()?.GetPreview() is { Wrap: not null } preview ? preview : null;

        public override void DrawNodeBody( ImDrawListPtr drawList, float canvasScaling, Vector2 nodePos, Vector2 nodeSize, NodeStyle style ) {
            var texture = GetNodePreview();
            if( texture == null ) return;

            var handleSize = style.GetHandleSizeScaled( canvasScaling );
            var startPos = nodePos + new Vector2( 0, handleSize.Y );
            var endPos = nodePos + nodeSize;
            var size = endPos - startPos;

            var wrap = texture.Wrap;
            var texSize = new Vector2( texture.Width, texture.Height );

            var nodeRatio = size.X / size.Y;
            var texRatio = texSize.X / texSize.Y;

            // node ratio higher: scale by height
            // lower: scale by width

            var scaledSize = nodeRatio > texRatio ?
                new Vector2( ( texSize.X / texSize.Y ) * size.Y, size.Y ) :
                new Vector2( size.X, ( texSize.Y / texSize.X ) * size.X );

            var padding = ( size - scaledSize ) / 2f;

            var imageStart = startPos + padding;
            var imageEnd = imageStart + scaledSize;

            drawList.AddRectFilled( imageStart, imageEnd, 0xFF000000 );
            drawList.AddImage( wrap.Handle, imageStart, imageEnd );
        }

        public override Vector2? GetNodeBodySize() => GetNodePreview() == null ? null : new( 200, 150 );
    }
}