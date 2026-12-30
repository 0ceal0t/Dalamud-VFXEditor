using System.Collections.Generic;
using VfxEditor.Formats.AvfxFormat.Binder;
using VfxEditor.Formats.AvfxFormat.Effector;
using VfxEditor.Formats.AvfxFormat.Emitter;
using VfxEditor.Formats.AvfxFormat.Model;
using VfxEditor.Formats.AvfxFormat.Particle;
using VfxEditor.Formats.AvfxFormat.Scheduler;
using VfxEditor.Formats.AvfxFormat.Texture;
using VfxEditor.Formats.AvfxFormat.Timeline;

namespace VfxEditor.Formats.AvfxFormat.Nodes {
    public class AvfxNodeGroupSet {
        public const uint BinderColor = 0xFF5C8A2B;
        public const uint EmitterColor = 0xFF335E9E;
        public const uint ModelColor = 0xFF302B7D;
        public const uint ParticleColor = 0xFFAD576B;
        public const uint SchedColor = 0xFF5C1FB0;
        public const uint TextureColor = 0xFF1FB066;
        public const uint TimelineColor = 0xFFB0874A;
        public const uint EffectorColor = 0xFFD13D42;

        public readonly NodeGroup<AvfxEffector> Effectors;
        public readonly NodeGroup<AvfxEmitter> Emitters;
        public readonly NodeGroup<AvfxTexture> Textures;
        public readonly NodeGroup<AvfxModel> Models;
        public readonly NodeGroup<AvfxParticle> Particles;
        public readonly NodeGroup<AvfxBinder> Binders;
        public readonly NodeGroup<AvfxTimeline> Timelines;
        public readonly NodeGroup<AvfxScheduler> Schedulers;

        private readonly List<AvfxNodeGroup> AllGroups = [];

        public AvfxNodeGroupSet( AvfxMain main ) {
            Effectors = new NodeGroup<AvfxEffector>( main.Effectors, EffectorColor );
            Emitters = new NodeGroup<AvfxEmitter>( main.Emitters, EmitterColor );
            Textures = new NodeGroup<AvfxTexture>( main.Textures, TextureColor );
            Models = new NodeGroup<AvfxModel>( main.Models, ModelColor );
            Particles = new NodeGroup<AvfxParticle>( main.Particles, ParticleColor );
            Binders = new NodeGroup<AvfxBinder>( main.Binders, BinderColor );
            Timelines = new NodeGroup<AvfxTimeline>( main.Timelines, TimelineColor );
            Schedulers = new NodeGroup<AvfxScheduler>( main.Schedulers, SchedColor );

            AllGroups.AddRange( [
                Schedulers,
                Timelines,
                Emitters,
                Particles,
                Effectors,
                Binders,
                Textures,
                Models
            ] );
        }

        public List<AvfxNode> GetNodes() => [
            .. Schedulers.Items,
            .. Timelines.Items,
            .. Emitters.Items,
            .. Particles.Items,
            .. Effectors.Items,
            .. Binders.Items,
            .. Textures.Items,
            .. Models.Items
        ];

        public void Initialize() => AllGroups.ForEach( group => group.Initialize() );

        public void PreImport( bool hasDependencies ) => AllGroups.ForEach( group => group.PreImport( hasDependencies ) );

        public void PostImport() => AllGroups.ForEach( group => group.PostImport() );

        public void Dispose() => AllGroups.ForEach( group => group.Dispose() );
    }
}