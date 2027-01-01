using System.IO;
using System.Linq;
using VfxEditor.Select.Base;

namespace VfxEditor.Select.Tabs.Common {
    public class CommonTabUld : SelectItemTab<CommonRow> {
        public CommonTabUld( SelectDialog dialog, string name ) : base( dialog, name, "Common-Uld" ) { }

        // ===== LOADING =====

        public override void LoadData() {
            var idx = 0;
            foreach( var line in File.ReadLines( SelectDataUtils.CommonUldPath ).Where( x => !string.IsNullOrEmpty( x ) ) ) {
                Items.Add( new CommonRow( idx++, line, line.Replace( ".uld", "" ).Replace( "ui/uld/", "" ), 0 ) );
            }
        }

        // ===== DRAWING ======

        protected override void DrawSelected() {
            Dialog.DrawPath( Selected.Path, Selected.Name, SelectResultType.GameUi );
        }
    }
}