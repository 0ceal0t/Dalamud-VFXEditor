using Lumina.Excel.Sheets;
using System.Linq;
using VfxEditor.Select.Base;

namespace VfxEditor.Select.Tabs.Emotes {
    public abstract class EmoteTab<T> : SelectItemTab<EmoteRow, T> where T : class {
        public EmoteTab( SelectDialog dialog, string name ) : base( dialog, name, "Emote" ) { }

        // ===== LOADING =====

        public override void LoadData() {
            foreach( var item in Dalamud.DataManager.GetExcelSheet<Emote>().Where( x => !string.IsNullOrEmpty( x.Name.ExtractText() ) ) ) {
                var emote = new EmoteRow( item );
                if( emote.Keys.Count > 0 ) Items.Add( emote );
            }
        }

        // ===== DRAWING ======

        protected override bool CheckMatch( EmoteRow item, string searchInput ) => base.CheckMatch( item, SearchInput ) || SelectUiUtils.Matches( item.Command, searchInput );
    }
}