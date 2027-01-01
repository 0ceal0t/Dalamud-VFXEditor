using Lumina.Excel.Sheets;
using System.Collections.Generic;
using System.Linq;
using VfxEditor.Select.Base;

namespace VfxEditor.Select.Tabs.Actions {
    public class ActionTabPap : SelectItemTab<ActionRowPap, List<SelectPathGroup>> {
        private readonly bool NonPlayer;

        public ActionTabPap( SelectDialog dialog, string name, bool nonPlayer = false ) : base( dialog, name, nonPlayer ? "Action-Pap-NonPlayer" : "Action-Pap" ) {
            NonPlayer = nonPlayer;
        }

        // ===== LOADING =====

        public override void LoadData() {
            var sheet = Dalamud.DataManager.GetExcelSheet<Action>()
                .Where( x => !string.IsNullOrEmpty( x.Name.ExtractText() ) && ActionRow.IsPlayer( x ) != NonPlayer ); //&& !x.AffectsPosition );
            foreach( var item in sheet ) Items.Add( new ActionRowPap( item ) );
        }

        public override void LoadSelection( ActionRowPap item, out List<SelectPathGroup> loaded ) {
            loaded = [
                new( "Start", SelectDataUtils.FileExistsFilter( SelectDataUtils.GetAllSkeletonPaths( item.StartPath ) ) ),
                new( "End", SelectDataUtils.FileExistsFilter( SelectDataUtils.GetAllSkeletonPaths( item.EndPath ) ) ),
                new( "Hit", SelectDataUtils.FileExistsFilter( SelectDataUtils.GetAllSkeletonPaths( item.HitPath ) ) )
            ];
        }

        // ===== DRAWING ======

        protected override void DrawSelected() {
            Dialog.DrawPathGroups( Loaded, Selected.Name, SelectResultType.GameAction );
        }
    }
}