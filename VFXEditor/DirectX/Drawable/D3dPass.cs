using SharpDX.D3DCompiler;
using SharpDX.Direct3D;
using SharpDX.Direct3D11;
using System;
using System.Collections.Generic;

namespace VfxEditor.DirectX.Drawable {
    public enum PassType {
        GBuffer,
        Final
    }

    [Flags]
    public enum ShaderPassFlags {
        None,
        Geometry,
        Pixel,
    }

    public class D3dPass : IDisposable {
        // The same shaders are used by multiple renderers, so only compile each one once
        private static readonly Dictionary<(string, string), CompilationResult> CompiledShaders = [];

        private static CompilationResult Compile( string path, string entry, string profile ) {
            if( CompiledShaders.TryGetValue( (path, entry), out var existing ) ) return existing;
            var result = ShaderBytecode.CompileFromFile( path, entry, profile, include: DirectXManager.IncludeHandler );
            CompiledShaders[(path, entry)] = result;
            return result;
        }

        public static void ClearCompiledShaders() {
            foreach( var shader in CompiledShaders.Values ) shader?.Dispose();
            CompiledShaders.Clear();
        }

        // ========================

        public readonly ShaderPassFlags Flags;
        public readonly PrimitiveTopology Topology;

        private bool GeoEnabled => Flags.HasFlag( ShaderPassFlags.Geometry );
        private bool PixelEnabled => Flags.HasFlag( ShaderPassFlags.Pixel );

        public readonly CompilationResult CompiledGeometryShader;
        public readonly GeometryShader GeometryShader;

        public readonly CompilationResult CompiledVertexShader;
        public readonly VertexShader VertexShader;

        public readonly CompilationResult CompiledPixelShader;
        public readonly PixelShader PixelShader;

        public readonly ShaderSignature Signature;
        public readonly InputLayout Layout;

        public D3dPass( Device device, string path, ShaderPassFlags flags, InputElement[] layout, PrimitiveTopology topology ) {
            Flags = flags;
            Topology = topology;

            CompiledVertexShader = Compile( path, "VS", "vs_4_0" );
            VertexShader = new VertexShader( device, CompiledVertexShader );

            Signature = ShaderSignature.GetInputSignature( CompiledVertexShader );
            Layout = new InputLayout( device, Signature, layout );

            if( GeoEnabled ) {
                CompiledGeometryShader = Compile( path, "GS", "gs_4_0" );
                GeometryShader = new GeometryShader( device, CompiledGeometryShader );
            }

            if( PixelEnabled ) {
                CompiledPixelShader = Compile( path, "PS", "ps_4_0" );
                PixelShader = new PixelShader( device, CompiledPixelShader );
            }
        }

        public virtual void Setup( DeviceContext ctx ) {
            ctx.PixelShader.Set( PixelShader );
            ctx.GeometryShader.Set( GeometryShader );
            ctx.VertexShader.Set( VertexShader );
            ctx.InputAssembler.InputLayout = Layout;
            ctx.InputAssembler.PrimitiveTopology = Topology;
        }

        public void Dispose() {
            Layout?.Dispose();
            Signature?.Dispose();
            PixelShader?.Dispose();
            VertexShader?.Dispose();
            GeometryShader?.Dispose();
            // Compiled shaders are shared, see ClearCompiledShaders()
        }
    }
}