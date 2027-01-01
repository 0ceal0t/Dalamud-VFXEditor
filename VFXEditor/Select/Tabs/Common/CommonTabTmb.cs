using System.IO;
using System.Linq;
using VfxEditor.Select.Base;

namespace VfxEditor.Select.Tabs.Common {
    public class CommonTabTmb : SelectItemTab<CommonRow> {
        public CommonTabTmb( SelectDialog dialog, string name ) : base( dialog, name, "Common-Tmb" ) { }

        // ===== LOADING =====

        public override void LoadData() {
            var idx = 0;
            foreach( var line in File.ReadLines( SelectDataUtils.CommonTmbPath ).Where( x => !string.IsNullOrEmpty( x ) ) ) {
                Items.Add( new CommonRow( idx++, line, line.Replace( "chara/action/", "" ).Replace( ".tmb", "" ), 0 ) );
            }
        }

        // ===== DRAWING ======

        protected override void DrawSelected() {
            Dialog.DrawPath( Selected.Path, Selected.Name, SelectResultType.GameMisc );
        }
    }
}