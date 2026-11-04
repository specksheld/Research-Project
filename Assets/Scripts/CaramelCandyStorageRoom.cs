using System;
using UnityEngine;

public static class CaramelCandyStorageRoom
{
    private const float DoorCenterZ = 1.2f;
    private const float DoorWidth = 1.15f;
    private const float WallHeight = 3.4f;
    private const float StorageCenterX = 9.4f;
    private const float StorageCenterZ = 1.2f;

    public static Vector3 Build(
        Transform labRoot,
        Material wallMaterial,
        Material trimMaterial,
        Material shelfMaterial)
    {
        if (labRoot == null)
        {
            throw new ArgumentNullException(nameof(labRoot));
        }

        Transform existingRoom = labRoot.Find("Caramel Candy Material Store");
        if (existingRoom != null)
        {
            if (existingRoom.Find("Preparation worktop") == null)
            {
                BuildPreparationBench(existingRoom, shelfMaterial, trimMaterial);
            }

            return SodiumBicarbonateShelfPosition;
        }

        Transform rightLowerWall = labRoot.Find("Right lower wall");
        Transform rightUpperWall = labRoot.Find("Right upper wall");
        if (rightLowerWall == null || rightUpperWall == null)
        {
            throw new InvalidOperationException(
                "The Science Lab side wall is missing; the material store cannot be connected.");
        }

        rightLowerWall.gameObject.SetActive(false);
        rightUpperWall.gameObject.SetActive(false);

        Transform storageRoom = new GameObject("Caramel Candy Material Store").transform;
        storageRoom.SetParent(labRoot, false);

        BuildConnectionWall(storageRoom, wallMaterial, trimMaterial);
        BuildRoomShell(storageRoom, wallMaterial, trimMaterial);
        BuildShelving(storageRoom, shelfMaterial, trimMaterial);
        BuildPreparationBench(storageRoom, shelfMaterial, trimMaterial);

        return SodiumBicarbonateShelfPosition;
    }

    private static void BuildPreparationBench(
        Transform parent,
        Material benchMaterial,
        Material trimMaterial)
    {
        const float centerX = 9.2f;
        const float centerZ = 2.5f;
        CreateBox(
            "Preparation worktop",
            parent,
            new Vector3(centerX, 0.88f, centerZ),
            new Vector3(3.8f, 0.16f, 1.8f),
            benchMaterial);

        for (int xSide = -1; xSide <= 1; xSide += 2)
        {
            for (int zSide = -1; zSide <= 1; zSide += 2)
            {
                CreateBox(
                    "Preparation bench leg",
                    parent,
                    new Vector3(centerX + xSide * 1.65f, 0.44f, centerZ + zSide * 0.72f),
                    new Vector3(0.12f, 0.88f, 0.12f),
                    trimMaterial);
            }
        }

        CreateBox(
            "Preparation bench lower shelf",
            parent,
            new Vector3(centerX, 0.27f, centerZ),
            new Vector3(3.55f, 0.08f, 1.55f),
            benchMaterial,
            false);
    }

    private static Vector3 SodiumBicarbonateShelfPosition =>
        new Vector3(11.9f, 1.21f, StorageCenterZ);

    private static void BuildConnectionWall(
        Transform parent,
        Material wallMaterial,
        Material trimMaterial)
    {
        const float sideWallX = 6f;
        const float halfWallLength = 4.5f;
        float doorStart = DoorCenterZ - DoorWidth * 0.5f;
        float doorEnd = DoorCenterZ + DoorWidth * 0.5f;

        CreateBox(
            "Storage passage wall front section",
            parent,
            new Vector3(sideWallX, WallHeight * 0.5f, (-halfWallLength + doorStart) * 0.5f),
            new Vector3(0.18f, WallHeight, doorStart + halfWallLength),
            wallMaterial);
        CreateBox(
            "Storage passage wall back section",
            parent,
            new Vector3(sideWallX, WallHeight * 0.5f, (doorEnd + halfWallLength) * 0.5f),
            new Vector3(0.18f, WallHeight, halfWallLength - doorEnd),
            wallMaterial);
        CreateBox(
            "Storage passage door header",
            parent,
            new Vector3(sideWallX, (WallHeight + 2.15f) * 0.5f, DoorCenterZ),
            new Vector3(0.18f, WallHeight - 2.15f, DoorWidth),
            wallMaterial);

        GameObject hinge = new GameObject("Storage room door");
        hinge.transform.SetParent(parent, false);
        hinge.transform.localPosition = new Vector3(sideWallX, 0f, doorStart);
        BoxCollider doorCollider = hinge.AddComponent<BoxCollider>();
        doorCollider.center = new Vector3(0f, 1.075f, DoorWidth * 0.5f);
        doorCollider.size = new Vector3(0.14f, 2.15f, DoorWidth);
        hinge.AddComponent<OperablePanel>().Configure(90f, 0.75f, true);

        CreateBox(
            "Storage room door leaf",
            hinge.transform,
            new Vector3(0f, 1.075f, DoorWidth * 0.5f),
            new Vector3(0.07f, 2.08f, DoorWidth - 0.06f),
            wallMaterial,
            false);
        CreateBox(
            "Storage room door frame front",
            parent,
            new Vector3(sideWallX, 1.075f, doorStart + 0.04f),
            new Vector3(0.24f, 2.15f, 0.08f),
            trimMaterial,
            false);
        CreateBox(
            "Storage room door frame back",
            parent,
            new Vector3(sideWallX, 1.075f, doorEnd - 0.04f),
            new Vector3(0.24f, 2.15f, 0.08f),
            trimMaterial,
            false);
    }

    private static void BuildRoomShell(
        Transform parent,
        Material wallMaterial,
        Material trimMaterial)
    {
        const float roomWidth = 6.6f;
        const float roomDepth = 6.8f;
        const float roomHeight = 3.4f;

        CreateBox(
            "Storage room tiled floor",
            parent,
            new Vector3(StorageCenterX, -0.06f, StorageCenterZ),
            new Vector3(roomWidth, 0.12f, roomDepth),
            trimMaterial);
        CreateBox(
            "Storage room outer wall",
            parent,
            new Vector3(StorageCenterX + roomWidth * 0.5f, roomHeight * 0.5f, StorageCenterZ),
            new Vector3(0.18f, roomHeight, roomDepth),
            wallMaterial);
        for (int side = -1; side <= 1; side += 2)
        {
            CreateBox(
                side < 0 ? "Storage room front wall" : "Storage room back wall",
                parent,
                new Vector3(StorageCenterX, roomHeight * 0.5f, StorageCenterZ + side * roomDepth * 0.5f),
                new Vector3(roomWidth, roomHeight, 0.18f),
                wallMaterial);
        }

        CreateBox(
            "Storage room ceiling",
            parent,
            new Vector3(StorageCenterX, roomHeight, StorageCenterZ),
            new Vector3(roomWidth, 0.12f, roomDepth),
            wallMaterial);
        CreateBox(
            "Storage room ceiling light",
            parent,
            new Vector3(StorageCenterX, roomHeight - 0.08f, StorageCenterZ),
            new Vector3(1.4f, 0.04f, 0.45f),
            ColorMaterial(new Color32(239, 238, 210, 255)),
            false);
    }

    private static void BuildShelving(Transform parent, Material shelfMaterial, Material labelMaterial)
    {
        const float shelfX = 11.95f;
        const float shelfDepth = 0.7f;
        const float shelfWidth = 2.4f;

        for (int level = 0; level < 3; level++)
        {
            float shelfY = 1f + level * 0.82f;
            CreateBox(
                "Material shelf " + (level + 1),
                parent,
                new Vector3(shelfX, shelfY, StorageCenterZ),
                new Vector3(shelfDepth, 0.08f, shelfWidth),
                shelfMaterial);
            for (int support = -1; support <= 1; support += 2)
            {
                CreateBox(
                    "Material shelf bracket",
                    parent,
                    new Vector3(shelfX + shelfDepth * 0.34f, shelfY - 0.18f, StorageCenterZ + support * 0.82f),
                    new Vector3(0.08f, 0.34f, 0.08f),
                    labelMaterial,
                    false);
            }
        }

        CreateBox(
            "Sodium bicarbonate shelf label",
            parent,
            new Vector3(12.54f, 1.52f, StorageCenterZ),
            new Vector3(0.035f, 0.3f, 1.3f),
            labelMaterial,
            false);
        CreateLabel(parent, "NaHCO3", new Vector3(12.5f, 1.52f, StorageCenterZ));
    }

    private static void CreateLabel(Transform parent, string text, Vector3 position)
    {
        GameObject labelObject = new GameObject(text + " label");
        labelObject.transform.SetParent(parent, false);
        labelObject.transform.localPosition = position;
        labelObject.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);

        TextMesh label = labelObject.AddComponent<TextMesh>();
        label.text = text;
        label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        label.fontSize = 48;
        label.characterSize = 0.08f;
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.color = Color.white;
    }

    private static GameObject CreateBox(
        string name,
        Transform parent,
        Vector3 position,
        Vector3 scale,
        Material material,
        bool keepCollider = true)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.localPosition = position;
        box.transform.localScale = scale;
        box.GetComponent<MeshRenderer>().sharedMaterial = material;
        if (!keepCollider)
        {
            UnityEngine.Object.Destroy(box.GetComponent<BoxCollider>());
        }

        return box;
    }

    private static Material ColorMaterial(Color color)
    {
        Shader shader = Shader.Find("Standard");
        if (shader == null)
        {
            throw new InvalidOperationException("The built-in Standard shader is unavailable.");
        }

        Material material = new Material(shader);
        material.color = color;
        return material;
    }
}
