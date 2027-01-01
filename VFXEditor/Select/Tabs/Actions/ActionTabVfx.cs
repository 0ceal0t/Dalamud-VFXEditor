using Dalamud.Bindings.ImGui;
using Lumina.Excel.Sheets;
using System.Linq;
using VfxEditor.Select.Base;

namespace VfxEditor.Select.Tabs.Actions {
    public class ActionTabVfx : SelectItemTab<ActionRowVfx, ParsedPaths> {
        private readonly bool NonPlayer;

        public ActionTabVfx( SelectDialog dialog, string name, bool nonPlayer = false ) : base( dialog, name, nonPlayer ? "Action-Vfx-NonPlayer" : "Action-Vfx" ) {
            NonPlayer = nonPlayer;
        }

        // ===== LOADING =====

        public override void LoadData() {
            var sheet = Dalamud.DataManager.GetExcelSheet<Action>()
                .Where( x => !string.IsNullOrEmpty( x.Name.ExtractText() ) && ActionRow.IsPlayer( x ) != NonPlayer );
            foreach( var item in sheet ) {
                var action = new ActionRowVfx( item );
                Items.Add( action );
                if( action.HitAction != null ) Items.Add( action.HitAction );
            }
        }

        public override void LoadSelection( ActionRowVfx item, out ParsedPaths loaded ) {
            if( string.IsNullOrEmpty( item.TmbPath ) ) { // no need to get the file
                loaded = new ParsedPaths();
                return;
            }

            ParsedPaths.ReadFile( item.TmbPath, SelectDataUtils.AvfxRegex, out loaded );
        }

        // ===== DRAWING ======

        protected override void DrawSelected() {
            if( !string.IsNullOrEmpty( Loaded.OriginalPath ) ) SelectUiUtils.DisplaySourcePath( "TMB", Loaded.OriginalPath );
            else ImGui.SetCursorPosY( ImGui.GetCursorPosY() + 5 );

            Dialog.DrawPaths( [
                new( "Cast", Selected.CastVfxPath ),
                new( "Start", Selected.StartVfxPath ),
                .. SelectPath.Indexed( Loaded.Paths ) // empty if there is no TMB
            ], Selected.Name, SelectResultType.GameAction );
        }
    }
}