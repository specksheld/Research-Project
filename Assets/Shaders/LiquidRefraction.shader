Shader "ResearchProject/LiquidRefraction"
{
    Properties
    {
        _Color ("Liquid Tint", Color) = (0.25, 0.58, 0.7, 0.78)
        _IOR ("Index of Refraction", Range(1.0, 2.0)) = 1.33
        _Thickness ("Optical Thickness", Range(0.001, 0.2)) = 0.07
        _RefractionStrength ("Refraction Strength", Range(0.0, 2.0)) = 0.8
        _Smoothness ("Surface Smoothness", Range(0.0, 1.0)) = 0.92
    }

    SubShader
    {
        Tags { "Queue"="Transparent+1" "RenderType"="Transparent" "IgnoreProjector"="True" }
        GrabPass { "_LiquidGrabTexture" }

        Pass
        {
            Cull Off
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            UNITY_DECLARE_SCREENSPACE_TEXTURE(_LiquidGrabTexture);

            fixed4 _Color;
            float _IOR;
            float _Thickness;
            float _RefractionStrength;
            float _Smoothness;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 position : SV_POSITION;
                float4 grabPosition : TEXCOORD0;
                float3 viewPosition : TEXCOORD1;
                float3 viewNormal : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata input)
            {
                v2f output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_OUTPUT(v2f, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                output.position = UnityObjectToClipPos(input.vertex);
                output.grabPosition = ComputeGrabScreenPos(output.position);
                output.viewPosition = UnityObjectToViewPos(input.vertex);
                float3 worldNormal = UnityObjectToWorldNormal(input.normal);
                output.viewNormal = mul((float3x3)UNITY_MATRIX_V, worldNormal);
                return output;
            }

            fixed4 frag(v2f input, fixed facing : VFACE) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float3 normal = normalize(input.viewNormal) * (facing >= 0 ? 1.0 : -1.0);
                float3 incident = normalize(input.viewPosition);
                float3 viewDirection = -incident;
                float eta = rcp(max(_IOR, 1.0));
                float3 refracted = refract(incident, normal, eta);
                float2 refractionOffset = (refracted.xy - incident.xy)
                    * (_Thickness * _RefractionStrength * 0.35);

                float2 screenUv = input.grabPosition.xy / input.grabPosition.w;
                float2 sampleUv = screenUv + refractionOffset;
                fixed3 background = UNITY_SAMPLE_SCREENSPACE_TEXTURE(
                    _LiquidGrabTexture, sampleUv).rgb;

                float cosine = saturate(dot(normal, viewDirection));
                float f0 = pow((_IOR - 1.0) / (_IOR + 1.0), 2.0);
                float fresnel = f0 + (1.0 - f0) * pow(1.0 - cosine, 5.0);
                fixed3 tinted = background * _Color.rgb;
                fixed3 surfaceColor = lerp(tinted, fixed3(1.0, 1.0, 1.0), fresnel * 0.55);

                float3 lightDirection = normalize(
                    mul((float3x3)UNITY_MATRIX_V, _WorldSpaceLightPos0.xyz));
                float3 halfDirection = normalize(lightDirection + viewDirection);
                float specularPower = exp2(2.0 + _Smoothness * 10.0);
                float specular = pow(saturate(dot(normal, halfDirection)), specularPower);
                surfaceColor += _LightColor0.rgb * specular * (0.15 + _Smoothness * 0.65);

                float alpha = saturate(_Color.a + fresnel * 0.25);
                return fixed4(surfaceColor, alpha);
            }
            ENDCG
        }
    }
    FallBack Off
}
