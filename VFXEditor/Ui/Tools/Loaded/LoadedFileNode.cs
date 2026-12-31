using FFXIVClientStructs.FFXIV.Client.Graphics.Render;
using FFXIVClientStructs.FFXIV.Client.Graphics.Scene;
using FFXIVClientStructs.FFXIV.Client.System.Resource.Handle;
using System.Collections.Generic;
using System.Linq;
using VfxEditor.Ui.Tools.Files;
using SceneObjectType = FFXIVClientStructs.FFXIV.Client.Graphics.Scene.ObjectType;

namespace VfxEditor.Ui.Tools.Loaded {
    public unsafe class LoadedFileNode {
        private static readonly string[] HumanSlots = ["Head", "Top", "Arms", "Legs", "Feet", "Ears", "Neck", "Wrists", "Right Ring", "Left Ring"];

        public readonly string Label;
        public readonly ToolFile File; // null for groups
        public readonly List<LoadedFileNode> Children = [];

        public LoadedFileNode( string label, ToolFile file = null ) {
            Label = label;
            File = file;
        }

        public bool Matches( string search ) =>
            File?.Matches( search ) == true || Children.Any( x => x.Matches( search ) );

        private LoadedFileNode AddFile( string label, void* resource ) {
            if( !ToolFile.TryGet( resource, out var file ) ) return null;
            var node = new LoadedFileNode( label, file );
            Children.Add( node );
            return node;
        }

        private void AddGroup( LoadedFileNode group ) {
            if( group.Children.Count > 0 ) Children.Add( group );
        }

        // =====================

        public static LoadedFileNode FromCharacter( CharacterBase* character ) {
            var root = new LoadedFileNode( "" );
            root.AddCharacter( character );

            var weaponIdx = 0;
            var childIdx = 0;
            foreach( var child in character->DrawObject.Object.ChildObjects ) {
                if( child == null || child->GetObjectType() != SceneObjectType.CharacterBase ) continue;
                var childCharacter = ( CharacterBase* )child;

                var isWeapon = childCharacter->GetModelType() == CharacterBase.ModelType.Weapon;
                var group = new LoadedFileNode( isWeapon ? $"Weapon {weaponIdx++}" : $"Child Object {childIdx++}" );
                group.AddCharacter( childCharacter );
                root.AddGroup( group );
            }

            return root;
        }

        private void AddCharacter( CharacterBase* character ) {
            AddVfx( character );
            AddAnimations( character );
            AddSkeletons( character );
            AddModels( character );
        }

        private static string GetSlotName( CharacterBase* character, int slot ) =>
            character->GetModelType() == CharacterBase.ModelType.Human && slot < HumanSlots.Length ? HumanSlots[slot] : $"Slot {slot}";

        private void AddVfx( CharacterBase* character ) {
            if( character->VfxResourceInstances == null ) return;
            var group = new LoadedFileNode( "VFX" );

            var instances = character->VfxResourceInstancesSpan;
            for( var i = 0; i < instances.Length; i++ ) {
                var instance = instances[i].Value;
                if( instance == null || instance->VfxResourceObject == null ) continue;
                group.AddFile( GetSlotName( character, i ), instance->VfxResourceObject->ApricotResourceHandle );
            }

            AddGroup( group );
        }

        private void AddAnimations( CharacterBase* character ) {
            var group = new LoadedFileNode( "Animations" );
            var skeleton = character->Skeleton;

            if( skeleton != null && skeleton->PartialSkeletons != null ) {
                var playing = new LoadedFileNode( "Playing" );
                for( var i = 0; i < skeleton->PartialSkeletonCount; i++ ) playing.AddPlaying( &skeleton->PartialSkeletons[i], i );
                group.AddGroup( playing );
            }

            if( skeleton != null && skeleton->AnimationResourceHandles != null ) {
                for( var i = 0; i < skeleton->PartialSkeletonCount; i++ ) {
                    var table = skeleton->AnimationResourceHandles[i];
                    if( !ToolFile.IsValid( table ) ) continue;

                    var loaded = new LoadedFileNode( $"Loaded for Skeleton {i}" );
                    for( var j = 0; j < table->PapVectors.Length; j++ ) {
                        foreach( var pap in table->PapVectors[j] ) loaded.AddFile( $"Set {j}", pap.Value );
                    }
                    group.AddGroup( loaded );
                }
            }

            group.AddFile( "Face", character->FacePapHandle );

            if( character->MaterialAnimationPacks != null ) {
                var materials = new LoadedFileNode( "Material Animations" );
                for( var i = 0; i < character->SlotCount; i++ ) materials.AddFile( GetSlotName( character, i ), character->MaterialAnimationPacks[i] );
                group.AddGroup( materials );
            }

            AddGroup( group );
        }

        private void AddPlaying( PartialSkeleton* partial, int idx ) {
            var finished = new HashSet<nint>();
            foreach( var controller in partial->AnimationControllersEasedOutFixed ) finished.Add( ( nint )controller.Value );

            var added = new HashSet<nint>();
            foreach( var controller in partial->AnimationControllersFixed ) {
                if( controller.Value == null || finished.Contains( ( nint )controller.Value ) ) continue;
                var pap = controller.Value->PapResourceHandle;
                if( added.Add( ( nint )pap ) ) AddFile( $"Skeleton {idx}", pap );
            }
        }

        private void AddSkeletons( CharacterBase* character ) {
            var group = new LoadedFileNode( "Skeletons" );
            var skeleton = character->Skeleton;

            if( skeleton != null && skeleton->SkeletonResourceHandles != null ) {
                var physics = character->BonePhysicsModule;
                var kineDriver = character->BoneKineDriverModule;

                for( var i = 0; i < skeleton->PartialSkeletonCount; i++ ) {
                    var sklb = group.AddFile( $"Skeleton {i}", skeleton->SkeletonResourceHandles[i] );
                    if( sklb == null ) continue;

                    if( skeleton->PartialSkeletons != null ) sklb.AddFile( "Parameters", skeleton->PartialSkeletons[i].SkeletonParamResourceHandle );
                    if( physics != null && i < physics->BonePhysicsResourceHandles.Length ) sklb.AddFile( "Physics", physics->BonePhysicsResourceHandles[i].Value );
                    if( kineDriver != null && i < kineDriver->PartialSkeletonEntries.Length ) sklb.AddFile( "Kine Driver", kineDriver->PartialSkeletonEntries[i].KineDriverResourceHandle );
                }
            }

            group.AddFile( "Element Ids", character->EID );
            group.AddFile( "Material Animations", character->MaterialAnimationSkeleton );

            AddGroup( group );
        }

        private void AddModels( CharacterBase* character ) {
            if( character->Models == null ) return;
            var group = new LoadedFileNode( "Models" );

            var models = character->ModelsSpan;
            for( var i = 0; i < models.Length; i++ ) {
                var model = models[i].Value;
                if( model == null ) continue;

                var mdl = group.AddFile( GetSlotName( character, i ), model->ModelResourceHandle );
                if( mdl == null ) continue;

                if( character->IMCArray != null ) mdl.AddFile( "Variants", character->IMCArray[i] );
                if( model->Materials == null ) continue;

                var materials = model->MaterialsSpan;
                for( var j = 0; j < materials.Length; j++ ) {
                    var material = materials[j].Value;
                    if( material != null ) mdl.AddMaterial( $"Material {j}", material->MaterialResourceHandle );
                }
            }

            AddGroup( group );
        }

        private void AddMaterial( string label, MaterialResourceHandle* material ) {
            var mtrl = AddFile( label, material );
            if( mtrl == null ) return;

            mtrl.AddFile( "Shader", material->ShaderPackageResourceHandle );
            if( material->Textures == null ) return;
            var textures = material->TexturesSpan;
            for( var i = 0; i < textures.Length; i++ ) mtrl.AddFile( $"Texture {i}", textures[i].TextureResourceHandle );
        }
    }
}