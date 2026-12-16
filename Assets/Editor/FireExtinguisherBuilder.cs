using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class FireExtinguisherBuilder
{
    private const int RadialSegments = 20;
    private const string ModelFolder = "Assets/Models/FireExtinguisher";
    private const string MaterialFolder = "Assets/Materials/ScienceLab";

    private struct ProfilePoint
    {
        public readonly float radius;
        public readonly float height;

        public ProfilePoint(float radius, float height)
        {
            this.radius = radius;
            this.height = height;
        }
    }

    public static GameObject Build(
        Transform parent,
        Vector3 localPosition,
        Material safetyRedMaterial,
        Material steelMaterial)
    {
        EnsureAssetFolder("Assets/Models");
        EnsureAssetFolder(ModelFolder);

        Material tankPaint = GetOrCreateMaterial(
            "LabExtinguisherPaint",
            safetyRedMaterial.color,
            0.22f,
            0.48f);
        Material rubber = GetOrCreateMaterial(
            "LabExtinguisherRubber",
            new Color32(24, 25, 24, 255),
            0f,
            0.24f);
        Material label = GetOrCreateMaterial(
            "LabExtinguisherLabel",
            new Color32(239, 239, 226, 255),
            0f,
            0.18f,
            true);
        Material labelInk = GetOrCreateMaterial(
            "LabExtinguisherLabelInk",
            new Color32(45, 50, 49, 255),
            0f,
            0.2f,
            true);
        Material pinYellow = GetOrCreateMaterial(
            "LabExtinguisherPin",
            new Color32(237, 185, 43, 255),
            0.05f,
            0.35f);
        Material gaugeFace = GetOrCreateMaterial(
            "LabExtinguisherGaugeFace",
            new Color32(233, 234, 221, 255),
            0f,
            0.2f,
            true);
        Material gaugeGreen = GetOrCreateMaterial(
            "LabExtinguisherGaugeGreen",
            new Color32(67, 151, 92, 255),
            0f,
            0.2f,
            true);
        Material darkInk = GetOrCreateMaterial(
            "LabExtinguisherGaugeInk",
            new Color32(35, 40, 39, 255),
            0f,
            0.2f,
            true);

        GameObject extinguisher = new GameObject("Fire extinguisher");
        extinguisher.transform.SetParent(parent, false);
        extinguisher.transform.localPosition = localPosition;
        CapsuleCollider bodyCollider = extinguisher.AddComponent<CapsuleCollider>();
        bodyCollider.direction = 1;
        bodyCollider.center = new Vector3(0f, -0.01f, 0f);
        bodyCollider.radius = 0.2f;
        bodyCollider.height = 0.88f;

        AddLathedPart(
            extinguisher.transform,
            "Tank shell",
            "FireExtinguisherTank",
            new[]
            {
                P(0f, -0.34f), P(0.14f, -0.34f), P(0.17f, -0.325f),
                P(0.19f, -0.295f), P(0.197f, -0.255f), P(0.198f, -0.2f),
                P(0.198f, 0.12f), P(0.195f, 0.17f), P(0.183f, 0.21f),
                P(0.16f, 0.245f), P(0.13f, 0.275f), P(0.095f, 0.3f),
                P(0.067f, 0.318f), P(0.057f, 0.337f), P(0.052f, 0.36f),
                P(0f, 0.36f)
            },
            tankPaint,
            Vector3.zero,
            Vector3.zero);

        AddLathedPart(
            extinguisher.transform,
            "Rubber base skirt",
            "FireExtinguisherBase",
            new[]
            {
                P(0f, -0.435f), P(0.17f, -0.435f), P(0.195f, -0.425f),
                P(0.207f, -0.4f), P(0.208f, -0.365f), P(0.201f, -0.335f),
                P(0.19f, -0.32f), P(0f, -0.32f)
            },
            rubber,
            Vector3.zero,
            Vector3.zero);

        AddCurvedLabel(extinguisher.transform, label, labelInk);
        BuildValve(extinguisher.transform, steelMaterial, rubber, pinYellow);
        BuildPressureGauge(extinguisher.transform, steelMaterial, gaugeFace, gaugeGreen, darkInk);
        BuildHoseAndNozzle(extinguisher.transform, rubber, steelMaterial);
        return extinguisher;
    }

    private static void BuildValve(
        Transform root,
        Material steel,
        Material rubber,
        Material pinMaterial)
    {
        AddLathedPart(
            root,
            "Tank neck ring",
            "FireExtinguisherNeckRing",
            new[]
            {
                P(0f, 0f), P(0.056f, 0f), P(0.07f, 0.009f),
                P(0.07f, 0.035f), P(0.062f, 0.047f), P(0f, 0.047f)
            },
            steel,
            new Vector3(0f, 0.325f, 0f),
            Vector3.zero);
        AddLathedPart(
            root,
            "Valve body",
            "FireExtinguisherValveBody",
            new[]
            {
                P(0f, 0f), P(0.038f, 0f), P(0.047f, 0.012f),
                P(0.047f, 0.054f), P(0.036f, 0.075f), P(0.027f, 0.09f),
                P(0f, 0.09f)
            },
            steel,
            new Vector3(0f, 0.365f, 0f),
            Vector3.zero);
        AddLathedPart(
            root,
            "Valve bonnet",
            "FireExtinguisherValveBonnet",
            new[]
            {
                P(0f, 0f), P(0.022f, 0f), P(0.026f, 0.008f),
                P(0.026f, 0.022f), P(0.018f, 0.03f), P(0f, 0.03f)
            },
            steel,
            new Vector3(0f, 0.44f, 0f),
            Vector3.zero);

        AddLathedPart(
            root,
            "Fixed handle",
            "FireExtinguisherFixedHandle",
            RodProfile(0.012f, 0.25f),
            steel,
            new Vector3(0f, 0.43f, 0f),
            new Vector3(0f, 0f, 90f));
        AddLathedPart(
            root,
            "Operating lever",
            "FireExtinguisherOperatingLever",
            RodProfile(0.009f, 0.23f),
            steel,
            new Vector3(0f, 0.475f, 0f),
            new Vector3(0f, 0f, 90f));

        for (int side = -1; side <= 1; side += 2)
        {
            AddLathedPart(
                root,
                "Handle support " + side,
                "FireExtinguisherHandleSupport" + side,
                RodProfile(0.006f, 0.045f),
                steel,
                new Vector3(side * 0.028f, 0.43f, 0f),
                Vector3.zero);
        }

        AddLathedPart(
            root,
            "Safety pin shaft",
            "FireExtinguisherSafetyPinShaft",
            RodProfile(0.0028f, 0.055f),
            pinMaterial,
            new Vector3(-0.035f, 0.447f, -0.025f),
            new Vector3(90f, 0f, 0f));
        AddMeshPart(
            root,
            "Safety pin ring",
            "FireExtinguisherSafetyPinRing",
            CreateTorusMesh("FireExtinguisherSafetyPinRing", 0.015f, 0.0026f, 12, 6),
            pinMaterial,
            new Vector3(-0.055f, 0.45f, -0.055f),
            Vector3.zero);

        AddLathedPart(
            root,
            "Hose valve coupling",
            "FireExtinguisherHoseCoupling",
            new[]
            {
                P(0f, 0f), P(0.019f, 0f), P(0.022f, 0.006f),
                P(0.022f, 0.026f), P(0.017f, 0.032f), P(0f, 0.032f)
            },
            steel,
            new Vector3(0.128f, 0.31f, -0.105f),
            new Vector3(0f, 0f, 42f));
    }

    private static void BuildPressureGauge(
        Transform root,
        Material steel,
        Material face,
        Material green,
        Material ink)
    {
        AddLathedPart(
            root,
            "Pressure gauge bezel",
            "FireExtinguisherGaugeBezel",
            new[]
            {
                P(0f, 0f), P(0.041f, 0f), P(0.049f, 0.006f),
                P(0.049f, 0.022f), P(0.044f, 0.028f), P(0f, 0.028f)
            },
            steel,
            new Vector3(0.105f, 0.385f, -0.082f),
            new Vector3(90f, 0f, 0f));
        AddLathedPart(
            root,
            "Gauge face",
            "FireExtinguisherGaugeFace",
            new[]
            {
                P(0f, 0f), P(0.041f, 0f), P(0.041f, 0.003f), P(0f, 0.003f)
            },
            face,
            new Vector3(0.105f, 0.385f, -0.084f),
            new Vector3(90f, 0f, 0f));

        AddMeshPart(
            root,
            "Gauge safe range",
            "FireExtinguisherGaugeRange",
            CreateAnnularSectorMesh("FireExtinguisherGaugeRange", 0.029f, 0.035f, 40f, 140f, 16, -0.088f),
            green,
            new Vector3(0.105f, 0.385f, 0f),
            Vector3.zero);
        AddMeshPart(
            root,
            "Gauge graduations",
            "FireExtinguisherGaugeGraduations",
            CreateGaugeTicksMesh("FireExtinguisherGaugeGraduations", 8, 0.034f, 0.007f, -0.089f),
            ink,
            new Vector3(0.105f, 0.385f, 0f),
            Vector3.zero);
        AddMeshPart(
            root,
            "Gauge needle",
            "FireExtinguisherGaugeNeedle",
            CreateNeedleMesh("FireExtinguisherGaugeNeedle", 0.026f, 110f, -0.09f),
            ink,
            new Vector3(0.105f, 0.385f, 0f),
            Vector3.zero);
        AddMeshPart(
            root,
            "Gauge needle pivot",
            "FireExtinguisherGaugePivot",
            CreateDiscMesh("FireExtinguisherGaugePivot", 0.0045f, -0.091f, 12),
            steel,
            new Vector3(0.105f, 0.385f, 0f),
            Vector3.zero);

        AddLathedPart(
            root,
            "Gauge connector",
            "FireExtinguisherGaugeConnector",
            RodProfile(0.008f, 0.09f),
            steel,
            new Vector3(0.055f, 0.39f, -0.015f),
            new Vector3(0f, 0f, 90f));
    }

    private static void BuildHoseAndNozzle(Transform root, Material rubber, Material steel)
    {
        Vector3[] hosePoints = CreateBezierPoints(
            new Vector3(0.14f, 0.31f, -0.115f),
            new Vector3(0.25f, 0.2f, -0.16f),
            new Vector3(0.27f, -0.13f, -0.15f),
            new Vector3(0.215f, -0.29f, -0.12f),
            12);
        Vector3[] returnCurve = CreateBezierPoints(
            hosePoints[hosePoints.Length - 1],
            new Vector3(0.19f, -0.39f, -0.15f),
            new Vector3(0.04f, -0.38f, -0.18f),
            new Vector3(0.045f, -0.26f, -0.18f),
            12);
        List<Vector3> combinedPoints = new List<Vector3>(hosePoints);
        for (int i = 1; i < returnCurve.Length; i++)
        {
            combinedPoints.Add(returnCurve[i]);
        }

        AddMeshPart(
            root,
            "Extinguisher hose",
            "FireExtinguisherHose",
            CreateTubeMesh("FireExtinguisherHose", combinedPoints.ToArray(), 0.015f, 6),
            rubber,
            Vector3.zero,
            Vector3.zero);
        AddLathedPart(
            root,
            "Hose upper coupling",
            "FireExtinguisherHoseUpperCoupling",
            new[]
            {
                P(0f, 0f), P(0.018f, 0f), P(0.02f, 0.008f),
                P(0.018f, 0.026f), P(0f, 0.026f)
            },
            steel,
            new Vector3(0.135f, 0.29f, -0.12f),
            new Vector3(0f, 0f, 48f));

        CreateBoxDetail(
            "Hose retaining clip",
            root,
            new Vector3(0.18f, -0.27f, -0.18f),
            new Vector3(0.065f, 0.035f, 0.018f),
            steel,
            new Vector3(0f, 0f, -10f));
        CreateBoxDetail(
            "Hose retaining clip lower arm",
            root,
            new Vector3(0.2f, -0.29f, -0.155f),
            new Vector3(0.015f, 0.045f, 0.025f),
            steel);

        GameObject nozzle = new GameObject("Extinguisher spray handle");
        nozzle.transform.SetParent(root, false);
        nozzle.transform.localPosition = new Vector3(0.045f, -0.26f, -0.18f);
        nozzle.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        AddLathedPart(
            nozzle.transform,
            "Spray nozzle",
            "FireExtinguisherSprayNozzle",
            new[]
            {
                P(0f, 0f), P(0.012f, 0f), P(0.014f, 0.018f),
                P(0.014f, 0.065f), P(0.022f, 0.078f),
                P(0.027f, 0.085f), P(0.023f, 0.09f), P(0f, 0.09f)
            },
            rubber,
            Vector3.zero,
            Vector3.zero);
        AddLathedPart(
            nozzle.transform,
            "Nozzle grip",
            "FireExtinguisherNozzleGrip",
            RodProfile(0.018f, 0.045f),
            rubber,
            new Vector3(-0.025f, 0.025f, 0f),
            new Vector3(0f, 0f, 90f));
    }

    private static void AddCurvedLabel(Transform root, Material label, Material ink)
    {
        AddMeshPart(
            root,
            "Curved instruction label",
            "FireExtinguisherLabel",
            CreateCurvedPanelMesh("FireExtinguisherLabel", new[]
            {
                new RectPanel(-0.078f, 0.078f, -0.19f, 0.105f, 0.0012f)
            }, 0.198f, 12, 8),
            label,
            Vector3.zero,
            Vector3.zero);

        List<RectPanel> printedDetails = new List<RectPanel>
        {
            new RectPanel(-0.062f, 0.062f, 0.072f, 0.084f, 0.0025f),
            new RectPanel(-0.058f, 0.058f, 0.045f, 0.049f, 0.0025f),
            new RectPanel(-0.058f, 0.048f, 0.021f, 0.024f, 0.0025f),
            new RectPanel(-0.058f, 0.058f, -0.005f, -0.001f, 0.0025f),
            new RectPanel(-0.058f, 0.035f, -0.03f, -0.026f, 0.0025f),
            new RectPanel(-0.058f, 0.058f, -0.055f, -0.051f, 0.0025f),
            new RectPanel(-0.058f, 0.042f, -0.08f, -0.076f, 0.0025f),
            new RectPanel(-0.058f, 0.058f, -0.105f, -0.101f, 0.0025f),
            new RectPanel(-0.058f, 0.03f, -0.13f, -0.126f, 0.0025f),
            new RectPanel(-0.058f, 0.058f, -0.155f, -0.151f, 0.0025f)
        };
        AddMeshPart(
            root,
            "Label printing",
            "FireExtinguisherLabelPrinting",
            CreateCurvedPanelMesh("FireExtinguisherLabelPrinting", printedDetails, 0.198f, 2, 1),
            ink,
            Vector3.zero,
            Vector3.zero);
    }

    private struct RectPanel
    {
        public readonly float minX;
        public readonly float maxX;
        public readonly float minY;
        public readonly float maxY;
        public readonly float offset;

        public RectPanel(float minX, float maxX, float minY, float maxY, float offset)
        {
            this.minX = minX;
            this.maxX = maxX;
            this.minY = minY;
            this.maxY = maxY;
            this.offset = offset;
        }
    }

    private static ProfilePoint[] RodProfile(float radius, float length)
    {
        float halfLength = length * 0.5f;
        return new[]
        {
            P(0f, -halfLength), P(radius * 0.72f, -halfLength),
            P(radius, -halfLength + radius), P(radius, halfLength - radius),
            P(radius * 0.72f, halfLength), P(0f, halfLength)
        };
    }

    private static void AddLathedPart(
        Transform parent,
        string partName,
        string meshName,
        ProfilePoint[] profile,
        Material material,
        Vector3 localPosition,
        Vector3 localEulerAngles)
    {
        AddMeshPart(
            parent,
            partName,
            meshName,
            CreateLatheMesh(meshName, profile, RadialSegments),
            material,
            localPosition,
            localEulerAngles);
    }

    private static void AddMeshPart(
        Transform parent,
        string partName,
        string meshName,
        Mesh mesh,
        Material material,
        Vector3 localPosition,
        Vector3 localEulerAngles)
    {
        GameObject part = new GameObject(partName);
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localEulerAngles = localEulerAngles;
        part.AddComponent<MeshFilter>().sharedMesh = SaveMeshAsset(meshName, mesh);
        part.AddComponent<MeshRenderer>().sharedMaterial = material;
    }

    private static Mesh CreateLatheMesh(string meshName, ProfilePoint[] profile, int segments)
    {
        List<Vector3> vertices = new List<Vector3>(profile.Length * segments);
        List<int> triangles = new List<int>((profile.Length - 1) * segments * 6);
        for (int ring = 0; ring < profile.Length; ring++)
        {
            for (int segment = 0; segment < segments; segment++)
            {
                float angle = 2f * Mathf.PI * segment / segments;
                vertices.Add(new Vector3(
                    profile[ring].radius * Mathf.Cos(angle),
                    profile[ring].height,
                    profile[ring].radius * Mathf.Sin(angle)));
            }
        }

        for (int ring = 0; ring < profile.Length - 1; ring++)
        {
            int currentRing = ring * segments;
            int nextRing = (ring + 1) * segments;
            for (int segment = 0; segment < segments; segment++)
            {
                int nextSegment = (segment + 1) % segments;
                int lower = currentRing + segment;
                int lowerNext = currentRing + nextSegment;
                int upper = nextRing + segment;
                int upperNext = nextRing + nextSegment;
                triangles.Add(lower);
                triangles.Add(upper);
                triangles.Add(upperNext);
                triangles.Add(lower);
                triangles.Add(upperNext);
                triangles.Add(lowerNext);
            }
        }

        Mesh mesh = new Mesh();
        mesh.name = meshName;
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Vector3[] CreateBezierPoints(
        Vector3 p0,
        Vector3 p1,
        Vector3 p2,
        Vector3 p3,
        int segments)
    {
        Vector3[] points = new Vector3[segments + 1];
        for (int i = 0; i <= segments; i++)
        {
            float t = i / (float)segments;
            float inverse = 1f - t;
            points[i] = inverse * inverse * inverse * p0
                + 3f * inverse * inverse * t * p1
                + 3f * inverse * t * t * p2
                + t * t * t * p3;
        }

        return points;
    }

    private static Mesh CreateTubeMesh(string meshName, Vector3[] points, float radius, int sides)
    {
        List<Vector3> vertices = new List<Vector3>(points.Length * sides + 2);
        List<int> triangles = new List<int>((points.Length - 1) * sides * 6 + sides * 6);
        for (int ring = 0; ring < points.Length; ring++)
        {
            Vector3 tangent = ring == 0
                ? (points[1] - points[0]).normalized
                : ring == points.Length - 1
                    ? (points[ring] - points[ring - 1]).normalized
                    : (points[ring + 1] - points[ring - 1]).normalized;
            Vector3 reference = Mathf.Abs(Vector3.Dot(tangent, Vector3.up)) > 0.92f
                ? Vector3.forward
                : Vector3.up;
            Vector3 normal = Vector3.Cross(tangent, reference).normalized;
            Vector3 binormal = Vector3.Cross(tangent, normal).normalized;

            for (int side = 0; side < sides; side++)
            {
                float angle = 2f * Mathf.PI * side / sides;
                vertices.Add(points[ring]
                    + radius * (normal * Mathf.Cos(angle) + binormal * Mathf.Sin(angle)));
            }
        }

        for (int ring = 0; ring < points.Length - 1; ring++)
        {
            int currentRing = ring * sides;
            int nextRing = (ring + 1) * sides;
            for (int side = 0; side < sides; side++)
            {
                int nextSide = (side + 1) % sides;
                int a = currentRing + side;
                int b = currentRing + nextSide;
                int c = nextRing + side;
                int d = nextRing + nextSide;
                triangles.Add(a);
                triangles.Add(b);
                triangles.Add(d);
                triangles.Add(a);
                triangles.Add(d);
                triangles.Add(c);
            }
        }

        int startCap = vertices.Count;
        vertices.Add(points[0]);
        int endCap = vertices.Count;
        vertices.Add(points[points.Length - 1]);
        for (int side = 0; side < sides; side++)
        {
            int nextSide = (side + 1) % sides;
            triangles.Add(startCap);
            triangles.Add(nextSide);
            triangles.Add(side);
            int endRing = (points.Length - 1) * sides;
            triangles.Add(endCap);
            triangles.Add(endRing + side);
            triangles.Add(endRing + nextSide);
        }

        Mesh mesh = new Mesh();
        mesh.name = meshName;
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Mesh CreateTorusMesh(
        string meshName,
        float majorRadius,
        float tubeRadius,
        int majorSegments,
        int tubeSegments)
    {
        List<Vector3> vertices = new List<Vector3>(majorSegments * tubeSegments);
        List<int> triangles = new List<int>(majorSegments * tubeSegments * 6);
        for (int major = 0; major < majorSegments; major++)
        {
            float u = 2f * Mathf.PI * major / majorSegments;
            for (int tube = 0; tube < tubeSegments; tube++)
            {
                float v = 2f * Mathf.PI * tube / tubeSegments;
                float ringRadius = majorRadius + tubeRadius * Mathf.Cos(v);
                vertices.Add(new Vector3(
                    ringRadius * Mathf.Cos(u),
                    ringRadius * Mathf.Sin(u),
                    tubeRadius * Mathf.Sin(v)));
            }
        }

        for (int major = 0; major < majorSegments; major++)
        {
            int nextMajor = (major + 1) % majorSegments;
            for (int tube = 0; tube < tubeSegments; tube++)
            {
                int nextTube = (tube + 1) % tubeSegments;
                int a = major * tubeSegments + tube;
                int b = major * tubeSegments + nextTube;
                int c = nextMajor * tubeSegments + tube;
                int d = nextMajor * tubeSegments + nextTube;
                triangles.Add(a);
                triangles.Add(c);
                triangles.Add(d);
                triangles.Add(a);
                triangles.Add(d);
                triangles.Add(b);
            }
        }

        Mesh mesh = new Mesh();
        mesh.name = meshName;
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Mesh CreateCurvedPanelMesh(
        string meshName,
        IList<RectPanel> panels,
        float radius,
        int xSegments,
        int ySegments)
    {
        List<Vector3> vertices = new List<Vector3>();
        List<int> triangles = new List<int>();
        foreach (RectPanel panel in panels)
        {
            int start = vertices.Count;
            for (int y = 0; y <= ySegments; y++)
            {
                float height = Mathf.Lerp(panel.minY, panel.maxY, y / (float)ySegments);
                for (int x = 0; x <= xSegments; x++)
                {
                    float horizontal = Mathf.Lerp(panel.minX, panel.maxX, x / (float)xSegments);
                    float depth = -Mathf.Sqrt(Mathf.Max(0f, radius * radius - horizontal * horizontal))
                        - panel.offset;
                    vertices.Add(new Vector3(horizontal, height, depth));
                }
            }

            int rowLength = xSegments + 1;
            for (int y = 0; y < ySegments; y++)
            {
                for (int x = 0; x < xSegments; x++)
                {
                    int lower = start + y * rowLength + x;
                    int upper = lower + rowLength;
                    triangles.Add(lower);
                    triangles.Add(upper);
                    triangles.Add(upper + 1);
                    triangles.Add(lower);
                    triangles.Add(upper + 1);
                    triangles.Add(lower + 1);
                }
            }
        }

        return CreateMesh(meshName, vertices, triangles);
    }

    private static Mesh CreateDiscMesh(string meshName, float radius, float z, int segments)
    {
        List<Vector3> vertices = new List<Vector3>(segments + 1)
        {
            new Vector3(0f, 0f, z)
        };
        List<int> triangles = new List<int>(segments * 3);
        for (int i = 0; i < segments; i++)
        {
            float angle = 2f * Mathf.PI * i / segments;
            vertices.Add(new Vector3(radius * Mathf.Cos(angle), radius * Mathf.Sin(angle), z));
        }

        for (int i = 0; i < segments; i++)
        {
            triangles.Add(0);
            triangles.Add((i + 1) % segments + 1);
            triangles.Add(i + 1);
        }

        return CreateMesh(meshName, vertices, triangles);
    }

    private static Mesh CreateAnnularSectorMesh(
        string meshName,
        float innerRadius,
        float outerRadius,
        float startAngle,
        float endAngle,
        int segments,
        float z)
    {
        List<Vector3> vertices = new List<Vector3>((segments + 1) * 2);
        List<int> triangles = new List<int>(segments * 6);
        for (int i = 0; i <= segments; i++)
        {
            float angle = Mathf.Lerp(startAngle, endAngle, i / (float)segments) * Mathf.Deg2Rad;
            float x = Mathf.Cos(angle);
            float y = Mathf.Sin(angle);
            vertices.Add(new Vector3(innerRadius * x, innerRadius * y, z));
            vertices.Add(new Vector3(outerRadius * x, outerRadius * y, z));
        }

        for (int i = 0; i < segments; i++)
        {
            int inner = i * 2;
            int outer = inner + 1;
            int nextInner = inner + 2;
            int nextOuter = inner + 3;
            triangles.Add(inner);
            triangles.Add(nextInner);
            triangles.Add(nextOuter);
            triangles.Add(inner);
            triangles.Add(nextOuter);
            triangles.Add(outer);
        }

        return CreateMesh(meshName, vertices, triangles);
    }

    private static Mesh CreateGaugeTicksMesh(
        string meshName,
        int tickCount,
        float radius,
        float length,
        float z)
    {
        List<Vector3> vertices = new List<Vector3>(tickCount * 4);
        List<int> triangles = new List<int>(tickCount * 6);
        for (int tick = 0; tick < tickCount; tick++)
        {
            float angle = Mathf.Lerp(205f, -25f, tick / (float)(tickCount - 1)) * Mathf.Deg2Rad;
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2 tangent = new Vector2(-direction.y, direction.x);
            Vector2 outer = direction * radius;
            Vector2 inner = direction * (radius - length);
            Vector2 halfWidth = tangent * 0.0007f;
            AddQuad(
                vertices,
                triangles,
                new Vector3(inner.x - halfWidth.x, inner.y - halfWidth.y, z),
                new Vector3(outer.x - halfWidth.x, outer.y - halfWidth.y, z),
                new Vector3(outer.x + halfWidth.x, outer.y + halfWidth.y, z),
                new Vector3(inner.x + halfWidth.x, inner.y + halfWidth.y, z));
        }

        return CreateMesh(meshName, vertices, triangles);
    }

    private static Mesh CreateNeedleMesh(string meshName, float length, float angle, float z)
    {
        float radians = angle * Mathf.Deg2Rad;
        Vector2 direction = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        Vector2 side = new Vector2(-direction.y, direction.x) * 0.0012f;
        List<Vector3> vertices = new List<Vector3>
        {
            new Vector3(-side.x, -side.y, z),
            new Vector3(side.x, side.y, z),
            new Vector3(direction.x * length, direction.y * length, z)
        };
        return CreateMesh(meshName, vertices, new List<int> { 0, 2, 1 });
    }

    private static void AddQuad(
        List<Vector3> vertices,
        List<int> triangles,
        Vector3 a,
        Vector3 b,
        Vector3 c,
        Vector3 d)
    {
        int start = vertices.Count;
        vertices.Add(a);
        vertices.Add(b);
        vertices.Add(c);
        vertices.Add(d);
        triangles.Add(start);
        triangles.Add(start + 2);
        triangles.Add(start + 1);
        triangles.Add(start);
        triangles.Add(start + 3);
        triangles.Add(start + 2);
    }

    private static Mesh CreateMesh(string meshName, List<Vector3> vertices, List<int> triangles)
    {
        Mesh mesh = new Mesh();
        mesh.name = meshName;
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void CreateBoxDetail(
        string partName,
        Transform parent,
        Vector3 localPosition,
        Vector3 localScale,
        Material material,
        Vector3 localEulerAngles = default(Vector3))
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = partName;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = localScale;
        part.transform.localEulerAngles = localEulerAngles;
        part.GetComponent<MeshRenderer>().sharedMaterial = material;
        Object.DestroyImmediate(part.GetComponent<BoxCollider>());
    }

    private static Mesh SaveMeshAsset(string meshName, Mesh generatedMesh)
    {
        string assetPath = ModelFolder + "/" + meshName + ".asset";
        Mesh savedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        if (savedMesh == null)
        {
            AssetDatabase.CreateAsset(generatedMesh, assetPath);
            return generatedMesh;
        }

        EditorUtility.CopySerialized(generatedMesh, savedMesh);
        savedMesh.name = meshName;
        EditorUtility.SetDirty(savedMesh);
        Object.DestroyImmediate(generatedMesh);
        return savedMesh;
    }

    private static Material GetOrCreateMaterial(
        string materialName,
        Color color,
        float metallic,
        float smoothness,
        bool doubleSided = false)
    {
        string assetPath = MaterialFolder + "/" + materialName + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
        if (material == null)
        {
            Shader standard = Shader.Find("Standard");
            if (standard == null)
            {
                throw new System.InvalidOperationException("The built-in Standard shader is unavailable.");
            }

            material = new Material(standard);
            material.name = materialName;
            AssetDatabase.CreateAsset(material, assetPath);
        }

        material.color = color;
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Glossiness", smoothness);
        material.SetInt("_Cull", doubleSided ? (int)CullMode.Off : (int)CullMode.Back);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void EnsureAssetFolder(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath))
        {
            return;
        }

        string parentFolder = System.IO.Path.GetDirectoryName(folderPath).Replace('\\', '/');
        string folderName = System.IO.Path.GetFileName(folderPath);
        if (!AssetDatabase.IsValidFolder(parentFolder))
        {
            EnsureAssetFolder(parentFolder);
        }

        AssetDatabase.CreateFolder(parentFolder, folderName);
    }

    private static ProfilePoint P(float radius, float height)
    {
        return new ProfilePoint(radius, height);
    }
}
