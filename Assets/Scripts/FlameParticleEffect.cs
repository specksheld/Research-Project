using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public sealed class FlameParticleEffect : MonoBehaviour
{
    private const int TextureSize = 64;

    [SerializeField] private Shader particleShader;

    private static Material flameMaterial;

    private void Start()
    {
        Material material = GetFlameMaterial(particleShader);
        if (material == null)
        {
            enabled = false;
            return;
        }

        CreateFlameLayer(
            "Outer flame particles",
            material,
            24,
            16f,
            0.34f,
            0.5f,
            0.16f,
            0.28f,
            new Color32(255, 91, 18, 230),
            new Color32(255, 221, 88, 190),
            0.16f,
            0.8f);
        CreateFlameLayer(
            "Inner flame particles",
            material,
            18,
            12f,
            0.14f,
            0.22f,
            0.07f,
            0.14f,
            new Color32(177, 229, 255, 130),
            new Color32(255, 255, 255, 110),
            0.05f,
            1.1f);
        CreateSparks(material);
        CreateFlameLight();
    }

    public void ConfigureShader(Shader shader)
    {
        if (shader == null)
        {
            Debug.LogError("Flame effect shader cannot be null.", this);
            return;
        }

        particleShader = shader;
    }

    private void CreateFlameLayer(
        string layerName,
        Material material,
        int maxParticles,
        float emissionRate,
        float minimumLifetime,
        float maximumLifetime,
        float minimumSize,
        float maximumSize,
        Color startColor,
        Color endColor,
        float noiseStrength,
        float noiseFrequency)
    {
        ParticleSystem particleSystem = CreateParticleSystem(layerName, material, maxParticles);
        ParticleSystem.MainModule main = particleSystem.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(minimumLifetime, maximumLifetime);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.12f, 0.28f);
        main.startSize = new ParticleSystem.MinMaxCurve(minimumSize, maximumSize);
        main.startColor = Color.white;

        ParticleSystem.EmissionModule emission = particleSystem.emission;
        emission.rateOverTime = emissionRate;

        ParticleSystem.ShapeModule shape = particleSystem.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 7f;
        shape.radius = 0.018f;
        shape.length = 0.08f;

        ParticleSystem.VelocityOverLifetimeModule velocity = particleSystem.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.y = new ParticleSystem.MinMaxCurve(0.22f, 0.48f);

        ParticleSystem.NoiseModule noise = particleSystem.noise;
        noise.enabled = true;
        noise.strength = noiseStrength;
        noise.frequency = noiseFrequency;
        noise.scrollSpeed = 0.12f;
        noise.quality = ParticleSystemNoiseQuality.Low;
        noise.damping = true;

        ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particleSystem.colorOverLifetime;
        colorOverLifetime.enabled = true;
        colorOverLifetime.color = CreateColorGradient(startColor, endColor);

        particleSystem.Play();
    }

    private void CreateSparks(Material material)
    {
        ParticleSystem particleSystem = CreateParticleSystem("Ember particles", material, 8);
        ParticleSystem.MainModule main = particleSystem.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.42f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.28f, 0.52f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.025f);
        main.startColor = new Color(1f, 205f / 255f, 104f / 255f, 170f / 255f);

        ParticleSystem.EmissionModule emission = particleSystem.emission;
        emission.rateOverTime = 1.5f;

        ParticleSystem.ShapeModule shape = particleSystem.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 18f;
        shape.radius = 0.025f;

        ParticleSystem.VelocityOverLifetimeModule velocity = particleSystem.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.y = new ParticleSystem.MinMaxCurve(0.28f, 0.58f);

        particleSystem.Play();
    }

    private ParticleSystem CreateParticleSystem(string systemName, Material material, int maxParticles)
    {
        GameObject particleObject = new GameObject(systemName);
        particleObject.transform.SetParent(transform, false);

        ParticleSystem particleSystem = particleObject.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = particleSystem.main;
        main.loop = true;
        main.playOnAwake = false;
        main.maxParticles = maxParticles;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;

        ParticleSystemRenderer particleRenderer = particleObject.GetComponent<ParticleSystemRenderer>();
        particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
        particleRenderer.sharedMaterial = material;
        particleRenderer.shadowCastingMode = ShadowCastingMode.Off;
        particleRenderer.receiveShadows = false;

        return particleSystem;
    }

    private void CreateFlameLight()
    {
        GameObject lightObject = new GameObject("Flame glow");
        lightObject.transform.SetParent(transform, false);
        lightObject.transform.localPosition = new Vector3(0f, 0.12f, 0f);

        Light flameLight = lightObject.AddComponent<Light>();
        flameLight.type = LightType.Point;
        flameLight.color = Color.white;
        flameLight.useColorTemperature = true;
        flameLight.colorTemperature = 1900f;
        flameLight.intensity = 0.9f;
        flameLight.range = 1.8f;
        flameLight.shadows = LightShadows.None;

        FireFlickerSettings flickerSettings = new FireFlickerSettings
        {
            baseIntensity = 0.9f,
            minimumIntensityMultiplier = 0.72f,
            maximumIntensityMultiplier = 1.18f,
            flickerSpeed = 1.7f,
            movementRange = new Vector3(0.015f, 0.025f, 0.015f),
            baseColorTemperature = 1900f,
            colorTemperatureVariation = 140f
        };
        lightObject.AddComponent<FireFlicker>().Configure(flickerSettings);
    }

    private static Gradient CreateColorGradient(Color startColor, Color endColor)
    {
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(startColor, 0f),
                new GradientColorKey(endColor, 0.45f),
                new GradientColorKey(startColor, 1f)
            },
            new[]
            {
                new GradientAlphaKey(startColor.a, 0f),
                new GradientAlphaKey(endColor.a, 0.45f),
                new GradientAlphaKey(0f, 1f)
            });
        return gradient;
    }

    private static Material GetFlameMaterial(Shader particleShader)
    {
        if (flameMaterial != null)
        {
            return flameMaterial;
        }

        Shader shader = particleShader != null
            ? particleShader
            : Shader.Find("Particles/Standard Unlit");
        if (shader == null)
        {
            Debug.LogError("Flame particles require the built-in Particles/Standard Unlit shader.");
            return null;
        }

        Texture2D texture = CreateSoftRadialTexture();
        flameMaterial = new Material(shader)
        {
            name = "Procedural additive flame",
            renderQueue = 3000
        };
        flameMaterial.SetTexture("_MainTex", texture);
        flameMaterial.SetColor("_Color", Color.white);
        flameMaterial.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        flameMaterial.SetInt("_DstBlend", (int)BlendMode.One);
        flameMaterial.SetInt("_ZWrite", 0);
        flameMaterial.EnableKeyword("_MODE_ADDITIVE");
        return flameMaterial;
    }

    private static Texture2D CreateSoftRadialTexture()
    {
        Texture2D texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false)
        {
            name = "Procedural soft flame gradient",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        Color[] pixels = new Color[TextureSize * TextureSize];
        for (int y = 0; y < TextureSize; y++)
        {
            for (int x = 0; x < TextureSize; x++)
            {
                float u = (x + 0.5f) / TextureSize * 2f - 1f;
                float v = (y + 0.5f) / TextureSize * 2f - 1f;
                float distance = Mathf.Sqrt(u * u + v * v);
                float alpha = Mathf.Pow(Mathf.Clamp01(1f - distance), 2.2f);
                pixels[y * TextureSize + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(false, true);
        return texture;
    }
}
