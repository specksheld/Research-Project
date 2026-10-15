using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(TextMesh), typeof(MeshRenderer))]
public sealed class DepthTestedText : MonoBehaviour
{
    [SerializeField] private Shader depthTestedShader;

    private Material runtimeMaterial;

    public void Configure(Shader shader)
    {
        depthTestedShader = shader;
    }

    private void Awake()
    {
        TextMesh text = GetComponent<TextMesh>();
        MeshRenderer textRenderer = GetComponent<MeshRenderer>();
        Material fontMaterial = textRenderer.sharedMaterial;
        if (depthTestedShader == null)
        {
            depthTestedShader = Shader.Find("ResearchProject/DepthTestedText");
        }

        if (depthTestedShader == null || fontMaterial == null)
        {
            Debug.LogError("Could not initialize the depth-tested sign text material.", this);
            return;
        }

        runtimeMaterial = new Material(depthTestedShader);
        runtimeMaterial.mainTexture = fontMaterial.mainTexture;
        runtimeMaterial.color = text.color;
        textRenderer.material = runtimeMaterial;
    }

    private void OnDestroy()
    {
        if (runtimeMaterial != null)
        {
            Destroy(runtimeMaterial);
        }
    }
}