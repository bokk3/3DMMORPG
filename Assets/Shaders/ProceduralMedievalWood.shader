Shader "Procedural/Medieval_Wood"
{
    Properties
    {
        _WoodColor1("Wood Color Light", Color) = (0.6, 0.4, 0.2, 1)
        _WoodColor2("Wood Color Dark", Color) = (0.4, 0.25, 0.1, 1)
        _RingFrequency("Ring Frequency", Range(5, 30)) = 15
        _RingVariation("Ring Variation", Range(0, 1)) = 0.4
        _GrainScale("Grain Scale", Range(10, 100)) = 50
        _GrainStrength("Grain Strength", Range(0, 1)) = 0.3
        _Roughness("Roughness", Range(0, 1)) = 0.7
        _NormalStrength("Normal Strength", Range(0, 2)) = 0.8
    }
    
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        
        fixed4 _WoodColor1;
        fixed4 _WoodColor2;
        float _RingFrequency;
        float _RingVariation;
        float _GrainScale;
        float _GrainStrength;
        float _Roughness;
        float _NormalStrength;
        
        struct Input
        {
            float2 uv_MainTex;
            float3 worldPos;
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
        
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float2 uv = IN.uv_MainTex;
            
            // Create wood rings - use UV.x as the main axis for wood grain
            float distanceFromCenter = abs(uv.x - 0.5) * 4.0;
            
            // Add variation to ring pattern with noise
            float ringNoise = fractalNoise(uv * 3.0 + float2(0, _Time.y * 0.01)) * _RingVariation;
            distanceFromCenter += ringNoise;
            
            // Create the ring pattern
            float rings = sin(distanceFromCenter * _RingFrequency) * 0.5 + 0.5;
            rings = pow(rings, 0.8); // Sharpen the rings slightly
            
            // Add wood grain running along the length
            float grain = fractalNoise(float2(uv.x * 2, uv.y * _GrainScale));
            rings += grain * _GrainStrength;
            
            // Add some random variation across the surface
            float surfaceVariation = fractalNoise(uv * 20) * 0.15;
            rings += surfaceVariation;
            
            // Clamp and smooth the pattern
            rings = saturate(rings);
            rings = smoothstep(0.2, 0.8, rings);
            
            // Blend between wood colors
            fixed4 woodColor = lerp(_WoodColor2, _WoodColor1, rings);
            
            // Generate normal map for wood grain
            float normalGrain = fractalNoise(float2(uv.x * 2, uv.y * _GrainScale * 2)) * _NormalStrength;
            float3 normal = float3(
                0, // Minimal horizontal displacement for wood
                1.0,
                ddx(normalGrain) // Grain runs along the wood
            );
            
            o.Albedo = woodColor.rgb;
            o.Normal = normalize(normal);
            o.Metallic = 0;
            o.Smoothness = 1.0 - _Roughness;
        }
        ENDCG
    }
    FallBack "Diffuse"
}