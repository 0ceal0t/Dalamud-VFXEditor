using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace VfxEditor.Interop.Penumbra.Meta {
    // The identifier is what gets changed, the entry is the new value
    // https://github.com/xivdev/Penumbra/blob/testing/Penumbra/Meta/Manipulations/MetaDictionary.cs
    public record class MetaManipulation( string Type, JObject Identifier, JToken Entry ) {
        // Penumbra only keeps one entry per identifier
        public string Key => $"{Type}|{Identifier.ToString( Formatting.None )}";

        public JObject ToJson() => new() {
            ["Type"] = Type,
            ["Manipulation"] = new JObject( Identifier ) { ["Entry"] = Entry }
        };
    }
}