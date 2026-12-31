using VfxEditor.Ui.Tools.Files;

namespace VfxEditor.Ui.Tools.Resources {
    public record class ResourceItem( ToolFile File, uint Hash, nint Address, uint Refs );
}