Shader "Procedural/Medieval_Stone"
{
    Properties
    {
        _BaseColor("Base Color", Color) = (0.7, 0.7, 0.7, 1)
        _SecondColor("Mortar Color", Color) = (0.5, 0.5, 0.5, 1)
        _StoneSize("Stone Size", Range(0.1, 2.0)) = 0.5
        _MortarWidth("Mortar Width", Range(0.01, 0.2)) = 0.05
        _Roughness("Roughness", Range(0, 1)) = 0.8
        _NormalStrength("Normal Strength", Range(0, 2)) = 1.0
        _NoiseScale("Noise Scale", Range(1, 50)) = 10
    }
    
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        
        fixed4 _BaseColor;
        fixed4 _SecondColor;
        float _StoneSize;
        float _MortarWidth;
        float _Roughness;
        float _NormalStrength;
        float _NoiseScale;
        
        struct Input
        {
            float2 uv_MainTex;
            float3 worldPos;
        };
        
        // Noise function
        float noise(float2 pos)
        {
            return frac(sin(dot(pos, float2(12.9898, 78.233))) * 43758.5453);
        }
        
        // Fractal noise
        float fractalNoise(float2 pos)
        {
            float value = 0.0;
            float amplitude = 0.5;
            float frequency = 1.0;
            
            for(int i = 0; i < 3; i++)
            {
                value += amplitude * noise(pos * frequency);
                amplitude *= 0.5;
                frequency *= 2.0;
            }
            
            return value;
        }
        
        // Voronoi cells for stone pattern
        float2 voronoi(float2 pos)
        {
            float2 cell = floor(pos);
            float2 frac = frac(pos);
            
            float minDist = 1.0;
            float2 minPoint;
            
            for(int y = -1; y <= 1; y++)
            {
                for(int x = -1; x <= 1; x++)
                {
                    float2 neighbor = float2(x, y);
                    float2 point = 0.5 + 0.5 * sin(6.2831 * noise(cell + neighbor));
                    float2 diff = neighbor + point - frac;
                    float dist = length(diff);
                    
                    if(dist < minDist)
                    {
                        minDist = dist;
                        minPoint = point;
                    }
                }
            }
            
            return float2(minDist, noise(cell + minPoint));
        }
        
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float2 uv = IN.uv_MainTex * _StoneSize * 10;
            
            // Generate stone pattern using Voronoi
            float2 voronoiResult = voronoi(uv);
            float stoneMask = step(_MortarWidth, voronoiResult.x);
            
            // Add surface variation with noise
            float surfaceNoise = fractalNoise(IN.worldPos.xz * _NoiseScale) * 0.2;
            float colorVariation = voronoiResult.y * 0.3;
            
            // Blend stone and mortar colors
            fixed4 stoneColor = _BaseColor * (1.0 + colorVariation + surfaceNoise);
            fixed4 mortarColor = _SecondColor;
            fixed4 finalColor = lerp(mortarColor, stoneColor, stoneMask);
            
            // Generate normal map for surface detail
            float normalNoise = fractalNoise(IN.worldPos.xz * _NoiseScale * 2) * _NormalStrength;
            float3 normal = float3(
                ddx(normalNoise),
                1.0,
                ddy(normalNoise)
            );
            
            o.Albedo = finalColor.rgb;
            o.Normal = normalize(normal);
            o.Metallic = 0;
            o.Smoothness = 1.0 - _Roughness;
        }
        ENDCG
    }
    FallBack "Diffuse"
}