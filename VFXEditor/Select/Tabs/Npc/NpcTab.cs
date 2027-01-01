using Dalamud.Bindings.ImGui;
using Lumina.Excel.Sheets;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace VfxEditor.Select.Tabs.Npc {
    public abstract class NpcTab : NpcTabBase<NpcRow> {
        public NpcTab( SelectDialog dialog, string name ) : base( dialog, name, "Npc" ) { }

        // ===== LOADING =====

        public override void LoadData() {
            var nameToString = NameToString;
            List<string> loadedmodels = [];

            // https://raw.githubusercontent.com/ffxiv-teamcraft/ffxiv-teamcraft/staging/libs/data/src/lib/json/gubal-bnpcs-index.json

            var baseToName = JsonConvert.DeserializeObject<Dictionary<string, uint>>( File.ReadAllText( SelectDataUtils.BnpcPath ) );
            var battleNpcSheet = Dalamud.DataManager.GetExcelSheet<BNpcBase>();
            var ModelCharaSheet = Dalamud.DataManager.GetExcelSheet<ModelChara>();
            foreach( var entry in baseToName ) {
                if( !nameToString.TryGetValue( entry.Value, out var name ) ) continue;
                if( !battleNpcSheet.TryGetRow( uint.Parse( entry.Key ), out var bnpcRow ) ) continue;
                if( !BnpcValid( bnpcRow ) ) continue;
                var prefix = "m";
                ModelCharaSheet.TryGetRow( bnpcRow.ModelChara.RowId, out var modelcharaRow );
                if( modelcharaRow.Type == 2 ) { prefix = "d"; }
                var currentmodel = prefix + modelcharaRow.Model.ToString().PadLeft( 4, '0' );
                if( !loadedmodels.Contains( currentmodel ) ) { loadedmodels.Add( currentmodel ); }
                Items.Add( new NpcRow( bnpcRow.ModelChara.Value, name ) );
            }
            foreach( var modelcharaRow in ModelCharaSheet ) {
                var prefix = "m";
                if( modelcharaRow.Type == 2 ) { prefix = "d"; }
                var currentmodel = prefix + modelcharaRow.Model.ToString().PadLeft( 4, '0' );
                if( loadedmodels.Contains( currentmodel ) || currentmodel.Length > 5 ) continue;
                loadedmodels.Add( currentmodel );
                Items.Add( new NpcRow( modelcharaRow, currentmodel ) );
            }

            LoadNpcFiles();
        }

        // ===== DRAWING ======

        protected override void DrawSelected() {
            ImGui.TextDisabled( "Variant: " + Selected.Variant );
            base.DrawSelected();
        }

        // ====== UTILS ===========

        public static Dictionary<uint, string> NameToString => Dalamud.DataManager.GetExcelSheet<BNpcName>()
                .Where( x => !string.IsNullOrEmpty( x.Singular.ExtractText() ) )
                .ToDictionary(
                    x => x.RowId,
                    x => x.Singular.ToString()
                );

        public static bool BnpcValid( BNpcBase? bnpcRow ) {
            if( bnpcRow?.ModelChara.ValueNullable == null || bnpcRow?.ModelChara.Value.Model == 0 ) return false;
            if( bnpcRow?.ModelChara.Value.Type != 2 && bnpcRow?.ModelChara.Value.Type != 3 ) return false;
            return true;
        }
    }
}