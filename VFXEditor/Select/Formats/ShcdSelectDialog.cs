using System.Collections.Generic;
using VfxEditor.Formats.ShcdFormat;
using VfxEditor.Select.Tabs.Common;

namespace VfxEditor.Select.Formats {
    public class ShcdSelectDialog : SelectDialog {
        public ShcdSelectDialog( string id, ShcdManagerWindow window, bool isSourceDialog ) : base( id, "shcd", window, isSourceDialog ) {
            GameTabs.AddRange( [
                new CommonTabShader( this, "Common", "Shcd-Common", SelectDataUtils.CommonShcdPath, ".shcd" )
            ] );
        }
    }
}