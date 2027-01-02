using Newtonsoft.Json.Linq;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using VfxEditor.Formats.AtchFormat.Entry;
using VfxEditor.Interop.Penumbra.Meta;

namespace VfxEditor.Formats.AtchFormat {
    public partial class AtchFile {
        private const int MaxBoneNameLength = 34;

        // chara/xls/attachoffset/m0980.atch
        // chara/xls/attachOffset/c0501.atch
        // NOTE: monster/demihuman atch editing is not supported in penumbra
        [GeneratedRegex( @"c(\d{4})\.atch$", RegexOptions.IgnoreCase )]
        private static partial Regex RaceRegex();

        // Need to match the ones expected by Penumbra
        private static readonly string[] RaceNames = [
            "Midlander",
            "Highlander",
            "Elezen",
            "Miqote",
            "Roegadyn",
            "Lalafell",
            "AuRa",
            "Hrothgar",
            "Viera",
        ];

        // c0101 = Midlander Male, c0201 = Midlander Female, c0301 = Highlander Male, etc.
        private static bool TryGetGenderRace( string gamePath, out string gender, out string race ) {
            gender = race = null;
            if( string.IsNullOrEmpty( gamePath ) ) return false;
            var match = RaceRegex().Match( gamePath );
            if( !match.Success || !ushort.TryParse( match.Groups[1].Value, out var code ) ) return false; // get the number component

            var idx = code / 100 - 1;
            if( code % 100 != 1 || idx < 0 || idx >= RaceNames.Length * 2 ) return false;
            gender = idx % 2 == 0 ? "Male" : "Female";
            race = RaceNames[idx / 2];
            return true;
        }

        public List<MetaManipulation> GetManipulations( string gamePath ) {
            if( !TryGetGenderRace( gamePath, out var gender, out var race ) ) {
                ResetVanilla(); // could not get data from gamePath
                return [];
            }

            UpdateVanilla( gamePath );

            var ret = new List<MetaManipulation>();
            foreach( var entry in Entries.DistinctBy( x => x.Name.Value ) ) {
                foreach( var (state, idx) in GetChangedStates( entry ) ) {
                    ret.Add( new( "Atch", new JObject {
                        ["Gender"] = gender,
                        ["Race"] = race,
                        ["Type"] = entry.Name.Value,
                        ["Index"] = idx,
                    }, state.ToMetaEntry() ) );
                }
            }
            return ret;
        }

        // The states which are different from the vanilla file, and can be changed by Penumbra
        public List<(AtchEntryState State, int Idx)> GetChangedStates( AtchEntry entry ) {
            var name = entry.Name.Value;
            if( string.IsNullOrEmpty( name ) || name.Length > 4 ) return [];

            var vanilla = Vanilla?.Entries.FirstOrDefault( x => x.Name.Value == name );
            if( vanilla == null ) return []; // new point, Penumbra cannot add these

            var ret = new List<(AtchEntryState, int)>();
            for( var idx = 0; idx < entry.States.Count && idx < vanilla.States.Count; idx++ ) {
                var state = entry.States[idx];
                if( string.IsNullOrEmpty( state.Bone.Value ) || state.Bone.Value.Length > MaxBoneNameLength ) continue;
                if( !state.Matches( vanilla.States[idx] ) ) ret.Add( (state, idx) );
            }
            return ret;
        }
    }
}