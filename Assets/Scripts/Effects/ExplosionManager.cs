using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public class ExplosionManager : MonoBehaviour
{
    public static ExplosionManager Instance { get; private set; }

    public static void Explode(GameObject source)
    {
        if (Instance != null && source != null)
            Instance.ExplodeObject(source);
    }

    private const int MaxPending = 3;
    private const float BlastDuration = 4.6f;      // > vida máxima dos destroços
    private const float TwoPi = Mathf.PI * 2f;
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
    private static readonly List<MeshRenderer> RendererBuffer = new List<MeshRenderer>(16);

    private sealed class Blast
    {
        public GameObject Root;
        public ParticleSystem Flash, Fire, Sparks, Chunks;
        public ParticleSystemRenderer ChunkRenderer;
        public Light Light;
        public readonly MaterialPropertyBlock Block = new MaterialPropertyBlock();

        public bool Active;
        public float StartTime;
        public Vector3 Center;
        public Vector3 Velocity;
        public float Radius;
        public float Scale;
        public bool CooledOff;

        public float LightStart = -999f;
        public float LightPeak;

        public int PendingCount;
        public int PendingNext;
        public readonly float[] PendingTime = new float[MaxPending];
        public readonly Vector3[] PendingOffset = new Vector3[MaxPending];
        public readonly float[] PendingSize = new float[MaxPending];
    }

    [Header("Referencias")]
    [Tooltip("URP Particles/Unlit aditivo (ExplosionGlow.mat).")]
    [SerializeField] private Material _glowMaterial;
    [Tooltip("URP Lit escuro com Emission ligada (ExplosionChunk.mat).")]
    [SerializeField] private Material _chunkMaterial;

    [Header("Pool")]
    [Tooltip("Explosões simultâneas. Se esgotar, a mais antiga é reaproveitada.")]
    [SerializeField, Range(1, 16)] private int _poolSize = 6;
    [Tooltip("Explosões a mais do que isto da câmara são ignoradas. 0 = sem limite.")]
    [SerializeField, Min(0f)] private float _maxDistance = 250f;

    [Header("Tamanho")]
    [Tooltip("Raio (m) de uma nave 'normal'. Naves maiores/menores escalam o efeito.")]
    [SerializeField, Min(0.1f)] private float _referenceRadius = 1.5f;

    [Header("Camadas")]
    [SerializeField, Range(0, 24)] private int _fireCount = 10;
    [SerializeField, Range(0, 60)] private int _sparkCount = 26;
    [SerializeField, Range(0, 16)] private int _chunkCount = 7;
    [SerializeField] private bool _secondaryBlasts = true;

    [Header("Luz")]
    [SerializeField] private bool _useLight = true;
    [SerializeField, Min(0f)] private float _lightIntensity = 6f;

    private Blast[] _blasts;
    private int _activeCount;
    private Material _runtimeGlow;
    private Material _runtimeChunk;
    private Texture2D _glowTexture;
    private Mesh[] _chunkMeshes;
    private bool _ready;

    // ------------------------------------------------------------------ ciclo de vida

    private void Awake()
    {
        if (_chunkMaterial == null || !ResolveGlowMaterial())
        {
            Debug.LogError($"{name}: faltam materiais (ExplosionGlow.mat / ExplosionChunk.mat).", this);
            enabled = false;
            return;
        }

        _glowTexture = BuildGlowTexture(64);
        _runtimeGlow.SetTexture("_BaseMap", _glowTexture);
        if (_runtimeGlow.HasProperty("_MainTex"))
            _runtimeGlow.SetTexture("_MainTex", _glowTexture);

        _runtimeChunk = new Material(_chunkMaterial) { name = _chunkMaterial.name + " (runtime)", hideFlags = HideFlags.HideAndDontSave };

        _chunkMeshes = new[]
        {
            SpaceDebrisField.BuildRockMesh(7, 0.22f),
            SpaceDebrisField.BuildRockMesh(19, 0.30f),
            SpaceDebrisField.BuildRockMesh(31, 0.26f)
        };

        _blasts = new Blast[_poolSize];
        for (int i = 0; i < _blasts.Length; i++)
            _blasts[i] = BuildBlast(i);

        _ready = true;
    }

    private void OnEnable()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning($"{name}: já existe um ExplosionManager na scene ({Instance.name}).", this);
            return;
        }

        Instance = this;
    }

    private void OnDisable()
    {
        if (Instance == this)
            Instance = null;

        if (_blasts == null)
            return;

        for (int i = 0; i < _blasts.Length; i++)
        {
            if (_blasts[i].Active)
                Release(_blasts[i]);
        }
    }

    private void OnDestroy()
    {
        if (_runtimeGlow != null) Destroy(_runtimeGlow);
        if (_runtimeChunk != null) Destroy(_runtimeChunk);
        if (_glowTexture != null) Destroy(_glowTexture);

        if (_chunkMeshes != null)
        {
            for (int i = 0; i < _chunkMeshes.Length; i++)
            {
                if (_chunkMeshes[i] != null)
                    Destroy(_chunkMeshes[i]);
            }
        }
    }

    // Garante um shader de partículas válido (se o GUID do .mat falhar, tenta pelo nome).
    private bool ResolveGlowMaterial()
    {
        if (_glowMaterial != null && _glowMaterial.shader != null && _glowMaterial.shader.isSupported
            && _glowMaterial.shader.name.Contains("Particles"))
        {
            _runtimeGlow = new Material(_glowMaterial) { name = _glowMaterial.name + " (runtime)", hideFlags = HideFlags.HideAndDontSave };
            return true;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null)
            return false;

        Debug.LogWarning($"{name}: ExplosionGlow.mat sem shader válido; a usar Shader.Find (pode falhar em builds).", this);

        _runtimeGlow = new Material(shader) { name = "ExplosionGlow (runtime)", hideFlags = HideFlags.HideAndDontSave };
        _runtimeGlow.SetFloat("_Surface", 1f);
        _runtimeGlow.SetFloat("_Blend", 2f);
        _runtimeGlow.SetFloat("_SrcBlend", 5f);
        _runtimeGlow.SetFloat("_DstBlend", 1f);
        _runtimeGlow.SetFloat("_ZWrite", 0f);
        _runtimeGlow.SetFloat("_Cull", 0f);
        _runtimeGlow.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        _runtimeGlow.renderQueue = (int)RenderQueue.Transparent;
        _runtimeGlow.SetOverrideTag("RenderType", "Transparent");
        return true;
    }

    // ------------------------------------------------------------------ API

    private void ExplodeObject(GameObject source)
    {
        Vector3 center = source.transform.position;
        float radius = _referenceRadius;

        source.GetComponentsInChildren(false, RendererBuffer);
        if (RendererBuffer.Count > 0)
        {
            Bounds bounds = RendererBuffer[0].bounds;
            for (int i = 1; i < RendererBuffer.Count; i++)
                bounds.Encapsulate(RendererBuffer[i].bounds);

            Vector3 e = bounds.extents;
            center = bounds.center;
            radius = Mathf.Max(e.x, Mathf.Max(e.y, e.z));
        }
        RendererBuffer.Clear();

        Rigidbody body = source.GetComponentInParent<Rigidbody>();
        Vector3 velocity = body != null && !body.isKinematic ? body.linearVelocity : Vector3.zero;

        Explode(center, velocity, radius);
    }

    // Explosão numa posição, com a inércia dada e um raio aproximado em metros.
    public void Explode(Vector3 position, Vector3 velocity, float radius)
    {
        if (!_ready)
            return;

        if (_maxDistance > 0f)
        {
            Camera cam = Camera.main;
            if (cam != null && (cam.transform.position - position).sqrMagnitude > _maxDistance * _maxDistance)
                return;
        }

        radius = Mathf.Max(0.2f, radius);
        float scale = Mathf.Clamp(radius / _referenceRadius, 0.4f, 3f);
        float speedScale = Mathf.Sqrt(scale);

        Blast b = Acquire();
        b.Active = true;
        b.StartTime = Time.time;
        b.Center = position;
        b.Velocity = velocity;
        b.Radius = radius;
        b.Scale = scale;
        b.CooledOff = false;
        _activeCount++;

        b.Root.SetActive(true);
        StartSystem(b.Flash);
        StartSystem(b.Fire);
        StartSystem(b.Sparks);
        StartSystem(b.Chunks);

        EmitFlash(b, position, velocity, radius);
        EmitFire(b, position, velocity, radius, _fireCount, 1f, speedScale);
        EmitSparks(b, position, velocity, radius, _sparkCount, speedScale);
        EmitChunks(b, position, velocity, radius, Mathf.RoundToInt(_chunkCount * Mathf.Clamp(scale, 0.6f, 1.6f)), speedScale);

        b.Block.SetColor(EmissionColorId, ChunkHeat(0f));
        b.ChunkRenderer.SetPropertyBlock(b.Block);

        // Rebentamentos secundários, escalonados nos primeiros ~0.5 s.
        b.PendingCount = 0;
        b.PendingNext = 0;
        if (_secondaryBlasts)
        {
            int n = Random.Range(1, MaxPending + 1);
            float t = 0f;
            for (int i = 0; i < n; i++)
            {
                t += Random.Range(0.08f, 0.22f);
                b.PendingTime[i] = t;
                b.PendingOffset[i] = Random.onUnitSphere * radius * 0.7f;
                b.PendingSize[i] = Random.Range(0.3f, 0.55f);
                b.PendingCount++;
            }
        }

        if (b.Light != null)
        {
            b.Light.range = Mathf.Max(8f, radius * 12f);
            KickLight(b, 1f);
        }
    }

    // ------------------------------------------------------------------ pool

    private Blast Acquire()
    {
        Blast oldest = _blasts[0];
        for (int i = 0; i < _blasts.Length; i++)
        {
            Blast b = _blasts[i];
            if (!b.Active)
                return b;

            if (b.StartTime < oldest.StartTime)
                oldest = b;
        }

        Release(oldest);   // pool cheio: reaproveita a mais antiga (já quase no fim)
        return oldest;
    }

    private void Release(Blast b)
    {
        if (!b.Active)
            return;

        b.Active = false;
        _activeCount--;
        b.Root.SetActive(false);   // desativar limpa as partículas e custa zero até ser reutilizado
    }

    private static void StartSystem(ParticleSystem ps)
    {
        ps.Clear(true);
        ps.Play(false);
    }

    private void Update()
    {
        if (_activeCount <= 0)
            return;

        float now = Time.time;

        for (int i = 0; i < _blasts.Length; i++)
        {
            Blast b = _blasts[i];
            if (!b.Active)
                continue;

            float t = now - b.StartTime;
            if (t >= BlastDuration)
            {
                Release(b);
                continue;
            }

            Vector3 pos = b.Center + b.Velocity * t;

            while (b.PendingNext < b.PendingCount && t >= b.PendingTime[b.PendingNext])
            {
                EmitSecondary(b, pos + b.PendingOffset[b.PendingNext], b.PendingSize[b.PendingNext]);
                b.PendingNext++;
            }

            UpdateLight(b, now, pos);
            UpdateCooling(b, t);
        }
    }

    // ------------------------------------------------------------------ luz e arrefecimento

    private void KickLight(Blast b, float strength)
    {
        b.LightStart = Time.time;
        b.LightPeak = _lightIntensity * strength * Mathf.Sqrt(b.Scale);
        b.Light.enabled = b.LightPeak > 0f;
    }

    private void UpdateLight(Blast b, float now, Vector3 pos)
    {
        if (b.Light == null || !b.Light.enabled)
            return;

        const float lightDuration = 0.4f;
        float k = 1f - Mathf.Clamp01((now - b.LightStart) / lightDuration);
        b.Light.transform.position = pos;
        b.Light.intensity = b.LightPeak * k * k;

        if (k <= 0f)
            b.Light.enabled = false;
    }

    // Brilho ao rubro dos destroços: forte no início, apaga-se em ~2 s.
    private static Color ChunkHeat(float t)
    {
        const float coolTime = 2f;
        float k = 1f - Mathf.Clamp01(t / coolTime);
        k *= k;
        return new Color(2.4f, 0.85f, 0.2f) * k;
    }

    private void UpdateCooling(Blast b, float t)
    {
        if (b.CooledOff)
            return;

        b.Block.SetColor(EmissionColorId, ChunkHeat(t));
        b.ChunkRenderer.SetPropertyBlock(b.Block);

        if (t >= 2f)
            b.CooledOff = true;
    }

    // ------------------------------------------------------------------ emissão

    private void EmitFlash(Blast b, Vector3 pos, Vector3 vel, float radius)
    {
        ParticleSystem.EmitParams p = new ParticleSystem.EmitParams
        {
            position = pos,
            velocity = vel,
            startColor = new Color32(255, 250, 235, 255),
            startSize = radius * 4.5f,
            startLifetime = 0.14f
        };
        b.Flash.Emit(p, 1);

        p.startColor = new Color32(255, 150, 60, 170);
        p.startSize = radius * 9f;
        p.startLifetime = 0.45f;
        b.Flash.Emit(p, 1);
    }

    private void EmitFire(Blast b, Vector3 pos, Vector3 vel, float radius, int count, float sizeMul, float speedScale)
    {
        ParticleSystem.EmitParams p = new ParticleSystem.EmitParams { startColor = new Color32(255, 255, 255, 255) };

        for (int i = 0; i < count; i++)
        {
            p.position = pos + Random.insideUnitSphere * (radius * 0.35f);
            p.velocity = vel + Random.onUnitSphere * (Random.Range(0.8f, 3.5f) * speedScale);
            p.startSize = radius * Random.Range(1.4f, 2.8f) * sizeMul;
            p.startLifetime = Random.Range(0.55f, 1.1f);
            b.Fire.Emit(p, 1);
        }
    }

    private void EmitSparks(Blast b, Vector3 pos, Vector3 vel, float radius, int count, float speedScale)
    {
        ParticleSystem.EmitParams p = new ParticleSystem.EmitParams();
        Color32 hot = new Color32(255, 240, 190, 255);
        Color32 warm = new Color32(255, 150, 50, 255);

        for (int i = 0; i < count; i++)
        {
            Vector3 dir = Random.onUnitSphere;
            p.position = pos + dir * (radius * 0.3f);
            p.velocity = vel + dir * (Random.Range(9f, 32f) * speedScale);
            p.startSize = Random.Range(0.08f, 0.18f) * speedScale;
            p.startLifetime = Random.Range(0.5f, 1.5f);
            p.startColor = Color32.Lerp(hot, warm, Random.value);
            b.Sparks.Emit(p, 1);
        }
    }

    private void EmitChunks(Blast b, Vector3 pos, Vector3 vel, float radius, int count, float speedScale)
    {
        ParticleSystem.EmitParams p = new ParticleSystem.EmitParams { startColor = new Color32(255, 255, 255, 255) };

        for (int i = 0; i < count; i++)
        {
            Vector3 dir = Random.onUnitSphere;
            p.position = pos + dir * (radius * 0.25f);
            p.velocity = vel + dir * (Random.Range(2.5f, 9f) * speedScale);
            p.startSize = radius * Random.Range(0.12f, 0.3f);
            p.startLifetime = Random.Range(2.5f, 4.2f);
            b.Chunks.Emit(p, 1);
        }
    }

    private void EmitSecondary(Blast b, Vector3 pos, float size)
    {
        float radius = b.Radius * size;
        float speedScale = Mathf.Sqrt(b.Scale) * 0.7f;

        ParticleSystem.EmitParams p = new ParticleSystem.EmitParams
        {
            position = pos,
            velocity = b.Velocity,
            startColor = new Color32(255, 235, 200, 255),
            startSize = radius * 5f,
            startLifetime = 0.12f
        };
        b.Flash.Emit(p, 1);

        EmitFire(b, pos, b.Velocity, radius, Mathf.Max(3, _fireCount / 2), 1f, speedScale);
        EmitSparks(b, pos, b.Velocity, radius, Mathf.Max(4, _sparkCount / 3), speedScale);

        if (b.Light != null)
            KickLight(b, 0.6f);
    }

    // ------------------------------------------------------------------ construção do pool

    private Blast BuildBlast(int index)
    {
        Blast b = new Blast();

        b.Root = new GameObject("Blast_" + index);
        b.Root.SetActive(false);                       // inativo: nada corre enquanto configuramos
        b.Root.transform.SetParent(transform, false);

        b.Flash = CreateSystem(b.Root.transform, "Flash", _runtimeGlow, 12, out _);
        b.Fire = CreateSystem(b.Root.transform, "Fire", _runtimeGlow, _fireCount * 2 + 16, out _);
        b.Sparks = CreateSystem(b.Root.transform, "Sparks", _runtimeGlow, _sparkCount * 3 + 16, out ParticleSystemRenderer sparkRenderer);
        b.Chunks = CreateSystem(b.Root.transform, "Chunks", _runtimeChunk, _chunkCount * 2 + 8, out ParticleSystemRenderer chunkRenderer);
        b.ChunkRenderer = chunkRenderer;

        // Flash: cresce depressa e apaga.
        ConfigureColor(b.Flash, Fade(Color.white, 1f, 1f, 0.35f));
        ConfigureSize(b.Flash, new AnimationCurve(
            new Keyframe(0f, 0.35f), new Keyframe(0.15f, 1f), new Keyframe(1f, 0.7f)));

        // Bola de fogo: branco quente > laranja > vermelho > apagado (sem fumo no vácuo).
        ParticleSystem.MainModule fireMain = b.Fire.main;
        fireMain.startRotation = new ParticleSystem.MinMaxCurve(0f, TwoPi);
        ConfigureColor(b.Fire, FireGradient());
        ConfigureSize(b.Fire, new AnimationCurve(
            new Keyframe(0f, 0.45f), new Keyframe(0.35f, 1f), new Keyframe(1f, 1.3f)));

        // Faíscas: riscos retos que se afinam.
        sparkRenderer.renderMode = ParticleSystemRenderMode.Stretch;
        sparkRenderer.lengthScale = 1.5f;
        sparkRenderer.velocityScale = 0.05f;
        sparkRenderer.cameraVelocityScale = 0f;
        ConfigureColor(b.Sparks, SparkGradient());
        ConfigureSize(b.Sparks, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.25f)));

        // Destroços: pedras facetadas a rodar, encolhem no fim.
        chunkRenderer.renderMode = ParticleSystemRenderMode.Mesh;
        chunkRenderer.SetMeshes(_chunkMeshes, _chunkMeshes.Length);
        chunkRenderer.enableGPUInstancing = false;
        ParticleSystem.MainModule chunkMain = b.Chunks.main;
        chunkMain.startRotation3D = true;
        chunkMain.startRotationX = new ParticleSystem.MinMaxCurve(0f, TwoPi);
        chunkMain.startRotationY = new ParticleSystem.MinMaxCurve(0f, TwoPi);
        chunkMain.startRotationZ = new ParticleSystem.MinMaxCurve(0f, TwoPi);
        ParticleSystem.RotationOverLifetimeModule spin = b.Chunks.rotationOverLifetime;
        spin.enabled = true;
        spin.separateAxes = true;
        spin.x = new ParticleSystem.MinMaxCurve(-5f, 5f);   // radianos/s: ~±290°/s
        spin.y = new ParticleSystem.MinMaxCurve(-5f, 5f);
        spin.z = new ParticleSystem.MinMaxCurve(-5f, 5f);
        ConfigureSize(b.Chunks, new AnimationCurve(
            new Keyframe(0f, 1f), new Keyframe(0.85f, 1f), new Keyframe(1f, 0f)));

        if (_useLight)
        {
            GameObject lightGo = new GameObject("Light");
            lightGo.transform.SetParent(b.Root.transform, false);
            b.Light = lightGo.AddComponent<Light>();
            b.Light.type = LightType.Point;
            b.Light.color = new Color(1f, 0.62f, 0.28f);
            b.Light.shadows = LightShadows.None;
            b.Light.intensity = 0f;
            b.Light.enabled = false;
        }

        return b;
    }

    // Sistema "só de desenho": sem emissão própria, sem shape, em espaço do mundo.
    // O GameObject nasce filho de um pai inativo, por isso não arranca sozinho.
    private static ParticleSystem CreateSystem(
        Transform parent, string systemName, Material material, int maxParticles, out ParticleSystemRenderer renderer)
    {
        GameObject go = new GameObject(systemName);
        go.transform.SetParent(parent, false);

        ParticleSystem ps = go.AddComponent<ParticleSystem>();

        ParticleSystem.MainModule main = ps.main;
        main.playOnAwake = false;
        main.loop = true;                    // fica "a tocar" para aceitar Emit() sem reiniciar
        main.duration = 5f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Local;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        main.stopAction = ParticleSystemStopAction.None;
        main.gravityModifier = 0f;
        main.maxParticles = maxParticles;
        main.startLifetime = 1f;
        main.startSpeed = 0f;
        main.startSize = 1f;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.enabled = false;

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = false;

        renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;

        return ps;
    }

    private static void ConfigureColor(ParticleSystem ps, Gradient gradient)
    {
        ParticleSystem.ColorOverLifetimeModule module = ps.colorOverLifetime;
        module.enabled = true;
        module.color = new ParticleSystem.MinMaxGradient(gradient);
    }

    private static void ConfigureSize(ParticleSystem ps, AnimationCurve curve)
    {
        ParticleSystem.SizeOverLifetimeModule module = ps.sizeOverLifetime;
        module.enabled = true;
        module.size = new ParticleSystem.MinMaxCurve(1f, curve);
    }

    private static Gradient Fade(Color color, float startAlpha, float midAlpha, float midTime)
    {
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
            new[]
            {
                new GradientAlphaKey(startAlpha, 0f),
                new GradientAlphaKey(midAlpha, midTime),
                new GradientAlphaKey(0f, 1f)
            });
        return g;
    }

    private static Gradient FireGradient()
    {
        Gradient g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1f, 0.95f, 0.8f), 0f),
                new GradientColorKey(new Color(1f, 0.55f, 0.15f), 0.25f),
                new GradientColorKey(new Color(0.7f, 0.12f, 0.03f), 0.6f),
                new GradientColorKey(new Color(0.15f, 0.02f, 0.01f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0.9f, 0f),
                new GradientAlphaKey(0.85f, 0.25f),
                new GradientAlphaKey(0.4f, 0.65f),
                new GradientAlphaKey(0f, 1f)
            });
        return g;
    }

    private static Gradient SparkGradient()
    {
        Gradient g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1f, 0.95f, 0.75f), 0f),
                new GradientColorKey(new Color(1f, 0.6f, 0.15f), 0.4f),
                new GradientColorKey(new Color(0.8f, 0.15f, 0.03f), 0.85f)
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(1f, 0.6f),
                new GradientAlphaKey(0f, 1f)
            });
        return g;
    }

    // Círculo suave (núcleo brilhante, cauda macia) gerado por código: sem texturas a importar.
    private static Texture2D BuildGlowTexture(int size)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
        {
            name = "ExplosionGlow",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.HideAndDontSave
        };

        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f) / size * 2f - 1f;
                float ny = (y + 0.5f) / size * 2f - 1f;
                float d = Mathf.Sqrt(nx * nx + ny * ny);
                float a = Mathf.Pow(Mathf.Clamp01(1f - d), 2.2f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }
}
