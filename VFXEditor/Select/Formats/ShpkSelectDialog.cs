using System.Collections.Generic;
using VfxEditor.Formats.ShpkFormat;
using VfxEditor.Select.Tabs.Common;

namespace VfxEditor.Select.Formats {
    public class ShpkSelectDialog : SelectDialog {
        public ShpkSelectDialog( string id, ShpkManagerWindow window, bool isSourceDialog ) : base( id, "shpk", window, isSourceDialog ) {
            GameTabs.AddRange( [
                new CommonTabShader( this, "Common", "Shpk-Common", SelectDataUtils.CommonShpkPath, ".shpk" )
            ] );
        }
    }
}