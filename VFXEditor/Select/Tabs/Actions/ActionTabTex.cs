using Lumina.Excel.Sheets;
using System.Collections.Generic;
using System.Linq;
using VfxEditor.Select.Base;

namespace VfxEditor.Select.Tabs.Actions {
    public class ActionTabTex : SelectItemTab<ActionRow> {
        public ActionTabTex( SelectDialog dialog, string name ) : base( dialog, name, "Action-Tex" ) { }

        // ===== LOADING =====

        public override void LoadData() {
            var sheet = Dalamud.DataManager.GetExcelSheet<Action>()
                .Where( x => !string.IsNullOrEmpty( x.Name.ExtractText() ) && ActionRow.IsPlayer( x ) );

            foreach( var item in sheet ) Items.Add( new ActionRow( item ) );
        }

        // ===== DRAWING ======

        protected override void DrawSelected() {
            var path = Dalamud.TextureProvider.GetIconPath( new( Selected.Icon, hiRes: false ) );
            var hdPath = Dalamud.TextureProvider.GetIconPath( new( Selected.Icon, hiRes: true ) );

            var paths = new List<SelectPath> { new( "Icon", path ) };
            if( Dalamud.DataManager.FileExists( hdPath ) ) paths.Add( new( "HD Icon", hdPath ) );
            Dialog.DrawPaths( paths, Selected.Name, SelectResultType.GameAction );
        }
    }
}