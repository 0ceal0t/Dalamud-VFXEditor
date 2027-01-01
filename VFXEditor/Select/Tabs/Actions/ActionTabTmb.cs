using Lumina.Excel.Sheets;
using System.Linq;
using VfxEditor.Select.Base;

namespace VfxEditor.Select.Tabs.Actions {
    public class ActionTabTmb : SelectItemTab<ActionRow> {
        private readonly bool NonPlayer;

        public ActionTabTmb( SelectDialog dialog, string name, bool nonPlayer = false ) : base( dialog, name, nonPlayer ? "Action-Tmb-NonPlayer" : "Action-Tmb" ) {
            NonPlayer = nonPlayer;
        }

        // ===== LOADING =====

        public override void LoadData() {
            var sheet = Dalamud.DataManager.GetExcelSheet<Action>()
                .Where( x => !string.IsNullOrEmpty( x.Name.ExtractText() ) && ActionRow.IsPlayer( x ) != NonPlayer && !x.AffectsPosition );
            foreach( var item in sheet ) Items.Add( new ActionRow( item ) );
        }

        // ===== DRAWING ======

        protected override void DrawSelected() {
            Dialog.DrawPaths( [
                new( "Start", Selected.StartTmbPath ),
                new( "End", Selected.EndTmbPath ),
                new( "Hit", Selected.HitTmbPath ),
                new( "Weapon", Selected.WeaponTmbPath )
            ], Selected.Name, SelectResultType.GameAction );
        }
    }
}