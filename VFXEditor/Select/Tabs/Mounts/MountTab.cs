using Lumina.Excel.Sheets;
using System.Linq;
using VfxEditor.Select.Base;

namespace VfxEditor.Select.Tabs.Mounts {
    public abstract class MountTab<T> : SelectItemTab<MountRow, T> where T : class {
        public MountTab( SelectDialog dialog, string name ) : base( dialog, name, "Mount" ) { }

        // ===== LOADING =====

        public override void LoadData() {
            var sheet = Dalamud.DataManager.GetExcelSheet<Mount>().Where( x => !string.IsNullOrEmpty( x.Singular.ExtractText() ) );
            foreach( var item in sheet ) Items.Add( new MountRow( item ) );
        }
    }
}