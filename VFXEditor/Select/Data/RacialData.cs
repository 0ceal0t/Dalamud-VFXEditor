using Dalamud.Game.ClientState.Objects.Enums;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VfxEditor.Data.Excel;
using VfxEditor.Utils;

namespace VfxEditor.Select.Data {
    public class RacialData {
        private const int MaxId = 999;

        private static readonly Lazy<List<string[]>> CommonPaths = new( () => [.. File.ReadAllLines( SelectDataUtils.CommonRacialPath ).Select( x => x.Split( "/" ) )] );

        public readonly string Name;
        public readonly string Id;
        public readonly SortedSet<int> FaceOptions = [];
        public readonly SortedSet<int> HairOptions = []; // Id, icon
        public readonly SortedSet<int> TailOptions = [];
        public readonly SortedSet<int> EarOptions = [];
        public readonly SortedSet<int> BodyOptions = [];

        public readonly Dictionary<int, uint> HairToIcon = [];
        public readonly Dictionary<int, uint> FaceToIcon = [];
        public readonly Dictionary<int, uint> FeatureToIcon = [];

        public RacialData( string name, string id, uint row ) {
            Name = name;
            Id = id;

            var data = CharaMakeType.BuildMenus( row );
            var charaRow = Dalamud.DataManager.GetExcelSheet<CharaMakeType>( name: "CharaMakeType" ).GetRow( row );

            var featureTypes = data.GetMenuForCustomize( CustomizeIndex.RaceFeatureType );
            if( featureTypes != null ) {
                foreach( var (param, idx) in featureTypes.SubParams.WithIndex() ) FeatureToIcon[idx + 1] = ( uint )param;
            }

            var hairStyles = HairMakeType.GetHairStyles( ( uint )charaRow.Gender, charaRow.Race.RowId, charaRow.Tribe.RowId );
            if( hairStyles != null ) {
                foreach( var hair in hairStyles ) HairToIcon[hair.FeatureID] = hair.Icon;
            }

            foreach( var split in CommonPaths.Value ) {
                if( !Id.Equals( split[2], StringComparison.Ordinal ) ) continue; // c0804

                ( split[4] switch {
                    "face" => FaceOptions,
                    "zear" => EarOptions,
                    "tail" => TailOptions,
                    "body" => BodyOptions,
                    "hair" => HairOptions,
                    _ => null
                } )?.Add( Convert.ToInt32( split[5][1..] ) ); // f0101 -> 0101
            }

            // The list can be out of date, so also check for models directly
            AddModels( FaceOptions, "face", "fac" );
            AddModels( HairOptions, "hair", "hir" );
            AddModels( TailOptions, "tail", "til" );
            AddModels( EarOptions, "zear", "zer" );
            AddModels( BodyOptions, "body", "top" );

            AddFaceIcons( data );
            // Rows are M, F, M (second clan), F (second clan) for each race
            if( row % 4 < 2 ) AddFaceIcons( CharaMakeType.BuildMenus( row + 2 ) );
        }

        private string GetModelPath( string part, string suffix, int id ) =>
            $"chara/human/{Id}/obj/{part}/{part[0]}{id:D4}/model/{Id}{part[0]}{id:D4}_{suffix}.mdl";

        private void AddModels( SortedSet<int> options, string part, string suffix ) =>
            options.UnionWith( Enumerable.Range( 1, MaxId ).Where( id => Dalamud.DataManager.FileExists( GetModelPath( part, suffix, id ) ) ) );

        public List<SelectPath> GetFaceSkeletonPaths( Func<int, string> getPath ) =>
            GetSkeletonPaths( "Face", "face", "fac", SkeletonTemplate.GetFaceUsers( Convert.ToInt32( Id[1..] ) ), FaceToIcon, getPath );

        public List<SelectPath> GetHairSkeletonPaths( Func<int, string> getPath ) =>
            GetSkeletonPaths( "Hair", "hair", "hir", SkeletonTemplate.GetHairUsers( Convert.ToInt32( Id[1..] ) ), HairToIcon, getPath );

        private List<SelectPath> GetSkeletonPaths( string name, string part, string suffix, SortedDictionary<int, SortedSet<int>> skeletonUsers, Dictionary<int, uint> icons, Func<int, string> getPath ) {
            var paths = new List<(int, SelectPath)>();
            foreach( var skeleton in Enumerable.Range( 1, MaxId ) ) {
                var path = getPath( skeleton );
                if( !Dalamud.DataManager.FileExists( path ) ) continue;

                if( !skeletonUsers.TryGetValue( skeleton, out var allUsers ) ) {
                    paths.Add( (int.MaxValue, new( $"Unused {part[0]}{skeleton:D4}", path )) );
                    continue;
                }

                // Skip ids which aren't real for this race, unless that's all there is
                var users = allUsers.Where( x => Dalamud.DataManager.FileExists( GetModelPath( part, suffix, x ) ) ).ToList();
                if( users.Count == 0 ) users = [.. allUsers];
                paths.AddRange( users.Select( x => (x, new SelectPath( $"{name} {x}", path, icons.GetValueOrDefault( x ) )) ) );
            }
            return [.. paths.OrderBy( x => x.Item1 ).Select( x => x.Item2 )];
        }

        private void AddFaceIcons( CharaMakeType.MenuCollection data ) {
            var menu = data.GetMenuForCustomize( CustomizeIndex.FaceType );
            if( menu == null ) return;

            var offset = menu.Tribe % 2 == 0 ? 100 : 0; // second clan is f0101, f0102, etc.
            foreach( var (icon, idx) in menu.SubParams.WithIndex() ) {
                if( idx >= menu.SubGraphics.Length ) break;
                var face = menu.SubGraphics[idx] + offset;
                if( FaceOptions.Contains( face ) ) FaceToIcon[face] = ( uint )icon;
            }
        }
    }
}