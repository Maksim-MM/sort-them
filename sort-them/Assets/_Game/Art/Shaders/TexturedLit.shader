Shader "SortThem/TexturedLit"
{
    Properties
    {
        _BaseMap("Texture", 2D) = "white" {}
        _BaseColor("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            float4 _BaseColor;
            float4 _BaseMap_ST;
            half4 _CarKeyDir;
            half4 _CarDarkLift;
            half4 _CarWheelLift;
            half4 _CarPileAO;
            half _CarShadowAmbient;

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _ProbeR)
                UNITY_DEFINE_INSTANCED_PROP(float4, _ProbeG)
                UNITY_DEFINE_INSTANCED_PROP(float4, _ProbeB)
            UNITY_INSTANCING_BUFFER_END(Props)

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                half3 ambient : TEXCOORD2;
                float3 positionWS : TEXCOORD3;
                half body : TEXCOORD4;
            };

            Varyings vert(Attributes IN)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(IN);
                VertexPositionInputs p = GetVertexPositionInputs(IN.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(IN.normalOS.xyz);
                o.body = saturate(IN.normalOS.w);
                o.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                float4 pr = UNITY_ACCESS_INSTANCED_PROP(Props, _ProbeR);
                float4 pg = UNITY_ACCESS_INSTANCED_PROP(Props, _ProbeG);
                float4 pb = UNITY_ACCESS_INSTANCED_PROP(Props, _ProbeB);
                float3 n = normalize(o.normalWS);
                if (dot(abs(pr) + abs(pg) + abs(pb), 1) > 0)
                    o.ambient = max(half3(dot(pr.xyz, n) + pr.w, dot(pg.xyz, n) + pg.w, dot(pb.xyz, n) + pb.w), 0);
                else
                    o.ambient = SampleSH(n);
                return o;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 n = normalize(IN.normalWS);
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(IN.positionWS));
                half ndl = saturate(dot(n, mainLight.direction)) * mainLight.shadowAttenuation;
                AmbientOcclusionFactor ssao = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(IN.positionCS));
                half3 ambient = IN.ambient;
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).rgb * _BaseColor.rgb;
                albedo = lerp(albedo, max(albedo, _CarWheelLift.rgb * step(IN.body, 0.25) + _CarDarkLift.rgb * step(0.75, IN.body)), _CarDarkLift.a);
                half key = (1 + _CarKeyDir.w * saturate(dot(n, _CarKeyDir.xyz)) * mainLight.shadowAttenuation) * lerp(1, mainLight.shadowAttenuation, _CarShadowAmbient);
                half pileAo = 1 - _CarPileAO.z * saturate(1 - (IN.positionWS.y - _CarPileAO.x) * _CarPileAO.y);
                half3 col = albedo * (mainLight.color * ndl * ssao.directAmbientOcclusion + ambient * key * ssao.indirectAmbientOcclusion) * pileAo;
                return half4(col, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vertDepth
            #pragma fragment fragDepth
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _BaseColor;
            float4 _BaseMap_ST;
            struct A { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; };
            V vertDepth(A IN) { V o; UNITY_SETUP_INSTANCE_ID(IN); o.positionCS = TransformObjectToHClip(IN.positionOS.xyz); return o; }
            half fragDepth(V IN) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float4 _BaseColor;
            float4 _BaseMap_ST;
            float3 _LightDirection;
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; };
            V vertShadow(A IN)
            {
                V o; UNITY_SETUP_INSTANCE_ID(IN);
                float3 pw = TransformObjectToWorld(IN.positionOS.xyz);
                float3 nw = TransformObjectToWorldNormal(IN.normalOS);
                float4 pc = TransformWorldToHClip(ApplyShadowBias(pw, nw, _LightDirection));
                #if UNITY_REVERSED_Z
                pc.z = min(pc.z, UNITY_NEAR_CLIP_VALUE);
                #else
                pc.z = max(pc.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.positionCS = pc;
                return o;
            }
            half4 fragShadow(V IN) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vertDN
            #pragma fragment fragDN
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _BaseColor;
            float4 _BaseMap_ST;
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            V vertDN(A IN) { V o; UNITY_SETUP_INSTANCE_ID(IN); o.positionCS = TransformObjectToHClip(IN.positionOS.xyz); o.normalWS = TransformObjectToWorldNormal(IN.normalOS); return o; }
            half4 fragDN(V IN) : SV_Target { return half4(normalize(IN.normalWS), 0); }
            ENDHLSL
        }
    }
}
