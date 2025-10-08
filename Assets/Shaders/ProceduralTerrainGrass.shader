Shader "Procedural/Terrain_Grass"
{
    Properties
    {
        _GrassColor("Grass Color", Color) = (0.3, 0.6, 0.2, 1)
        _DirtColor("Dirt Color", Color) = (0.4, 0.3, 0.2, 1)
        _StoneColor("Stone Color", Color) = (0.6, 0.6, 0.6, 1)
        _NoiseScale("Noise Scale", Range(0.1, 10)) = 1.0
        _HeightVariation("Height Variation", Range(0, 10)) = 2.0
        _SlopeThreshold("Slope Threshold", Range(0, 1)) = 0.3
        _Roughness("Roughness", Range(0, 1)) = 0.8
        _WindSpeed("Wind Speed", Range(0, 5)) = 1.0
        _WindStrength("Wind Strength", Range(0, 1)) = 0.3
    }
    
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert
        #pragma target 3.0
        
        fixed4 _GrassColor;
        fixed4 _DirtColor;
        fixed4 _StoneColor;
        float _NoiseScale;
        float _HeightVariation;
        float _SlopeThreshold;
        float _Roughness;
        float _WindSpeed;
        float _WindStrength;
        
        struct Input
        {
            float2 uv_MainTex;
            float3 worldPos;
            float3 worldNormal;
        };
        
        float noise(float2 pos)
        {
            return frac(sin(dot(pos, float2(12.9898, 78.233))) * 43758.5453);
        }
        
        float fractalNoise(float2 pos)
        {
            float value = 0.0;
            float amplitude = 0.5;
            float frequency = 1.0;
            
            for(int i = 0; i < 4; i++)
            {
                value += amplitude * noise(pos * frequency);
                amplitude *= 0.5;
                frequency *= 2.0;
            }
            
            return value;
        }
        
        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            
            // Generate height variation
            float2 worldPos = mul(unity_ObjectToWorld, v.vertex).xz;
            float heightNoise = fractalNoise(worldPos * _NoiseScale) * _HeightVariation;
            
            // Add wind animation to grass
            float windPhase = _Time.y * _WindSpeed + worldPos.x * 0.1 + worldPos.y * 0.1;
            float windOffset = sin(windPhase) * _WindStrength * 0.1;
            
            v.vertex.y += heightNoise;
            v.vertex.x += windOffset * v.vertex.y * 0.1; // Only affect higher vertices
            
            // Recalculate normal based on height variation
            float3 pos = v.vertex.xyz;
            float deltaX = fractalNoise((worldPos + float2(0.1, 0)) * _NoiseScale) * _HeightVariation - heightNoise;
            float deltaZ = fractalNoise((worldPos + float2(0, 0.1)) * _NoiseScale) * _HeightVariation - heightNoise;
            
            float3 tangent = normalize(float3(1, deltaX / 0.1, 0));
            float3 bitangent = normalize(float3(0, deltaZ / 0.1, 1));
            v.normal = normalize(cross(tangent, bitangent));
        }
        
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float2 worldPos = IN.worldPos.xz;
            
            // Calculate slope from world normal
            float slope = 1.0 - dot(IN.worldNormal, float3(0, 1, 0));
            
            // Generate different noise patterns for texture variation
            float grassNoise = fractalNoise(worldPos * _NoiseScale * 2);
            float dirtNoise = fractalNoise(worldPos * _NoiseScale * 5 + float2(100, 100));
            float stoneNoise = fractalNoise(worldPos * _NoiseScale * 0.5 + float2(200, 200));
            
            // Base grass color with variation
            fixed4 grassColor = _GrassColor * (0.8 + grassNoise * 0.4);
            
            // Dirt patches in low areas
            float dirtMask = smoothstep(0.3, 0.7, dirtNoise) * smoothstep(0.8, 0.2, grassNoise);
            grassColor = lerp(grassColor, _DirtColor, dirtMask * 0.6);
            
            // Stone on steep slopes and high noise areas
            float stoneMask = smoothstep(_SlopeThreshold, _SlopeThreshold + 0.2, slope) + 
                             smoothstep(0.7, 0.9, stoneNoise) * 0.3;
            stoneMask = saturate(stoneMask);
            
            fixed4 finalColor = lerp(grassColor, _StoneColor, stoneMask);
            
            // Add some surface detail
            float surfaceDetail = fractalNoise(worldPos * _NoiseScale * 10) * 0.1;
            finalColor.rgb += surfaceDetail;
            
            // Generate normal map for surface texture
            float normalDetail = fractalNoise(worldPos * _NoiseScale * 20) * 0.5;
            float3 surfaceNormal = float3(
                ddx(normalDetail),
                1.0,
                ddy(normalDetail)
            );
            
            o.Albedo = finalColor.rgb;
            o.Normal = normalize(surfaceNormal);
            o.Metallic = lerp(0, 0.1, stoneMask); // Slightly metallic for stone
            o.Smoothness = lerp(1.0 - _Roughness, 0.3, stoneMask); // Smoother stone
        }
        ENDCG
    }
    FallBack "Diffuse"
}