using Newtonsoft.Json;
using System.Collections.Generic;
using System.IO;
using VfxEditor.Select.Base;

namespace VfxEditor.Select.Tabs.Npc {
    public struct NpcFilesStruct {
        public List<string> vfx;
        public List<string> tmb;
        public List<string> pap;

        public NpcFilesStruct() {
            vfx = [];
            tmb = [];
            pap = [];
        }
    }

    public abstract class NpcTabBase<T> : SelectItemTab<T, List<string>> where T : NpcRowBase {
        // Separate for each type of row, same as the loaded items
        protected static Dictionary<string, NpcFilesStruct> NpcFiles { get; private set; } = [];

        public NpcTabBase( SelectDialog dialog, string name, string stateId ) : base( dialog, name, stateId ) { }

        // ===== LOADING =====

        protected static void LoadNpcFiles() {
            NpcFiles = JsonConvert.DeserializeObject<Dictionary<string, NpcFilesStruct>>( File.ReadAllText( SelectDataUtils.NpcFilesPath ) );
        }

        public override void LoadSelection( T item, out List<string> loaded ) {
            var files = NpcFiles.TryGetValue( item.ModelString, out var paths ) ? paths : new NpcFilesStruct();
            GetLoadedFiles( item, files, out loaded );
        }

        protected abstract void GetLoadedFiles( T item, NpcFilesStruct files, out List<string> loaded );

        // ===== DRAWING ======

        protected override bool CheckMatch( T item, string searchInput ) =>
            SelectUiUtils.Matches( item.Name, searchInput ) || SelectUiUtils.Matches( item.ModelString, searchInput );

        protected override void DrawExtra() => SelectUiUtils.NpcThankYou();

        protected override void DrawSelected() {
            Dialog.DrawPaths( SelectPath.Indexed( Loaded ), Selected.Name, SelectResultType.GameNpc );
        }
    }
}