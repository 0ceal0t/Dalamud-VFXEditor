using Lumina.Excel.Sheets;
using System.Collections.Generic;
using System.Linq;
using VfxEditor.Select.Base;

namespace VfxEditor.Select.Tabs.Gimmick {
    public class GimmickTab : SelectItemTab<GimmickRow, ParsedPaths> {
        public GimmickTab( SelectDialog dialog, string name ) : base( dialog, name, "Gimmick" ) { }

        // ===== LOADING =====

        public override void LoadData() {
            var territories = Dalamud.DataManager.GetExcelSheet<TerritoryType>().Where( x => !string.IsNullOrEmpty( x.Name.ExtractText() ) ).ToList();
            var suffixToName = new Dictionary<string, string>();
            foreach( var zone in territories ) {
                suffixToName[zone.Name.ToString()] = zone.PlaceName.ValueNullable?.Name.ToString();
            }

            var sheet = Dalamud.DataManager.GetExcelSheet<ActionTimeline>().Where( x => x.Key.ToString().Contains( "gimmick" ) );
            foreach( var item in sheet ) {
                Items.Add( new GimmickRow( item, suffixToName ) );
            }
        }

        public override void LoadSelection( GimmickRow item, out ParsedPaths loaded ) => ParsedPaths.ReadFile( item.TmbPath, SelectDataUtils.AvfxRegex, out loaded );

        // ===== DRAWING ======

        protected override void DrawSelected() {
            SelectUiUtils.DisplaySourcePath( "TMB", Selected.TmbPath );

            Dialog.DrawPaths( SelectPath.Indexed( Loaded.Paths ), Selected.Name, SelectResultType.GameGimmick );
        }
    }
}