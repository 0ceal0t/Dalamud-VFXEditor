using Lumina.Excel.Sheets;
using System.Collections.Generic;
using System.Linq;
using VfxEditor.Select.Base;

namespace VfxEditor.Select.Tabs.Statuses {
    public class StatusTabTex : SelectItemTab<StatusRow> {
        public StatusTabTex( SelectDialog dialog, string name ) : base( dialog, name, "Status-Tex" ) { }

        // ===== LOADING =====

        public override void LoadData() {
            var sheet = Dalamud.DataManager.GetExcelSheet<Status>().Where( x => !string.IsNullOrEmpty( x.Name.ExtractText() ) );
            foreach( var item in sheet ) Items.Add( new( item ) );
        }

        // ===== DRAWING ======

        protected override void DrawSelected() {
            var icon = Dalamud.TextureProvider.GetIconPath( new( Selected.Icon, hiRes: false ) );
            var hd = Dalamud.TextureProvider.GetIconPath( new( Selected.Icon, hiRes: true ) );

            var paths = new List<SelectPath> { new( "Icon", icon ) };
            if( Dalamud.DataManager.FileExists( hd ) ) paths.Add( new( "HD Icon", hd ) );

            Dialog.DrawPaths( paths, Selected.Name, SelectResultType.GameStatus );
        }
    }
}