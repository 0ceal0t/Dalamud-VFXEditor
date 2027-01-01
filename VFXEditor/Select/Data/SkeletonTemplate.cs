using System;
using System.Collections.Generic;

namespace VfxEditor.Select.Data {
    public static class SkeletonTemplate {
        private static readonly Lazy<Dictionary<int, SortedDictionary<int, SortedSet<int>>>> Faces = new( () => Load( "chara/xls/charadb/faceSkeletonTemplate.est" ) );
        private static readonly Lazy<Dictionary<int, SortedDictionary<int, SortedSet<int>>>> Hairs = new( () => Load( "chara/xls/charadb/hairSkeletonTemplate.est" ) );

        // Skeleton id -> face / hair ids
        public static SortedDictionary<int, SortedSet<int>> GetFaceUsers( int race ) => Faces.Value.GetValueOrDefault( race ) ?? [];

        public static SortedDictionary<int, SortedSet<int>> GetHairUsers( int race ) => Hairs.Value.GetValueOrDefault( race ) ?? [];

        private static Dictionary<int, SortedDictionary<int, SortedSet<int>>> Load( string path ) {
            var ret = new Dictionary<int, SortedDictionary<int, SortedSet<int>>>();
            try {
                // count, [id, race] * count, [skeleton] * count
                var data = Dalamud.DataManager.GetFile( path ).Data;
                var count = BitConverter.ToInt32( data, 0 );
                for( var i = 0; i < count; i++ ) {
                    var id = BitConverter.ToUInt16( data, 4 + i * 4 );
                    var race = BitConverter.ToUInt16( data, 6 + i * 4 );
                    var skeleton = BitConverter.ToUInt16( data, 4 + count * 4 + i * 2 );

                    if( !ret.TryGetValue( race, out var skeletons ) ) ret[race] = skeletons = [];
                    if( !skeletons.TryGetValue( skeleton, out var users ) ) skeletons[skeleton] = users = [];
                    users.Add( id );
                }
            }
            catch( Exception e ) { Dalamud.Error( e, $"Error reading {path}" ); }
            return ret;
        }
    }
}