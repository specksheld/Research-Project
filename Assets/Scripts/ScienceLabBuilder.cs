using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class ScienceLabBuilder : MonoBehaviour
{
    [SerializeField] private GameObject chairModel;

    private readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();

    private void Start()
    {
        if (chairModel == null)
        {
            throw new InvalidOperationException("Assign the chair FBX to ScienceLabBuilder.chairModel.");
        }

        BuildRoom();
        PositionCamera();
    }

    private void BuildRoom()
    {
        Transform room = new GameObject("Japanese Science Lab").transform;
        room.position = Vector3.zero;

        Material floor = CreateMaterial("Floor tile", new Color(0.72f, 0.75f, 0.72f));
        Material wall = CreateMaterial("Warm white walls", new Color(0.84f, 0.85f, 0.8f));
        Material trim = CreateMaterial("Wall trim", new Color(0.43f, 0.48f, 0.43f));
        Material wood = CreateMaterial("Lab bench laminate", new Color(0.57f, 0.39f, 0.24f));
        Material metal = CreateMaterial("Bench metal", new Color(0.35f, 0.39f, 0.4f), 0.55f);
        Material basin = CreateMaterial("Sink enamel", new Color(0.78f, 0.83f, 0.82f), 0.2f);
        Material dark = CreateMaterial("Sink interior", new Color(0.23f, 0.28f, 0.28f), 0.1f);
        Material glass = CreateMaterial("Window glass", new Color(0.47f, 0.73f, 0.79f), 0.25f);
        Material board = CreateMaterial("Green chalkboard", new Color(0.09f, 0.24f, 0.2f));
        Material chalk = CreateMaterial("Chalk", new Color(0.91f, 0.9f, 0.79f));
        Material cabinet = CreateMaterial("Storage cabinet", new Color(0.68f, 0.7f, 0.66f));
        Material burner = CreateMaterial("Bunsen burner", new Color(0.24f, 0.28f, 0.3f), 0.4f);
        Material bottle = CreateMaterial("Glassware", new Color(0.53f, 0.76f, 0.67f), 0.15f);
        Material chair = CreateMaterial("School chair", new Color(0.2f, 0.34f, 0.3f), 0.15f);
        Material corridorFloor = CreateMaterial("Corridor tile", new Color(0.62f, 0.66f, 0.65f));
        Material corridorGrout = CreateMaterial("Corridor tile grout", new Color(0.52f, 0.56f, 0.55f));
        Material corridorWall = CreateMaterial("Corridor walls", new Color(0.88f, 0.89f, 0.84f));
        Material corridorTrim = CreateMaterial("School green wall trim", new Color(0.35f, 0.46f, 0.4f));
        Material noticeBoard = CreateMaterial("Hallway notice board", new Color(0.42f, 0.31f, 0.22f));
        Material noticePaper = CreateMaterial("Notice paper", new Color(0.91f, 0.88f, 0.75f));
        Material classroomDoor = CreateMaterial("Classroom door", new Color(0.48f, 0.54f, 0.49f));
        Material lightPanel = CreateMaterial("Fluorescent light panel", new Color(0.95f, 0.95f, 0.84f), 0.1f);

        CreateCube(room, "Tiled floor", new Vector3(0f, -0.12f, 0f), new Vector3(14f, 0.24f, 12f), floor);
        CreateCube(room, "Left wall", new Vector3(-7f, 1.6f, 0f), new Vector3(0.2f, 3.2f, 12f), wall);
        CreateCube(room, "Right wall", new Vector3(7f, 1.6f, 0f), new Vector3(0.2f, 3.2f, 12f), wall);
        CreateCube(room, "Back wall", new Vector3(0f, 1.6f, 6f), new Vector3(14f, 3.2f, 0.2f), wall);
        CreateCube(room, "Back wall baseboard", new Vector3(0f, 0.16f, 5.87f), new Vector3(13.8f, 0.32f, 0.08f), trim);

        CreateSchoolCorridor(room, corridorFloor, corridorGrout, corridorWall, corridorTrim, noticeBoard, noticePaper, classroomDoor, glass, metal, lightPanel);
        CreateWindows(room, glass, trim);
        CreateBlackboard(room, board, chalk, trim);
        CreateCabinets(room, cabinet, metal);
        CreateTeacherBench(room, wood, metal);
        CreateSideSinks(room, basin, dark, metal);

        float[] deskX = { -4f, 0f, 4f };
        float[] deskZ = { -1.45f, 1.55f };
        foreach (float z in deskZ)
        {
            foreach (float x in deskX)
            {
                CreateLabBench(room, x, z, wood, metal, basin, dark, burner, bottle);
                CreateChair(room, chair, x - 0.68f, z - 1.18f);
                CreateChair(room, chair, x + 0.68f, z - 1.18f);
            }
        }
    }

    private void CreateSchoolCorridor(Transform room, Material floor, Material grout, Material wall, Material trim, Material board, Material paper, Material door, Material glass, Material metal, Material light)
    {
        CreateCube(room, "School hallway floor", new Vector3(0f, -0.12f, -10.5f), new Vector3(14f, 0.24f, 9f), floor);
        for (int i = -3; i <= 3; i++)
        {
            CreateCube(room, "Hallway floor grout", new Vector3(i * 2f, 0.005f, -10.5f), new Vector3(0.018f, 0.01f, 9f), grout);
        }
        for (int i = 0; i < 6; i++)
        {
            CreateCube(room, "Hallway floor grout", new Vector3(0f, 0.005f, -14.25f + i * 1.5f), new Vector3(14f, 0.01f, 0.018f), grout);
        }
        CreateCube(room, "Left hallway wall", new Vector3(-7f, 1.6f, -10.5f), new Vector3(0.2f, 3.2f, 9f), wall);
        CreateCube(room, "Right hallway wall", new Vector3(7f, 1.6f, -10.5f), new Vector3(0.2f, 3.2f, 9f), wall);
        CreateCube(room, "Left hallway green dado rail", new Vector3(-6.86f, 0.58f, -10.5f), new Vector3(0.08f, 0.92f, 9f), trim);
        CreateCube(room, "Right hallway green dado rail", new Vector3(6.86f, 0.58f, -10.5f), new Vector3(0.08f, 0.92f, 9f), trim);
        CreateCube(room, "Science room sign", new Vector3(0f, 2.86f, -5.88f), new Vector3(3.2f, 0.42f, 0.12f), board);

        CreateCube(room, "Hallway notice board frame", new Vector3(-6.84f, 2.05f, -9.7f), new Vector3(0.12f, 1.35f, 2.6f), trim);
        CreateCube(room, "Hallway notice board", new Vector3(-6.76f, 2.05f, -9.7f), new Vector3(0.05f, 1.18f, 2.42f), board);
        for (int i = 0; i < 3; i++)
        {
            float z = -10.45f + i * 0.75f;
            CreateCube(room, "Hallway notice", new Vector3(-6.72f, 2.08f, z), new Vector3(0.025f, 0.78f, 0.56f), paper);
            CreateCube(room, "Notice heading", new Vector3(-6.7f, 2.31f, z), new Vector3(0.02f, 0.045f, 0.32f), trim);
        }

        CreateCube(room, "Adjacent classroom door frame", new Vector3(6.83f, 1.45f, -10.6f), new Vector3(0.12f, 2.9f, 1.85f), trim);
        CreateCube(room, "Adjacent classroom door", new Vector3(6.74f, 1.38f, -10.6f), new Vector3(0.06f, 2.55f, 1.5f), door);
        CreateCube(room, "Classroom door window", new Vector3(6.69f, 2.02f, -10.6f), new Vector3(0.035f, 0.62f, 1.1f), glass);
        CreateCube(room, "Classroom door handle", new Vector3(6.64f, 1.25f, -10.05f), new Vector3(0.04f, 0.16f, 0.06f), metal);

        for (int i = 0; i < 2; i++)
        {
            float z = -8f - i * 4f;
            CreateCube(room, "Hallway fluorescent light", new Vector3(0f, 3.12f, z), new Vector3(2.2f, 0.08f, 0.72f), light);
        }
    }

    private void CreateWindows(Transform room, Material glass, Material frame)
    {
        for (int i = 0; i < 3; i++)
        {
            float z = -3.6f + i * 3.2f;
            CreateCube(room, "Left classroom window", new Vector3(-6.86f, 2.15f, z), new Vector3(0.035f, 1.35f, 2.3f), glass);
            CreateCube(room, "Right classroom window", new Vector3(6.86f, 2.15f, z), new Vector3(0.035f, 1.35f, 2.3f), glass);
            CreateCube(room, "Left window sill", new Vector3(-6.79f, 1.44f, z), new Vector3(0.22f, 0.08f, 2.4f), frame);
            CreateCube(room, "Right window sill", new Vector3(6.79f, 1.44f, z), new Vector3(0.22f, 0.08f, 2.4f), frame);
            CreateCube(room, "Left window divider", new Vector3(-6.82f, 2.15f, z), new Vector3(0.08f, 1.4f, 0.06f), frame);
            CreateCube(room, "Right window divider", new Vector3(6.82f, 2.15f, z), new Vector3(0.08f, 1.4f, 0.06f), frame);
        }
    }

    private void CreateBlackboard(Transform room, Material board, Material chalk, Material frame)
    {
        CreateCube(room, "Chalkboard frame", new Vector3(0f, 2.05f, 5.84f), new Vector3(5.4f, 1.5f, 0.12f), frame);
        CreateCube(room, "Chalkboard", new Vector3(0f, 2.08f, 5.75f), new Vector3(5.15f, 1.27f, 0.05f), board);
        CreateCube(room, "Chalk tray", new Vector3(0f, 1.38f, 5.67f), new Vector3(5.2f, 0.07f, 0.18f), frame);
        CreateCube(room, "Chalk writing", new Vector3(-0.35f, 2.3f, 5.71f), new Vector3(1.45f, 0.025f, 0.015f), chalk);
        CreateCube(room, "Chalk writing", new Vector3(-0.35f, 2.08f, 5.71f), new Vector3(1.05f, 0.025f, 0.015f), chalk);
    }

    private void CreateCabinets(Transform room, Material body, Material metal)
    {
        for (int i = 0; i < 4; i++)
        {
            float x = -4.5f + i * 1.25f;
            CreateCube(room, "Science equipment cabinet", new Vector3(x, 1.05f, 5.25f), new Vector3(1.12f, 1.8f, 0.48f), body);
            CreateCube(room, "Cabinet door seam", new Vector3(x, 1.05f, 4.995f), new Vector3(0.025f, 1.72f, 0.02f), metal);
        }
    }

    private void CreateTeacherBench(Transform room, Material wood, Material metal)
    {
        CreateCube(room, "Teacher demonstration bench", new Vector3(0f, 0.92f, 4.1f), new Vector3(3.2f, 0.14f, 0.85f), wood);
        for (int x = -1; x <= 1; x += 2)
        {
            for (int z = -1; z <= 1; z += 2)
            {
                CreateCube(room, "Demonstration bench leg", new Vector3(x * 1.38f, 0.44f, 4.1f + z * 0.31f), new Vector3(0.09f, 0.88f, 0.09f), metal);
            }
        }
    }

    private void CreateSideSinks(Transform room, Material enamel, Material interior, Material metal)
    {
        for (int i = 0; i < 2; i++)
        {
            float z = -2f + i * 3.5f;
            float x = 6.55f;
            CreateCube(room, "Wall-mounted sink", new Vector3(x, 0.88f, z), new Vector3(0.6f, 0.14f, 1.15f), enamel);
            CreateCube(room, "Sink basin", new Vector3(x, 0.96f, z), new Vector3(0.38f, 0.035f, 0.78f), interior);
            CreateCylinder(room, "Sink tap", new Vector3(x - 0.16f, 1.12f, z), new Vector3(0.045f, 0.22f, 0.045f), metal, Vector3.zero);
            CreateCylinder(room, "Tap spout", new Vector3(x, 1.21f, z), new Vector3(0.035f, 0.035f, 0.16f), metal, new Vector3(0f, 0f, 90f));
        }
    }

    private void CreateLabBench(Transform room, float x, float z, Material wood, Material metal, Material enamel, Material interior, Material burner, Material glassware)
    {
        CreateCube(room, "Student lab bench top", new Vector3(x, 0.92f, z), new Vector3(2.8f, 0.14f, 1.25f), wood);
        for (int sideX = -1; sideX <= 1; sideX += 2)
        {
            for (int sideZ = -1; sideZ <= 1; sideZ += 2)
            {
                CreateCube(room, "Student bench leg", new Vector3(x + sideX * 1.23f, 0.44f, z + sideZ * 0.48f), new Vector3(0.08f, 0.88f, 0.08f), metal);
            }
        }
        CreateCube(room, "Bench under-shelf", new Vector3(x, 0.36f, z), new Vector3(2.52f, 0.08f, 0.94f), metal);

        float sinkX = x + 0.82f;
        float sinkZ = z + 0.24f;
        CreateCube(room, "Bench sink rim", new Vector3(sinkX, 1.015f, sinkZ), new Vector3(0.65f, 0.07f, 0.56f), enamel);
        CreateCube(room, "Bench sink basin", new Vector3(sinkX, 1.055f, sinkZ), new Vector3(0.49f, 0.025f, 0.4f), interior);
        CreateCylinder(room, "Bench water tap", new Vector3(sinkX, 1.16f, sinkZ + 0.34f), new Vector3(0.035f, 0.22f, 0.035f), metal, Vector3.zero);
        CreateCylinder(room, "Bench tap spout", new Vector3(sinkX, 1.26f, sinkZ + 0.24f), new Vector3(0.03f, 0.03f, 0.12f), metal, new Vector3(0f, 0f, 90f));

        float burnerX = x - 0.63f;
        float burnerZ = z + 0.18f;
        CreateCylinder(room, "Bunsen burner base", new Vector3(burnerX, 1.02f, burnerZ), new Vector3(0.19f, 0.045f, 0.19f), burner, Vector3.zero);
        CreateCylinder(room, "Bunsen burner barrel", new Vector3(burnerX, 1.16f, burnerZ), new Vector3(0.055f, 0.25f, 0.055f), burner, Vector3.zero);
        GameObject flame = new GameObject("Bunsen burner flame");
        flame.transform.SetParent(room, false);
        flame.transform.position = new Vector3(burnerX, 1.41f, burnerZ);
        flame.AddComponent<FlameParticleEffect>()
            .ConfigureShader(Shader.Find("Particles/Standard Unlit"));
        CreateCylinder(room, "Laboratory beaker", new Vector3(x - 1.05f, 1.13f, z + 0.25f), new Vector3(0.12f, 0.2f, 0.12f), glassware, Vector3.zero);
    }

    private void CreateChair(Transform room, Material chairMaterial, float x, float z)
    {
        GameObject chair = Instantiate(chairModel, room);
        chair.name = "Student chair";
        chair.transform.rotation = Quaternion.identity;
        chair.transform.position = Vector3.zero;
        chair.transform.localScale = Vector3.one;

        Renderer[] renderers = chair.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            throw new InvalidOperationException("The chair FBX has no renderers.");
        }

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }
        if (bounds.size.y <= 0f)
        {
            throw new InvalidOperationException("The chair FBX has no measurable height.");
        }

        chair.transform.localScale = Vector3.one * (0.92f / bounds.size.y);
        bounds = CalculateBounds(renderers);
        Vector3 target = new Vector3(x, 0.46f, z);
        chair.transform.position += target - bounds.center;

        MaterialPropertyBlock block = new MaterialPropertyBlock();
        block.SetColor("_Color", chairMaterial.color);
        block.SetColor("_BaseColor", chairMaterial.color);
        foreach (Renderer renderer in renderers)
        {
            renderer.SetPropertyBlock(block);
        }
    }

    private void PositionCamera()
    {
        transform.position = new Vector3(0f, 6.5f, -14.5f);
        transform.rotation = Quaternion.LookRotation(new Vector3(0f, 1.2f, 0.2f) - transform.position);
    }

    private Material CreateMaterial(string name, Color color, float metallic = 0f)
    {
        if (materials.TryGetValue(name, out Material material))
        {
            return material;
        }

        Shader shader = Shader.Find("Standard");
        if (shader == null)
        {
            shader = Shader.Find("Universal Render Pipeline/Lit");
        }
        if (shader == null)
        {
            throw new InvalidOperationException("No supported Unity material shader was found.");
        }

        material = new Material(shader)
        {
            name = name,
            color = color
        };
        if (material.HasProperty("_Metallic"))
        {
            material.SetFloat("_Metallic", metallic);
        }
        materials.Add(name, material);
        return material;
    }

    private static Bounds CalculateBounds(Renderer[] renderers)
    {
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }
        return bounds;
    }

    private static GameObject CreateCube(Transform parent, string name, Vector3 position, Vector3 size, Material material)
    {
        GameObject item = GameObject.CreatePrimitive(PrimitiveType.Cube);
        item.name = name;
        item.transform.SetParent(parent, false);
        item.transform.position = position;
        item.transform.localScale = size;
        item.GetComponent<Renderer>().sharedMaterial = material;
        Destroy(item.GetComponent<Collider>());
        return item;
    }

    private static GameObject CreateCylinder(Transform parent, string name, Vector3 position, Vector3 size, Material material, Vector3 rotation)
    {
        GameObject item = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        item.name = name;
        item.transform.SetParent(parent, false);
        item.transform.position = position;
        item.transform.eulerAngles = rotation;
        item.transform.localScale = size;
        item.GetComponent<Renderer>().sharedMaterial = material;
        Destroy(item.GetComponent<Collider>());
        return item;
    }
}
