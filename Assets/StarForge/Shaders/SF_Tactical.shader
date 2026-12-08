// SF_Tactical: the tactical view's flat side colour (held key, View/FXDirector.Tactical.cs). Drawn only by
// TacticalFeature as an override material over renderers carrying rendering-layer bit 24, after the
// fog pass has muted the world, so the units it paints are not muted. Bits 25-28 pick the colour
// from _SF_TacColors (FXDirector.TacticalCodeColor); alpha is that colour's a x _SF_Tactical (the ease in and
// out), blended, so no clip. Not held, the feature draws nothing and this shader never runs.
Shader "StarForge/Tactical"
{
    Properties { }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Tactical"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back
            // The unit's own depth is in the buffer: pull toward the camera a little so it wins.
            Offset -1, -1

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            // Declared outside any CBUFFER: plain globals (FXDirector.Tactical sets them).
            float4 _SF_TacColors[16];
            float _SF_Tactical;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS   : TEXCOORD0;
                nointerpolation float4 colour : TEXCOORD1;
            };

            Varyings Vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                uint code = (GetMeshRenderingLayer() >> 25) & 15u;
                o.colour = _SF_TacColors[code];
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // Flat, with just enough sun and sky to keep the shape: kept under bloom's threshold.
                float3 n = normalize(i.normalWS);
                half sun = saturate(dot(n, _MainLightPosition.xyz));
                half shade = 0.70 + 0.22 * sun + 0.08 * saturate(n.y);
                return half4(i.colour.rgb * shade, i.colour.a * saturate(_SF_Tactical));
            }
            ENDHLSL
        }
    }
    Fallback Off
}
