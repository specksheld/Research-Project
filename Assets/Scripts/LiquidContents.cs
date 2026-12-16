using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
[RequireComponent(typeof(Collider))]
public sealed class LiquidContents : MonoBehaviour
{
    [SerializeField, Min(0.001f)] private float innerRadius = 0.0358f;
    [SerializeField] private float bottomHeight = 0.01f;
    [SerializeField] private float rimHeight = 0.078f;
    [SerializeField, Range(0f, 1f)] private float fillFraction = 0.65f;
    [SerializeField, Min(1f)] private float refractiveIndex = 1.33f;
    [SerializeField, Min(0f)] private float spillRate = 0.75f;
    [SerializeField] private Material liquidMaterial;
    [SerializeField] private ParticleSystem spillParticles;
    [SerializeField] private UnityEvent<float> spilled = new UnityEvent<float>();

    private const int RadialSegments = 48;
    private const int SurfaceRings = 8;
    private const int VolumeRadialSamples = 12;
    private const int VolumeAngularSamples = 32;
    private const float MinimumNormalY = 0.15f;

    private readonly List<int> triangles = new List<int>();
    private Vector3[] vertices;
    private Mesh liquidMesh;
    private MeshRenderer liquidRenderer;
    private Material runtimeMaterial;
    private bool ownsRuntimeMaterial;
    private Vector3 previousPosition;
    private Quaternion previousRotation;
    private Vector3 previousVelocity;
    private Vector3 previousAngularVelocity;
    private Vector3 filteredAcceleration;
    private Vector3 surfaceNormal = Vector3.up;
    private float waveAmplitude;
    private float surfaceOffset;

    public float FillFraction => fillFraction;
    public event Action<float> OnSpilled;

    private int SideBottomStart => 1 + SurfaceRings * RadialSegments;
    private int SideTopStart => SideBottomStart + RadialSegments;
    private int BottomCenterIndex => SideTopStart + RadialSegments;
    private int BottomRingStart => BottomCenterIndex + 1;

    private void Awake()
    {
        CreateLiquidSurface();
        ConfigureLiquidMaterial();
        ResetMotionHistory();
    }

    private void OnEnable()
    {
        ResetMotionHistory();
    }

    private void OnDestroy()
    {
        if (liquidMesh != null)
        {
            Destroy(liquidMesh);
        }

        if (ownsRuntimeMaterial && runtimeMaterial != null)
        {
            Destroy(runtimeMaterial);
        }
    }

    private void Update()
    {
        float deltaTime = Time.deltaTime;
        if (deltaTime <= 0f || liquidMesh == null)
        {
            return;
        }

        Vector3 velocity = (transform.position - previousPosition) / deltaTime;
        Vector3 rawAcceleration = (velocity - previousVelocity) / deltaTime;
        Vector3 angularVelocity = GetAngularVelocity(transform.rotation, previousRotation, deltaTime);
        Vector3 angularAcceleration = (angularVelocity - previousAngularVelocity) / deltaTime;
        previousPosition = transform.position;
        previousRotation = transform.rotation;
        previousVelocity = velocity;
        previousAngularVelocity = angularVelocity;

        float response = 1f - Mathf.Exp(-deltaTime * 12f);
        filteredAcceleration = Vector3.Lerp(filteredAcceleration, rawAcceleration, response);

        Vector3 centrifugalOffset = transform.right * innerRadius;
        Vector3 effectiveAcceleration = Physics.gravity
            - filteredAcceleration
            - Vector3.Cross(angularAcceleration, centrifugalOffset)
            - Vector3.Cross(angularVelocity, Vector3.Cross(angularVelocity, centrifugalOffset));
        Vector3 localEffectiveAcceleration = transform.InverseTransformDirection(effectiveAcceleration);
        if (localEffectiveAcceleration.sqrMagnitude > 0.0001f)
        {
            Vector3 targetNormal = -localEffectiveAcceleration.normalized;
            if (targetNormal.y < 0f)
            {
                targetNormal = -targetNormal;
            }

            targetNormal.y = Mathf.Max(targetNormal.y, MinimumNormalY);
            targetNormal.Normalize();
            surfaceNormal = Vector3.Slerp(surfaceNormal, targetNormal, 1f - Mathf.Exp(-deltaTime * 7f));
        }

        float motionDrive = Mathf.Clamp(
            filteredAcceleration.magnitude * 0.00035f
                + angularVelocity.magnitude * innerRadius * 0.006f,
            0f,
            0.005f);
        waveAmplitude = Mathf.Max(waveAmplitude * Mathf.Exp(-deltaTime * 1.8f), motionDrive);

        surfaceOffset = FindSurfaceOffset(fillFraction, surfaceNormal);
        Vector2 spillDirection = GetSpillDirection(surfaceNormal);
        float highestRimSurface = (surfaceOffset
            - surfaceNormal.x * spillDirection.x * innerRadius
            - surfaceNormal.z * spillDirection.y * innerRadius) / surfaceNormal.y + 0.0015f;
        float overflowHeight = Mathf.Max(0f, highestRimSurface - rimHeight);
        if (overflowHeight > 0f && fillFraction > 0f)
        {
            float lostFraction = Mathf.Min(
                fillFraction,
                spillRate * overflowHeight / Mathf.Max(rimHeight - bottomHeight, 0.001f) * deltaTime);
            if (lostFraction > 0f)
            {
                fillFraction = Mathf.Max(0f, fillFraction - lostFraction);
                EmitSpill(spillDirection, lostFraction);
                surfaceOffset = FindSurfaceOffset(fillFraction, surfaceNormal);
            }
        }

        UpdateSurfaceVertices(surfaceOffset);
        liquidRenderer.enabled = fillFraction > 0.001f;
    }

    public void Configure(
        float radius,
        float bottom,
        float rim,
        float initialFillFraction,
        Material material,
        float liquidRefractiveIndex = 1.33f)
    {
        innerRadius = Mathf.Max(radius, 0.001f);
        bottomHeight = bottom;
        rimHeight = Mathf.Max(rim, bottom + 0.001f);
        fillFraction = Mathf.Clamp01(initialFillFraction);
        refractiveIndex = Mathf.Max(liquidRefractiveIndex, 1f);
        liquidMaterial = material;

        if (liquidRenderer != null)
        {
            ConfigureLiquidMaterial();
            surfaceOffset = FindSurfaceOffset(fillFraction, surfaceNormal);
            UpdateSurfaceVertices(surfaceOffset);
        }
    }

    public void SetFillFraction(float value)
    {
        fillFraction = Mathf.Clamp01(value);
        if (liquidMesh != null)
        {
            surfaceOffset = FindSurfaceOffset(fillFraction, surfaceNormal);
            UpdateSurfaceVertices(surfaceOffset);
            liquidRenderer.enabled = fillFraction > 0.001f;
        }
    }

    private void CreateLiquidSurface()
    {
        GameObject surface = new GameObject("Liquid Surface");
        surface.transform.SetParent(transform, false);
        MeshFilter filter = surface.AddComponent<MeshFilter>();
        liquidRenderer = surface.AddComponent<MeshRenderer>();
        liquidRenderer.shadowCastingMode = ShadowCastingMode.Off;
        liquidRenderer.receiveShadows = false;

        liquidMesh = new Mesh
        {
            name = "Procedural Liquid Volume"
        };
        liquidMesh.MarkDynamic();
        vertices = new Vector3[BottomRingStart + RadialSegments];
        BuildTriangleIndices();
        liquidMesh.vertices = vertices;
        liquidMesh.triangles = triangles.ToArray();
        filter.sharedMesh = liquidMesh;
        UpdateSurfaceVertices(0f);
    }

    private void BuildTriangleIndices()
    {
        int firstRingStart = 1;
        for (int segment = 0; segment < RadialSegments; segment++)
        {
            int current = firstRingStart + segment;
            int next = firstRingStart + (segment + 1) % RadialSegments;
            triangles.Add(0);
            triangles.Add(next);
            triangles.Add(current);
        }

        for (int ring = 0; ring < SurfaceRings - 1; ring++)
        {
            int innerStart = 1 + ring * RadialSegments;
            int outerStart = innerStart + RadialSegments;
            for (int segment = 0; segment < RadialSegments; segment++)
            {
                int next = (segment + 1) % RadialSegments;
                int innerCurrent = innerStart + segment;
                int innerNext = innerStart + next;
                int outerCurrent = outerStart + segment;
                int outerNext = outerStart + next;
                triangles.Add(innerCurrent);
                triangles.Add(outerNext);
                triangles.Add(outerCurrent);
                triangles.Add(innerCurrent);
                triangles.Add(innerNext);
                triangles.Add(outerNext);
            }
        }

        for (int segment = 0; segment < RadialSegments; segment++)
        {
            int next = (segment + 1) % RadialSegments;
            int bottomCurrent = SideBottomStart + segment;
            int bottomNext = SideBottomStart + next;
            int topCurrent = SideTopStart + segment;
            int topNext = SideTopStart + next;
            triangles.Add(bottomCurrent);
            triangles.Add(topCurrent);
            triangles.Add(topNext);
            triangles.Add(bottomCurrent);
            triangles.Add(topNext);
            triangles.Add(bottomNext);

            triangles.Add(BottomCenterIndex);
            triangles.Add(BottomRingStart + segment);
            triangles.Add(BottomRingStart + next);
        }
    }

    private void ConfigureLiquidMaterial()
    {
        if (ownsRuntimeMaterial && runtimeMaterial != null)
        {
            Destroy(runtimeMaterial);
        }

        Shader shader = Shader.Find("ResearchProject/LiquidRefraction");
        if (shader == null)
        {
            Debug.LogError(
                "LiquidContents requires the ResearchProject/LiquidRefraction shader.",
                this);
            liquidRenderer.enabled = false;
            return;
        }

        Color tint = liquidMaterial != null && liquidMaterial.HasProperty("_Color")
            ? liquidMaterial.GetColor("_Color")
            : new Color(0.25f, 0.58f, 0.7f, 0.78f);
        runtimeMaterial = new Material(shader)
        {
            name = "Runtime " + (liquidMaterial == null ? "Liquid" : liquidMaterial.name)
        };
        runtimeMaterial.SetColor("_Color", tint);
        runtimeMaterial.SetFloat("_IOR", refractiveIndex);
        runtimeMaterial.SetFloat("_Thickness", Mathf.Max(innerRadius * 2f, 0.001f));
        runtimeMaterial.renderQueue = (int)RenderQueue.Transparent + 1;
        liquidRenderer.sharedMaterial = runtimeMaterial;
        ownsRuntimeMaterial = true;
    }

    private float FindSurfaceOffset(float requestedFill, Vector3 normal)
    {
        float extent = innerRadius * (Mathf.Abs(normal.x) + Mathf.Abs(normal.z));
        float low = bottomHeight * normal.y - extent - 0.01f;
        float high = rimHeight * normal.y + extent + 0.01f;
        float targetVolume = Mathf.PI * innerRadius * innerRadius
            * (rimHeight - bottomHeight) * requestedFill;

        for (int iteration = 0; iteration < 18; iteration++)
        {
            float middle = (low + high) * 0.5f;
            if (EstimateVolume(middle, normal) < targetVolume)
            {
                low = middle;
            }
            else
            {
                high = middle;
            }
        }

        return (low + high) * 0.5f;
    }

    private float EstimateVolume(float offset, Vector3 normal)
    {
        float heightSum = 0f;
        for (int radialSample = 0; radialSample < VolumeRadialSamples; radialSample++)
        {
            float radius = innerRadius * Mathf.Sqrt((radialSample + 0.5f) / VolumeRadialSamples);
            for (int angleSample = 0; angleSample < VolumeAngularSamples; angleSample++)
            {
                float angle = 2f * Mathf.PI * angleSample / VolumeAngularSamples;
                float x = radius * Mathf.Cos(angle);
                float z = radius * Mathf.Sin(angle);
                heightSum += Mathf.Clamp(
                    SurfaceHeight(x, z, offset, false, normal),
                    bottomHeight,
                    rimHeight) - bottomHeight;
            }
        }

        float averageHeight = heightSum / (VolumeRadialSamples * VolumeAngularSamples);
        return averageHeight * Mathf.PI * innerRadius * innerRadius;
    }

    private float SurfaceHeight(
        float x,
        float z,
        float offset,
        bool includeWaves,
        Vector3? planeNormal = null)
    {
        Vector3 normal = planeNormal ?? surfaceNormal;
        float y = (offset - normal.x * x - normal.z * z) / normal.y;
        float distanceFromWall = Mathf.Max(0f, innerRadius - Mathf.Sqrt(x * x + z * z));
        float meniscusWidth = Mathf.Max(innerRadius * 0.22f, 0.0005f);
        y += 0.0015f * Mathf.Exp(-distanceFromWall / meniscusWidth);

        if (includeWaves && waveAmplitude > 0f)
        {
            float phase = Time.time * 5f;
            y += waveAmplitude * 0.5f
                * (Mathf.Sin(x * 28f + phase) + Mathf.Sin(z * 24f - phase * 0.87f));
        }

        return Mathf.Clamp(y, bottomHeight, rimHeight);
    }

    private void UpdateSurfaceVertices(float offset)
    {
        vertices[0] = new Vector3(0f, SurfaceHeight(0f, 0f, offset, true), 0f);
        for (int ring = 0; ring < SurfaceRings; ring++)
        {
            float radius = innerRadius * (ring + 1f) / SurfaceRings;
            int start = 1 + ring * RadialSegments;
            for (int segment = 0; segment < RadialSegments; segment++)
            {
                float angle = 2f * Mathf.PI * segment / RadialSegments;
                float x = radius * Mathf.Cos(angle);
                float z = radius * Mathf.Sin(angle);
                vertices[start + segment] = new Vector3(
                    x,
                    SurfaceHeight(x, z, offset, true),
                    z);
            }
        }

        for (int segment = 0; segment < RadialSegments; segment++)
        {
            float angle = 2f * Mathf.PI * segment / RadialSegments;
            float x = innerRadius * Mathf.Cos(angle);
            float z = innerRadius * Mathf.Sin(angle);
            float height = SurfaceHeight(x, z, offset, true);
            vertices[SideBottomStart + segment] = new Vector3(x, bottomHeight, z);
            vertices[SideTopStart + segment] = new Vector3(x, height, z);
            vertices[BottomRingStart + segment] = new Vector3(x, bottomHeight, z);
        }

        vertices[BottomCenterIndex] = new Vector3(0f, bottomHeight, 0f);
        liquidMesh.vertices = vertices;
        liquidMesh.RecalculateNormals();
        liquidMesh.RecalculateBounds();
    }

    private void EmitSpill(Vector2 direction, float lostFraction)
    {
        if (spillParticles != null)
        {
            Vector3 localPoint = new Vector3(
                direction.x * innerRadius,
                rimHeight,
                direction.y * innerRadius);
            spillParticles.transform.position = transform.TransformPoint(localPoint);
            spillParticles.Emit(1);
        }

        spilled?.Invoke(lostFraction);
        OnSpilled?.Invoke(lostFraction);
    }

    private static Vector2 GetSpillDirection(Vector3 normal)
    {
        Vector2 direction = new Vector2(-normal.x, -normal.z);
        return direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
    }

    private void ResetMotionHistory()
    {
        previousPosition = transform.position;
        previousRotation = transform.rotation;
        previousVelocity = Vector3.zero;
        previousAngularVelocity = Vector3.zero;
        filteredAcceleration = Vector3.zero;
    }

    private static Vector3 GetAngularVelocity(
        Quaternion currentRotation,
        Quaternion lastRotation,
        float deltaTime)
    {
        Quaternion delta = currentRotation * Quaternion.Inverse(lastRotation);
        delta.ToAngleAxis(out float angle, out Vector3 axis);
        if (angle > 180f)
        {
            angle -= 360f;
        }

        return axis * (angle * Mathf.Deg2Rad / deltaTime);
    }
}
