// The bold dark outline the brief asks for ("towers stubby and toylike with bold
// dark outlines"): an inverted hull, the part's own mesh pushed out along its
// normals and drawn back faces only, in one flat colour. Port of the outline
// next-pass in src/game/visual/toon.gd (Godot: CULL_FRONT, grow, unshaded).
//
// The push is in world space, in metres: the Unity parts are unit meshes scaled
// to size, so an object-space push would stretch with each part's scale.
// Used as a second material on a single-submesh renderer, which Unity draws as a
// second pass over the same mesh.
Shader "HoldTheFord/OutlineHull"
{
    Properties
    {
        _OutlineColor ("Outline colour", Color) = (0.12, 0.1, 0.1, 1)
        _OutlineWidth ("Outline width (metres)", Float) = 0.045
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "OutlineHull"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _OutlineWidth;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS, true);
                output.positionCS = TransformWorldToHClip(positionWS + normalWS * _OutlineWidth);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return _OutlineColor;
            }
            ENDHLSL
        }
    }
}
