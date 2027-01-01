using Lumina.Excel.Sheets;
using System.Linq;
using VfxEditor.Select.Base;

namespace VfxEditor.Select.Tabs.Cutscenes {
    public class CutsceneTab : SelectItemTab<CutsceneRow, ParsedPaths> {
        public CutsceneTab( SelectDialog dialog, string name ) : base( dialog, name, "Cutscene" ) { }

        public override void LoadData() {
            var sheet = Dalamud.DataManager.GetExcelSheet<Cutscene>().Where( x => !string.IsNullOrEmpty( x.Path.ExtractText() ) );
            foreach( var item in sheet ) Items.Add( new CutsceneRow( item ) );
        }

        public override void LoadSelection( CutsceneRow item, out ParsedPaths loaded ) => ParsedPaths.ReadFile( item.Path, SelectDataUtils.AvfxRegex, out loaded );

        protected override void DrawSelected() {
            SelectUiUtils.DisplaySourcePath( "CUTB", Selected.Path );

            Dialog.DrawPaths( SelectPath.Indexed( Loaded.Paths ), Selected.Name, SelectResultType.GameCutscene );
        }
    }
}