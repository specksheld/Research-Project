using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public sealed class FireExtinguisherPowderSpray : MonoBehaviour
{
    private const int TextureSize = 64;
    private const int MaximumParticles = 100;
    private const float EmissionRate = 55f;

    private static Material powderMaterial;

    private ParticleSystem powderParticles;
    private ParticleSystem.EmissionModule emission;

    private void Awake()
    {
        Material material = GetPowderMaterial();
        if (material == null)
        {
            enabled = false;
            return;
        }

        GameObject particleObject = new GameObject("Extinguisher powder particles");
        particleObject.transform.SetParent(transform, false);
        powderParticles = particleObject.AddComponent<ParticleSystem>();

        ConfigureParticleSystem(powderParticles, material);
        emission = powderParticles.emission;
        emission.enabled = false;
        powderParticles.Play();
    }

    public void SetSpraying(bool spraying, Vector3 origin, Vector3 direction)
    {
        if (powderParticles == null)
        {
            return;
        }

        if (!spraying || direction.sqrMagnitude < 0.0001f)
        {
            emission.enabled = false;
            return;
        }

        transform.position = origin;
        transform.rotation = Quaternion.FromToRotation(Vector3.up, direction.normalized);
        if (!powderParticles.isPlaying)
        {
            powderParticles.Play();
        }

        emission.enabled = true;
    }

    private static void ConfigureParticleSystem(ParticleSystem particles, Material material)
    {
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = particles.main;
        main.duration = 1f;
        main.loop = true;
        main.playOnAwake = false;
        main.maxParticles = MaximumParticles;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.45f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(6f, 8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.17f);
        main.startColor = Color.white;
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = EmissionRate;

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 10f;
        shape.radius = 0.02f;

        ParticleSystem.LimitVelocityOverLifetimeModule limitVelocity =
            particles.limitVelocityOverLifetime;
        limitVelocity.enabled = true;
        limitVelocity.limit = 1.5f;
        limitVelocity.dampen = 0.5f;
        limitVelocity.separateAxes = false;

        ParticleSystem.SizeOverLifetimeModule size = particles.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.4f),
            new Keyframe(0.18f, 2f),
            new Keyframe(1f, 7f)));

        ParticleSystem.NoiseModule noise = particles.noise;
        noise.enabled = true;
        noise.strength = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.15f),
            new Keyframe(0.35f, 0.35f),
            new Keyframe(1f, 0.8f)));
        noise.frequency = 0.5f;
        noise.scrollSpeed = 0.2f;
        noise.quality = ParticleSystemNoiseQuality.Low;
        noise.damping = true;

        ParticleSystem.RotationOverLifetimeModule rotation = particles.rotationOverLifetime;
        rotation.enabled = true;
        rotation.z = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f);

        ParticleSystem.ColorOverLifetimeModule color = particles.colorOverLifetime;
        color.enabled = true;
        color.color = CreatePowderGradient();

        ParticleSystem.CollisionModule collision = particles.collision;
        collision.enabled = true;
        collision.type = ParticleSystemCollisionType.World;
        collision.mode = ParticleSystemCollisionMode.Collision3D;
        collision.quality = ParticleSystemCollisionQuality.Low;
        collision.dampen = 0.7f;
        collision.bounce = 0f;
        collision.radiusScale = 0.2f;
        collision.maxCollisionShapes = 32;
        collision.enableDynamicColliders = false;
        collision.collidesWith = Physics.AllLayers;

        ParticleSystemRenderer particleRenderer = particles.GetComponent<ParticleSystemRenderer>();
        particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
        particleRenderer.sharedMaterial = material;
        particleRenderer.shadowCastingMode = ShadowCastingMode.Off;
        particleRenderer.receiveShadows = false;
        particleRenderer.minParticleSize = 0.01f;
        particleRenderer.maxParticleSize = 0.12f;
    }

    private static Gradient CreatePowderGradient()
    {
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color32(220, 232, 241, 255), 0f),
                new GradientColorKey(new Color32(238, 239, 230, 255), 0.55f),
                new GradientColorKey(new Color32(222, 226, 225, 255), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0.85f, 0f),
                new GradientAlphaKey(0.55f, 0.22f),
                new GradientAlphaKey(0f, 1f)
            });
        return gradient;
    }

    private static Material GetPowderMaterial()
    {
        if (powderMaterial != null)
        {
            return powderMaterial;
        }

        Shader shader = Shader.Find("Particles/Standard Unlit");
        if (shader == null)
        {
            Debug.LogError(
                "Extinguisher powder requires the built-in Particles/Standard Unlit shader.");
            return null;
        }

        powderMaterial = new Material(shader)
        {
            name = "Procedural extinguisher powder",
            renderQueue = 3000
        };
        powderMaterial.SetTexture("_MainTex", CreatePowderTexture());
        powderMaterial.SetColor("_Color", Color.white);
        powderMaterial.SetInt("_Mode", 2);
        powderMaterial.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        powderMaterial.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        powderMaterial.SetInt("_ZWrite", 0);
        powderMaterial.DisableKeyword("_ALPHATEST_ON");
        powderMaterial.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        powderMaterial.EnableKeyword("_ALPHABLEND_ON");
        return powderMaterial;
    }

    private static Texture2D CreatePowderTexture()
    {
        Texture2D texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false)
        {
            name = "Procedural soft powder noise",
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
                float radius = Mathf.Sqrt(u * u + v * v);
                float radialFade = Mathf.SmoothStep(1f, 0.12f, radius);
                float broadNoise = Mathf.PerlinNoise(x * 0.075f + 13.4f, y * 0.075f + 4.2f);
                float fineNoise = Mathf.PerlinNoise(x * 0.19f + 31.7f, y * 0.19f + 8.9f);
                float noise = Mathf.Lerp(broadNoise, fineNoise, 0.35f);
                float alpha = radialFade * Mathf.Lerp(0.45f, 1f, noise);
                pixels[y * TextureSize + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(false, true);
        return texture;
    }
}
