# 🎨 Shader-Based Procedural Assets

## 🌟 **OVERVIEW: GPU-POWERED GENERATION**

Create stunning visual assets using Unity's ShaderGraph and compute shaders - no external art tools needed!

---

## 🏔️ **PROCEDURAL TERRAIN SHADER**

```hlsl
Shader "Custom/ProceduralTerrain"
{
    Properties
    {
        _HeightScale("Height Scale", Range(0, 50)) = 10
        _NoiseScale("Noise Scale", Range(0.001, 0.1)) = 0.01
        _GrassColor("Grass Color", Color) = (0.3, 0.6, 0.2, 1)
        _RockColor("Rock Color", Color) = (0.5, 0.5, 0.5, 1)
        _SnowColor("Snow Color", Color) = (0.9, 0.9, 0.9, 1)
        _GrassHeight("Grass Height", Range(0, 1)) = 0.3
        _SnowHeight("Snow Height", Range(0, 1)) = 0.7
    }
    
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert
        #pragma target 3.0
        
        float _HeightScale;
        float _NoiseScale;
        fixed4 _GrassColor;
        fixed4 _RockColor;
        fixed4 _SnowColor;
        float _GrassHeight;
        float _SnowHeight;
        
        struct Input
        {
            float2 uv_MainTex;
            float3 worldPos;
            float3 worldNormal;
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
            
            // Generate height from noise
            float2 noisePos = v.vertex.xz * _NoiseScale;
            float height = fractalNoise(noisePos) * _HeightScale;
            
            // Modify vertex position
            v.vertex.y += height;
            
            // Recalculate normal for lighting
            float3 pos = v.vertex.xyz;
            float3 tangent = normalize(float3(1, (fractalNoise((noisePos + float2(0.01, 0))) - height) / 0.01, 0));
            float3 bitangent = normalize(float3(0, (fractalNoise((noisePos + float2(0, 0.01))) - height) / 0.01, 1));
            v.normal = normalize(cross(tangent, bitangent));
        }
        
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float2 noisePos = IN.worldPos.xz * _NoiseScale;
            float height = fractalNoise(noisePos);
            float slope = 1.0 - abs(dot(IN.worldNormal, float3(0, 1, 0)));
            
            // Blend colors based on height and slope
            fixed4 finalColor = _GrassColor;
            
            // Rock on steep slopes
            finalColor = lerp(finalColor, _RockColor, slope * 2.0);
            
            // Snow on high areas
            if(height > _SnowHeight)
            {
                finalColor = lerp(finalColor, _SnowColor, (height - _SnowHeight) / (1.0 - _SnowHeight));
            }
            
            o.Albedo = finalColor.rgb;
            o.Metallic = 0;
            o.Smoothness = 0.2;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
```

---

## 🧱 **PROCEDURAL BRICK SHADER**

```hlsl
Shader "Custom/ProceduralBrick"
{
    Properties
    {
        _BrickColor("Brick Color", Color) = (0.7, 0.3, 0.2, 1)
        _MortarColor("Mortar Color", Color) = (0.8, 0.8, 0.8, 1)
        _BrickSize("Brick Size", Vector) = (0.3, 0.15, 0, 0)
        _MortarSize("Mortar Size", Range(0.01, 0.1)) = 0.02
        _Roughness("Roughness", Range(0, 1)) = 0.8
        _BrickOffset("Brick Offset", Range(0, 1)) = 0.5
    }
    
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        
        fixed4 _BrickColor;
        fixed4 _MortarColor;
        float2 _BrickSize;
        float _MortarSize;
        float _Roughness;
        float _BrickOffset;
        
        struct Input
        {
            float2 uv_MainTex;
        };
        
        // Random function
        float random(float2 pos)
        {
            return frac(sin(dot(pos, float2(12.9898, 78.233))) * 43758.5453);
        }
        
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float2 uv = IN.uv_MainTex;
            
            // Scale UV by brick size
            float2 brickUV = uv / _BrickSize;
            
            // Offset every other row
            brickUV.x += step(1, fmod(brickUV.y, 2)) * _BrickOffset;
            
            // Get brick indices
            float2 brickIndex = floor(brickUV);
            float2 brickUVFrac = frac(brickUV);
            
            // Generate random color variation per brick
            float variation = random(brickIndex) * 0.3;
            fixed4 brickColor = _BrickColor * (1.0 + variation);
            
            // Create mortar lines
            float2 mortarMask = step(_MortarSize, brickUVFrac) * step(brickUVFrac, 1.0 - _MortarSize);
            float mortar = mortarMask.x * mortarMask.y;
            
            // Blend brick and mortar
            fixed4 finalColor = lerp(_MortarColor, brickColor, mortar);
            
            // Add some surface variation
            float surfaceNoise = random(uv * 100) * 0.1;
            finalColor.rgb += surfaceNoise;
            
            o.Albedo = finalColor.rgb;
            o.Metallic = 0;
            o.Smoothness = 1.0 - _Roughness;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
```

---

## 🌳 **PROCEDURAL WOOD SHADER**

```hlsl
Shader "Custom/ProceduralWood"
{
    Properties
    {
        _WoodColor1("Wood Color 1", Color) = (0.6, 0.4, 0.2, 1)
        _WoodColor2("Wood Color 2", Color) = (0.4, 0.25, 0.1, 1)
        _RingFrequency("Ring Frequency", Range(1, 50)) = 10
        _RingVariation("Ring Variation", Range(0, 1)) = 0.3
        _GrainScale("Grain Scale", Range(1, 100)) = 20
        _GrainStrength("Grain Strength", Range(0, 1)) = 0.5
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
            
            for(int i = 0; i < 3; i++)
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
            
            // Create wood rings based on distance from center
            float2 center = float2(0.5, 0.5);
            float distance = length(uv - center) * 2.0;
            
            // Add variation to ring pattern
            float ringVariation = fractalNoise(uv * 5) * _RingVariation;
            distance += ringVariation;
            
            // Create ring pattern
            float rings = sin(distance * _RingFrequency) * 0.5 + 0.5;
            
            // Add wood grain
            float grain = fractalNoise(uv * _GrainScale);
            rings += grain * _GrainStrength;
            
            // Blend between wood colors
            fixed4 woodColor = lerp(_WoodColor2, _WoodColor1, rings);
            
            // Add subtle surface variation
            float surfaceDetail = fractalNoise(uv * 50) * 0.1;
            woodColor.rgb += surfaceDetail;
            
            o.Albedo = woodColor.rgb;
            o.Metallic = 0;
            o.Smoothness = 0.3;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
```

---

## ⚔️ **ANIMATED MAGIC EFFECTS SHADER**

```hlsl
Shader "Custom/MagicEffect"
{
    Properties
    {
        _MainColor("Main Color", Color) = (0.2, 0.6, 1, 1)
        _SecondColor("Second Color", Color) = (1, 0.3, 0.8, 1)
        _Speed("Animation Speed", Range(0.1, 5)) = 1
        _Intensity("Effect Intensity", Range(0, 2)) = 1
        _NoiseScale("Noise Scale", Range(1, 50)) = 10
        _DistortionStrength("Distortion", Range(0, 1)) = 0.3
    }
    
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        LOD 200
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        
        CGPROGRAM
        #pragma surface surf Standard alpha fullforwardshadows
        #pragma target 3.0
        
        fixed4 _MainColor;
        fixed4 _SecondColor;
        float _Speed;
        float _Intensity;
        float _NoiseScale;
        float _DistortionStrength;
        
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
            float time = _Time.y * _Speed;
            
            // Create flowing distortion
            float2 distortion = float2(
                fractalNoise(uv * _NoiseScale + time * 0.5),
                fractalNoise(uv * _NoiseScale + time * 0.3 + 100)
            ) * _DistortionStrength;
            
            float2 distortedUV = uv + distortion;
            
            // Create animated pattern
            float pattern1 = fractalNoise(distortedUV * 8 + time);
            float pattern2 = fractalNoise(distortedUV * 12 - time * 0.7);
            
            // Combine patterns
            float combinedPattern = (pattern1 + pattern2) * 0.5;
            combinedPattern = pow(combinedPattern, 2) * _Intensity;
            
            // Create color variation
            fixed4 finalColor = lerp(_MainColor, _SecondColor, sin(time + combinedPattern * 6.28) * 0.5 + 0.5);
            
            // Pulsing effect
            float pulse = sin(time * 3) * 0.2 + 0.8;
            finalColor.rgb *= pulse;
            
            // Edge fade
            float2 center = float2(0.5, 0.5);
            float edgeFade = 1.0 - length(uv - center) * 2;
            edgeFade = saturate(edgeFade);
            
            o.Albedo = finalColor.rgb;
            o.Alpha = finalColor.a * combinedPattern * edgeFade;
            o.Emission = finalColor.rgb * combinedPattern * 2;
        }
        ENDCG
    }
    FallBack "Transparent/Diffuse"
}
```

---

## 🎮 **UNITY SCRIPT INTEGRATION**

```csharp
using UnityEngine;

public class ProceduralMaterialGenerator : MonoBehaviour
{
    [Header("Material Templates")]
    public Material brickTemplate;
    public Material woodTemplate;
    public Material magicTemplate;
    
    [Header("Generation Settings")]
    public bool generateOnStart = true;
    public bool randomizeOnAwake = true;
    
    void Start()
    {
        if (generateOnStart)
        {
            GenerateAllMaterials();
        }
    }
    
    public void GenerateAllMaterials()
    {
        GenerateBrickVariations();
        GenerateWoodVariations();
        GenerateMagicEffects();
    }
    
    private void GenerateBrickVariations()
    {
        // Create 5 different brick materials
        for (int i = 0; i < 5; i++)
        {
            Material newBrick = new Material(brickTemplate);
            
            // Randomize brick colors
            Color baseColor = new Color(
                Random.Range(0.4f, 0.8f),
                Random.Range(0.2f, 0.5f),
                Random.Range(0.1f, 0.3f)
            );
            
            Color mortarColor = new Color(
                Random.Range(0.7f, 0.9f),
                Random.Range(0.7f, 0.9f),
                Random.Range(0.7f, 0.9f)
            );
            
            newBrick.SetColor("_BrickColor", baseColor);
            newBrick.SetColor("_MortarColor", mortarColor);
            newBrick.SetFloat("_Roughness", Random.Range(0.6f, 0.9f));
            newBrick.SetVector("_BrickSize", new Vector4(
                Random.Range(0.2f, 0.4f),
                Random.Range(0.1f, 0.2f),
                0, 0
            ));
            
            // Save material
            #if UNITY_EDITOR
            UnityEditor.AssetDatabase.CreateAsset(newBrick, $"Assets/Materials/Generated_Brick_{i}.mat");
            #endif
        }
    }
    
    private void GenerateWoodVariations()
    {
        Color[] woodColors1 = {
            new Color(0.6f, 0.4f, 0.2f), // Oak
            new Color(0.8f, 0.6f, 0.3f), // Pine
            new Color(0.5f, 0.3f, 0.2f), // Walnut
            new Color(0.7f, 0.5f, 0.4f), // Cherry  
            new Color(0.4f, 0.3f, 0.2f)  // Ebony
        };
        
        for (int i = 0; i < woodColors1.Length; i++)
        {
            Material newWood = new Material(woodTemplate);
            
            Color woodColor2 = woodColors1[i] * 0.7f; // Darker variant
            
            newWood.SetColor("_WoodColor1", woodColors1[i]);
            newWood.SetColor("_WoodColor2", woodColor2);
            newWood.SetFloat("_RingFrequency", Random.Range(8f, 25f));
            newWood.SetFloat("_RingVariation", Random.Range(0.2f, 0.5f));
            newWood.SetFloat("_GrainScale", Random.Range(15f, 35f));
            
            #if UNITY_EDITOR
            UnityEditor.AssetDatabase.CreateAsset(newWood, $"Assets/Materials/Generated_Wood_{i}.mat");
            #endif
        }
    }
    
    private void GenerateMagicEffects()
    {
        // Fire magic
        Material fireMagic = new Material(magicTemplate);
        fireMagic.SetColor("_MainColor", new Color(1f, 0.3f, 0.1f, 0.8f));
        fireMagic.SetColor("_SecondColor", new Color(1f, 0.8f, 0.2f, 0.8f));
        fireMagic.SetFloat("_Speed", 2f);
        
        // Ice magic
        Material iceMagic = new Material(magicTemplate);
        iceMagic.SetColor("_MainColor", new Color(0.2f, 0.6f, 1f, 0.8f));
        iceMagic.SetColor("_SecondColor", new Color(0.8f, 0.9f, 1f, 0.8f));
        iceMagic.SetFloat("_Speed", 0.5f);
        
        // Nature magic
        Material natureMagic = new Material(magicTemplate);
        natureMagic.SetColor("_MainColor", new Color(0.2f, 0.8f, 0.3f, 0.8f));
        natureMagic.SetColor("_SecondColor", new Color(0.6f, 1f, 0.4f, 0.8f));
        natureMagic.SetFloat("_Speed", 1f);
        
        #if UNITY_EDITOR
        UnityEditor.AssetDatabase.CreateAsset(fireMagic, "Assets/Materials/Fire_Magic.mat");
        UnityEditor.AssetDatabase.CreateAsset(iceMagic, "Assets/Materials/Ice_Magic.mat");
        UnityEditor.AssetDatabase.CreateAsset(natureMagic, "Assets/Materials/Nature_Magic.mat");
        #endif
    }
    
    [ContextMenu("Regenerate Materials")]
    public void RegenerateMaterials()
    {
        GenerateAllMaterials();
        Debug.Log("Generated new procedural materials!");
    }
}
```

This shader-based approach creates stunning, performance-optimized materials that look professional while being infinitely customizable through code!

**Ready to implement one of these procedural approaches?** 🎨⚡