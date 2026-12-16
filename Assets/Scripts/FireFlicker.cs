using UnityEngine;

[System.Serializable]
public sealed class FireFlickerSettings
{
    [Tooltip("ライトの基準となる明るさです。")]
    [Min(0f)] public float baseIntensity = 2f;
    [Tooltip("基準の明るさに掛ける最小倍率です。")]
    [Min(0f)] public float minimumIntensityMultiplier = 0.75f;
    [Tooltip("基準の明るさに掛ける最大倍率です。")]
    [Min(0f)] public float maximumIntensityMultiplier = 1.25f;
    [Tooltip("ノイズの変化速度です。")]
    [Min(0f)] public float flickerSpeed = 2f;
    [Tooltip("色温度を使用するかどうかです。無効時は基準色を使います。")]
    public bool useColorTemperature;
    [Tooltip("暖色光の基準色温度です。")]
    [Range(1000f, 20000f)] public float baseColorTemperature = 1900f;
    [Tooltip("色温度の揺らぎ幅です。")]
    [Min(0f)] public float colorTemperatureVariation = 140f;
    [Tooltip("色温度を使わない場合の炎の基準色です。")]
    public Color baseColor = new Color(1f, 0.12f, 0.05f);
    [Tooltip("基準位置からのローカル座標ごとの最大移動量です。")]
    public Vector3 movementRange = new Vector3(0.06f, 0.08f, 0.06f);
}

[DisallowMultipleComponent]
[RequireComponent(typeof(Light))]
public sealed class FireFlicker : MonoBehaviour
{
    [SerializeField] private FireFlickerSettings settings = new FireFlickerSettings();

    private Light fireLight;
    private Vector3 initialLocalPosition;
    private float noiseOffset;

    private void Awake()
    {
        fireLight = GetComponent<Light>();
        initialLocalPosition = transform.localPosition;
        ClampSettings();
    }

    private void Start()
    {
        noiseOffset = Random.Range(0f, 1000f);
    }

    private void Update()
    {
        float noiseTime = Time.time * settings.flickerSpeed;
        float intensityNoise = Mathf.PerlinNoise(noiseOffset, noiseTime);
        fireLight.intensity = settings.baseIntensity
            * Mathf.Lerp(
                settings.minimumIntensityMultiplier,
                settings.maximumIntensityMultiplier,
                intensityNoise);

        fireLight.useColorTemperature = settings.useColorTemperature;
        if (settings.useColorTemperature)
        {
            float temperatureNoise = Mathf.PerlinNoise(noiseOffset + 71.3f, noiseTime);
            fireLight.colorTemperature = Mathf.Clamp(
                settings.baseColorTemperature
                    + (temperatureNoise * 2f - 1f) * settings.colorTemperatureVariation,
                1000f,
                20000f);
        }
        else
        {
            float colorNoise = Mathf.PerlinNoise(noiseOffset + 83.9f, noiseTime);
            Color flickerColor = Color.Lerp(
                settings.baseColor * 0.78f,
                settings.baseColor,
                colorNoise);
            fireLight.color = flickerColor;
        }

        Vector3 movement = settings.movementRange;
        transform.localPosition = initialLocalPosition + new Vector3(
            (Mathf.PerlinNoise(noiseOffset + 17.1f, noiseTime) * 2f - 1f) * movement.x,
            (Mathf.PerlinNoise(noiseOffset + 31.7f, noiseTime) * 2f - 1f) * movement.y,
            (Mathf.PerlinNoise(noiseOffset + 53.9f, noiseTime) * 2f - 1f) * movement.z);
    }

    public void Configure(FireFlickerSettings flickerSettings)
    {
        if (flickerSettings == null)
        {
            Debug.LogError("Fire flicker settings cannot be null.", this);
            return;
        }

        settings = flickerSettings;
        ClampSettings();
    }

    private void OnValidate()
    {
        ClampSettings();
    }

    private void ClampSettings()
    {
        if (settings == null)
        {
            settings = new FireFlickerSettings();
        }

        settings.baseIntensity = Mathf.Max(settings.baseIntensity, 0f);
        settings.minimumIntensityMultiplier =
            Mathf.Max(settings.minimumIntensityMultiplier, 0f);
        settings.maximumIntensityMultiplier =
            Mathf.Max(settings.maximumIntensityMultiplier, settings.minimumIntensityMultiplier);
        settings.flickerSpeed = Mathf.Max(settings.flickerSpeed, 0f);
        settings.baseColorTemperature =
            Mathf.Clamp(settings.baseColorTemperature, 1000f, 20000f);
        settings.colorTemperatureVariation = Mathf.Max(settings.colorTemperatureVariation, 0f);
        settings.baseColor = new Color(
            Mathf.Clamp01(settings.baseColor.r),
            Mathf.Clamp01(settings.baseColor.g),
            Mathf.Clamp01(settings.baseColor.b),
            Mathf.Clamp01(settings.baseColor.a));
        settings.movementRange = new Vector3(
            Mathf.Max(settings.movementRange.x, 0f),
            Mathf.Max(settings.movementRange.y, 0f),
            Mathf.Max(settings.movementRange.z, 0f));
    }
}
