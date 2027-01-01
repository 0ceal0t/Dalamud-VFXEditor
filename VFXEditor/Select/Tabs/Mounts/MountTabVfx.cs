using Dalamud.Bindings.ImGui;

namespace VfxEditor.Select.Tabs.Mounts {
    public class SelectedVfx {
        public string ImcPath;
        public int Id;
        public string Path;
    }

    public class MountTabVfx : MountTab<SelectedVfx> {
        public MountTabVfx( SelectDialog dialog, string name ) : base( dialog, name ) { }

        // ===== LOADING =====

        public override void LoadSelection( MountRow item, out SelectedVfx loaded ) {
            loaded = null;
            if( !SelectDataUtils.TryGetImcIds( item.ImcPath, item.Variant, x => x.VfxId, out var ids ) ) return;
            var id = ids.Count > 0 ? ids[0] : 0;

            loaded = new() {
                ImcPath = item.ImcPath,
                Id = id,
                Path = id > 0 ? item.GetVfxPath( id ) : ""
            };
        }

        // ===== DRAWING ======

        protected override void DrawSelected() {
            ImGui.TextDisabled( "Variant: " + Selected.Variant );
            SelectUiUtils.DisplaySourcePath( "IMC", Loaded.ImcPath );

            Dialog.DrawPath( Loaded.Path, Selected.Name, SelectResultType.GameMount );
        }
    }
}