using Dalamud.Interface;
using Dalamud.Bindings.ImGui;
using System.Collections.Generic;
using VfxEditor.Ui.Components.SplitViews;
using VfxEditor.Utils;

namespace VfxEditor.Formats.SklbFormat.Mapping {
    public unsafe class SklbSimpleMappingSplitView : CommandSplitView<SklbSimpleMapping> {
        private readonly SklbMapping Mapping;

        public SklbSimpleMappingSplitView( SklbMapping mapping, List<SklbSimpleMapping> items ) : base( "Mapping", items, false, null, () => new( mapping ) ) {
            Mapping = mapping;
        }

        protected override bool DrawLeftItem( SklbSimpleMapping item, int idx ) {
            if( ImGui.Selectable( item.BoneA.GetText( Mapping.MappedSkeleton ), item == Selected, ImGuiSelectableFlags.SpanAllColumns ) ) {
                Selected = item;
            }

            ImGui.SameLine();
            UiUtils.IconText( FontAwesomeIcon.CaretRight );

            ImGui.SameLine();
            ImGui.Text( item.BoneB.GetText( Mapping.Bones.Bones ) );

            return false;
        }
    }
}