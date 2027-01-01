using System.Collections.Generic;
using VfxEditor.Utils;

namespace VfxEditor.Select.Tabs.Mounts {
    public class MountTabPap : MountTab<List<SelectPathGroup>> {
        public MountTabPap( SelectDialog dialog, string name ) : base( dialog, name ) { }

        public override void LoadSelection( MountRow item, out List<SelectPathGroup> loaded ) {
            loaded = [];
            foreach( var (value, idx) in item.GetSeatPaps().WithIndex() ) {
                loaded.Add( new( $"Seat {idx + 1}", SelectDataUtils.FileExistsFilter( SelectDataUtils.GetAllSkeletonPaths( value ) ) ) );
            }
        }

        protected override void DrawSelected() {
            Dialog.DrawPath( Selected.Pap, $"{Selected.Name} Mount", SelectResultType.GameMount );
            Dialog.DrawPathGroups( Loaded, Selected.Name, SelectResultType.GameMount );
        }
    }
}