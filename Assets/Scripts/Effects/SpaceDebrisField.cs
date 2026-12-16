using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Detritos espaciais subtis que passam ao lado da nave quando esta se move.
///
/// Põe este script num Transform vazio da scene (NÃO na nave). Encontra a nave sozinho
/// (SpaceshipController) ou podes arrastá-la para o campo Target.
///
/// Como funciona (eficiência):
///  - Os detritos ficam parados no mundo; é a nave que passa por eles, por isso a velocidade
///    aparente vem naturalmente da velocidade real da nave (incluindo boost).
///  - Pool fixo (struct[]) pré-alocado: sem GameObjects, sem Instantiate/Destroy, sem GC por frame.
///  - Desenho com GPU instancing (Graphics.RenderMeshInstanced): 1 draw call por variante de mesh.
///  - Nascem por distância percorrida (não por tempo), logo a densidade no espaço é constante
///    a qualquer velocidade; parada = não nascem novos.
///  - Aparecem/desaparecem por escala (fade) à distância, junto da nave e junto da câmara,
///    por isso nunca há "pop" nem detritos a atravessar o ecrã por cima da câmara.
/// </summary>
[DisallowMultipleComponent]
public class SpaceDebrisField : MonoBehaviour
{
    private const int MaxSpawnsPerFrame = 6;
    private const float MaxDeltaTime = 0.1f;
    private const float FadeOutSeconds = 3f;
    private const float TargetSearchInterval = 0.5f;

    private struct Debris
    {
        public Vector3 Position;
        public Quaternion Rotation;
        public Vector3 Drift;
        public Vector3 SpinAxis;
        public float SpinSpeed;
        public Vector3 Scale;
        public float Age;
        public int Mesh;
    }

    [Header("Referencias")]
    [Tooltip("A nave. Vazio = procura automaticamente o SpaceshipController.")]
    [SerializeField] private Transform _target;
    [Tooltip("Material URP/Lit com GPU Instancing (SpaceDebris.mat).")]
    [SerializeField] private Material _material;
    [Tooltip("Opcional. Vazio = gera 4 pedras low-poly por código.")]
    [SerializeField] private Mesh[] _meshes;

    [Header("Quantidade")]
    [Tooltip("Limite máximo de detritos vivos (tamanho do pool).")]
    [SerializeField, Range(1, 512)] private int _maxCount = 48;
    [Tooltip("Detritos gerados por metro percorrido. Baixo = subtil.")]
    [SerializeField, Min(0f)] private float _densityPerMeter = 0.25f;
    [Tooltip("Abaixo desta velocidade (m/s) não nascem novos detritos.")]
    [SerializeField, Min(0.01f)] private float _minSpeed = 1f;

    [Header("Zona")]
    [Tooltip("Raio mínimo ao eixo de movimento: mantém o corredor da nave livre.")]
    [SerializeField, Min(0f)] private float _innerRadius = 4f;
    [SerializeField, Min(0.1f)] private float _outerRadius = 22f;
    [Tooltip("Distância à frente da nave onde nascem (invisíveis, crescem ao aproximar).")]
    [SerializeField, Min(5f)] private float _spawnDistance = 55f;
    [Tooltip("Distância atrás da nave a partir da qual desaparecem.")]
    [SerializeField, Min(1f)] private float _despawnBehind = 25f;
    [Tooltip("Distância à nave/câmara abaixo da qual encolhem até desaparecer.")]
    [SerializeField, Min(0.1f)] private float _clearance = 3f;
    [Tooltip("Suavização da direção de nascimento quando a nave vira (maior = mais rápido).")]
    [SerializeField, Min(0.1f)] private float _directionSharpness = 4f;

    [Header("Aparencia")]
    [SerializeField, Min(0.01f)] private float _minSize = 0.1f;
    [SerializeField, Min(0.01f)] private float _maxSize = 0.45f;
    [Tooltip("Variação de forma por eixo (0 = cubos regulares).")]
    [SerializeField, Range(0f, 0.8f)] private float _stretch = 0.5f;
    [SerializeField, Min(0f)] private float _minSpin = 10f;
    [SerializeField, Min(0f)] private float _maxSpin = 60f;
    [Tooltip("Velocidade máxima de deriva própria (m/s).")]
    [SerializeField, Min(0f)] private float _maxDrift = 0.4f;
    [Tooltip("Vida máxima (s): esvazia suavemente se a nave estiver parada muito tempo.")]
    [SerializeField, Min(FadeOutSeconds + 1f)] private float _maxLifetime = 40f;

    [Header("Seguranca")]
    [Tooltip("Se a nave se deslocar mais do que isto num frame (respawn/teleporte), limpa tudo.")]
    [SerializeField, Min(1f)] private float _teleportDistance = 30f;

    private Debris[] _items;
    private int _count;

    private Matrix4x4[][] _matrices;
    private int[] _meshCounts;
    private Mesh[] _activeMeshes;
    private Mesh[] _generatedMeshes;
    private Material _runtimeMaterial;
    private RenderParams _renderParams;

    private Rigidbody _body;
    private Camera _camera;
    private Vector3 _lastPosition;
    private Vector3 _lastVelocity;
    private Vector3 _direction;
    private Vector3 _boundsCenter;
    private bool _hasDirection;
    private bool _hasLastPosition;
    private float _spawnAccumulator;
    private float _nextSearchTime;
    private bool _initialized;

    private void Awake()
    {
        Initialize();
    }

    private void OnEnable()
    {
        if (!_initialized)
            Initialize();

        ResetState();
    }

    private void OnDestroy()
    {
        if (_runtimeMaterial != null)
            Destroy(_runtimeMaterial);

        if (_generatedMeshes != null)
        {
            for (int i = 0; i < _generatedMeshes.Length; i++)
            {
                if (_generatedMeshes[i] != null)
                    Destroy(_generatedMeshes[i]);
            }
        }
    }

    private void OnValidate()
    {
        Sanitize();
    }

    // Garante combinações válidas: o ponto de nascimento (distância ao centro ~ sqrt(spawn² + outer²))
    // tem de ficar abaixo da distância de remoção (1.2 * spawn), senão nasciam já "mortos".
    private void Sanitize()
    {
        _outerRadius = Mathf.Max(_outerRadius, _innerRadius + 0.5f);
        _spawnDistance = Mathf.Max(_spawnDistance, _outerRadius * 1.6f);
        _maxSize = Mathf.Max(_maxSize, _minSize);
        _maxSpin = Mathf.Max(_maxSpin, _minSpin);
    }

    // ------------------------------------------------------------------ setup

    private void Initialize()
    {
        _initialized = true;
        Sanitize();

        if (_material == null)
        {
            Debug.LogError($"{name}: falta o Material (usa Assets/Art/Materials/SpaceDebris.mat).", this);
            enabled = false;
            return;
        }

        _runtimeMaterial = new Material(_material)
        {
            name = _material.name + " (runtime)",
            enableInstancing = true,
            hideFlags = HideFlags.HideAndDontSave
        };

        BuildMeshList();

        int capacity = Mathf.Clamp(_maxCount, 1, 512); // RenderMeshInstanced: max 1023 por chamada
        _items = new Debris[capacity];
        _matrices = new Matrix4x4[_activeMeshes.Length][];
        _meshCounts = new int[_activeMeshes.Length];
        for (int i = 0; i < _matrices.Length; i++)
            _matrices[i] = new Matrix4x4[capacity];

        _renderParams = new RenderParams(_runtimeMaterial)
        {
            layer = gameObject.layer,
            shadowCastingMode = ShadowCastingMode.Off,
            receiveShadows = false,
            lightProbeUsage = LightProbeUsage.Off,
            reflectionProbeUsage = ReflectionProbeUsage.Off,
            motionVectorMode = MotionVectorGenerationMode.ForceNoMotion,
            worldBounds = new Bounds(transform.position, Vector3.one * 1000f)
        };
    }

    private void BuildMeshList()
    {
        int provided = 0;
        if (_meshes != null)
        {
            for (int i = 0; i < _meshes.Length; i++)
            {
                if (_meshes[i] != null)
                    provided++;
            }
        }

        if (provided > 0)
        {
            _activeMeshes = new Mesh[provided];
            int k = 0;
            for (int i = 0; i < _meshes.Length; i++)
            {
                if (_meshes[i] != null)
                    _activeMeshes[k++] = _meshes[i];
            }
            return;
        }

        _generatedMeshes = new[]
        {
            BuildRockMesh(11, 0.18f),
            BuildRockMesh(23, 0.26f),
            BuildRockMesh(37, 0.32f),
            BuildRockMesh(51, 0.22f)
        };
        _activeMeshes = _generatedMeshes;
    }

    private void ResetState()
    {
        _count = 0;
        _spawnAccumulator = 0f;
        _hasDirection = false;
        _hasLastPosition = false;
        _lastVelocity = Vector3.zero;
        _body = null;
        _nextSearchTime = 0f;
    }

    // ------------------------------------------------------------------ loop

    private void LateUpdate()
    {
        if (_items == null)
            return;

        float rawDt = Time.deltaTime;
        bool advance = rawDt > 0f;               // em pausa (timeScale 0) congela mas continua a desenhar
        float dt = Mathf.Min(rawDt, MaxDeltaTime);

        bool hasShip = UpdateTarget(dt, advance, out Vector3 shipPos, out Vector3 velocity);

        if (hasShip)
        {
            _boundsCenter = shipPos;

            if (advance)
                TrySpawn(shipPos, velocity, dt);
        }

        if (_camera == null)
            _camera = Camera.main;

        SimulateAndBuild(dt, advance, hasShip, shipPos);
        Render();
    }

    /// <summary>
    /// Mantém a ligação à nave e devolve posição e velocidade. Falso se não há nave válida.
    /// </summary>
    private bool UpdateTarget(float dt, bool advance, out Vector3 position, out Vector3 velocity)
    {
        position = default;
        velocity = default;

        // Unity null: apanha também objetos destruídos.
        if (_target == null || !_target.gameObject.activeInHierarchy)
        {
            if (_hasLastPosition)
            {
                _hasLastPosition = false;
                _body = null;
            }

            if (Time.unscaledTime >= _nextSearchTime)
            {
                _nextSearchTime = Time.unscaledTime + TargetSearchInterval;
                SpaceshipController ship = FindFirstObjectByType<SpaceshipController>();
                if (ship != null)
                {
                    _target = ship.transform;
                    _body = null;
                }
            }

            if (_target == null || !_target.gameObject.activeInHierarchy)
                return false;
        }

        if (_body == null)
            _body = _target.GetComponentInParent<Rigidbody>();

        position = _target.position;

        // Teleporte/respawn: os detritos antigos já não fazem sentido.
        if (_hasLastPosition && (position - _lastPosition).sqrMagnitude > _teleportDistance * _teleportDistance)
        {
            _count = 0;
            _hasDirection = false;
            _spawnAccumulator = 0f;
            _lastVelocity = Vector3.zero;
        }

        if (_body != null && !_body.isKinematic)
        {
            velocity = _body.linearVelocity;
        }
        else if (_hasLastPosition && advance)
        {
            velocity = (position - _lastPosition) / dt;   // fallback para qualquer movimento por Transform
        }
        else
        {
            velocity = _lastVelocity;
        }

        _lastPosition = position;
        _lastVelocity = velocity;
        _hasLastPosition = true;
        return true;
    }

    private void TrySpawn(Vector3 shipPos, Vector3 velocity, float dt)
    {
        float speed = velocity.magnitude;
        if (speed < _minSpeed || float.IsNaN(speed) || float.IsInfinity(speed))
            return;

        Vector3 heading = velocity / speed;
        if (!_hasDirection)
        {
            _direction = heading;
            _hasDirection = true;
        }
        else
        {
            float t = 1f - Mathf.Exp(-_directionSharpness * dt);
            Vector3 blended = Vector3.Slerp(_direction, heading, t);
            if (blended.sqrMagnitude > 0.0001f)
                _direction = blended.normalized;
        }

        _spawnAccumulator += speed * dt * _densityPerMeter;
        int wanted = (int)_spawnAccumulator;
        _spawnAccumulator -= wanted;                      // o excedente por limite de frame é descartado
        wanted = Mathf.Min(wanted, MaxSpawnsPerFrame);

        for (int i = 0; i < wanted && _count < _items.Length; i++)
        {
            // Posição sub-frame: evita que vários nasçam todos no mesmo plano.
            float backStep = Random.value * speed * dt;
            Spawn(shipPos, _direction, backStep);
        }
    }

    private void Spawn(Vector3 shipPos, Vector3 dir, float backStep)
    {
        Vector3 refUp = Mathf.Abs(dir.y) > 0.95f ? Vector3.right : Vector3.up;
        Vector3 right = Vector3.Cross(refUp, dir).normalized;
        Vector3 up = Vector3.Cross(dir, right);

        // Distribuição uniforme em área dentro do anel [inner, outer].
        float angle = Random.value * Mathf.PI * 2f;
        float r2 = Mathf.Lerp(_innerRadius * _innerRadius, _outerRadius * _outerRadius, Random.value);
        float radius = Mathf.Sqrt(r2);

        Vector3 position = shipPos
            + dir * (_spawnDistance - backStep)
            + (right * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * radius;

        float size = Mathf.Lerp(_minSize, _maxSize, Random.value * Random.value); // mais pequenos que grandes
        Vector3 scale = new Vector3(
            size * (1f + (Random.value * 2f - 1f) * _stretch),
            size * (1f + (Random.value * 2f - 1f) * _stretch),
            size * (1f + (Random.value * 2f - 1f) * _stretch));

        _items[_count++] = new Debris
        {
            Position = position,
            Rotation = Random.rotationUniform,
            Drift = Random.insideUnitSphere * _maxDrift,
            SpinAxis = Random.onUnitSphere,
            SpinSpeed = Mathf.Lerp(_minSpin, _maxSpin, Random.value),
            Scale = scale,
            Age = 0f,
            Mesh = Random.Range(0, _activeMeshes.Length)
        };
    }

    private void SimulateAndBuild(float dt, bool advance, bool hasShip, Vector3 shipPos)
    {
        for (int m = 0; m < _meshCounts.Length; m++)
            _meshCounts[m] = 0;

        bool hasCamera = _camera != null;
        Vector3 camPos = hasCamera ? _camera.transform.position : default;
        bool useDirection = hasShip && _hasDirection;

        float spawnNear = _spawnDistance * 0.55f;
        float killDistance = _spawnDistance * 1.2f;
        float backHalf = -_despawnBehind * 0.5f;
        float backFull = -_despawnBehind;

        int i = 0;
        while (i < _count)
        {
            ref Debris d = ref _items[i];

            if (advance)
            {
                d.Age += dt;
                d.Position += d.Drift * dt;
                d.Rotation = Quaternion.AngleAxis(d.SpinSpeed * dt, d.SpinAxis) * d.Rotation;
                d.Rotation = Quaternion.Normalize(d.Rotation);
            }

            float fade = Mathf.Clamp01((_maxLifetime - d.Age) / FadeOutSeconds);
            bool dead = d.Age >= _maxLifetime;

            if (!dead && hasShip)
            {
                Vector3 rel = d.Position - shipPos;
                float dist = rel.magnitude;

                if (dist > killDistance)
                {
                    dead = true;
                }
                else
                {
                    fade *= 1f - Smooth(spawnNear, _spawnDistance, dist);   // 0 no nascimento: sem pop
                    fade *= Smooth(_clearance * 0.5f, _clearance, dist);    // longe da nave

                    if (useDirection)
                    {
                        float along = Vector3.Dot(rel, _direction);
                        if (along < backFull)
                            dead = true;
                        else
                            fade *= Smooth(backFull, backHalf, along);
                    }
                }
            }

            if (!dead && hasCamera)
            {
                float camDist = (d.Position - camPos).magnitude;
                fade *= Smooth(_clearance * 0.4f, _clearance, camDist);      // nunca em cima da câmara
            }

            if (dead)
            {
                _items[i] = _items[--_count];   // swap-remove; reavalia o mesmo índice
                continue;
            }

            if (fade > 0.001f)
            {
                int mesh = d.Mesh;
                _matrices[mesh][_meshCounts[mesh]++] = Matrix4x4.TRS(d.Position, d.Rotation, d.Scale * fade);
            }

            i++;
        }
    }

    private void Render()
    {
        bool any = false;
        for (int m = 0; m < _meshCounts.Length; m++)
        {
            if (_meshCounts[m] > 0)
            {
                any = true;
                break;
            }
        }

        if (!any)
            return;

        _renderParams.worldBounds = new Bounds(_boundsCenter, Vector3.one * (_spawnDistance * 3f));

        for (int m = 0; m < _meshCounts.Length; m++)
        {
            int n = _meshCounts[m];
            if (n > 0)
                Graphics.RenderMeshInstanced(_renderParams, _activeMeshes[m], 0, _matrices[m], n);
        }
    }

    private static float Smooth(float from, float to, float x)
    {
        if (to <= from)
            return x >= to ? 1f : 0f;

        float t = Mathf.Clamp01((x - from) / (to - from));
        return t * t * (3f - 2f * t);
    }

    // ------------------------------------------------------------------ meshes

    // Cubo com os 8 cantos deformados, faces planas por triângulo: aspeto de pedra facetada.
    private static readonly int[][] CubeFaces =
    {
        new[] { 1, 3, 7, 5 }, // +X
        new[] { 0, 2, 6, 4 }, // -X
        new[] { 2, 3, 7, 6 }, // +Y
        new[] { 0, 1, 5, 4 }, // -Y
        new[] { 4, 5, 7, 6 }, // +Z
        new[] { 0, 1, 3, 2 }  // -Z
    };

    internal static Mesh BuildRockMesh(int seed, float jitter)
    {
        System.Random rng = new System.Random(seed);

        Vector3[] corners = new Vector3[8];
        for (int c = 0; c < 8; c++)
        {
            Vector3 p = new Vector3(
                (c & 1) == 0 ? -0.5f : 0.5f,
                (c & 2) == 0 ? -0.5f : 0.5f,
                (c & 4) == 0 ? -0.5f : 0.5f);

            p.x += ((float)rng.NextDouble() * 2f - 1f) * jitter;
            p.y += ((float)rng.NextDouble() * 2f - 1f) * jitter;
            p.z += ((float)rng.NextDouble() * 2f - 1f) * jitter;
            corners[c] = p;
        }

        Vector3 center = Vector3.zero;
        for (int c = 0; c < 8; c++)
            center += corners[c];
        center /= 8f;

        Vector3[] vertices = new Vector3[36];
        Vector3[] normals = new Vector3[36];
        int[] triangles = new int[36];
        int v = 0;

        for (int f = 0; f < CubeFaces.Length; f++)
        {
            int[] q = CubeFaces[f];
            AddTriangle(corners, center, q[0], q[1], q[2], vertices, normals, triangles, ref v);
            AddTriangle(corners, center, q[0], q[2], q[3], vertices, normals, triangles, ref v);
        }

        Mesh mesh = new Mesh
        {
            name = "DebrisRock_" + seed,
            hideFlags = HideFlags.HideAndDontSave,
            vertices = vertices,
            normals = normals,
            triangles = triangles
        };
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void AddTriangle(
        Vector3[] corners, Vector3 center, int ia, int ib, int ic,
        Vector3[] vertices, Vector3[] normals, int[] triangles, ref int v)
    {
        Vector3 a = corners[ia];
        Vector3 b = corners[ib];
        Vector3 c = corners[ic];

        // Unity: frente = sentido horário, e Cross(b-a, c-a) aponta para o observador.
        Vector3 normal = Vector3.Cross(b - a, c - a);
        Vector3 outward = (a + b + c) / 3f - center;
        if (Vector3.Dot(normal, outward) < 0f)
        {
            Vector3 swap = b;
            b = c;
            c = swap;
            normal = -normal;
        }

        normal.Normalize();

        vertices[v] = a; normals[v] = normal; triangles[v] = v; v++;
        vertices[v] = b; normals[v] = normal; triangles[v] = v; v++;
        vertices[v] = c; normals[v] = normal; triangles[v] = v; v++;
    }

    // ------------------------------------------------------------------ gizmos

    private void OnDrawGizmosSelected()
    {
        Transform t = _target;
        if (t == null)
            return;

        Vector3 dir = Application.isPlaying && _hasDirection ? _direction : -t.forward;
        Vector3 p = t.position;

        Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.6f);
        Vector3 spawnCenter = p + dir * _spawnDistance;
        Vector3 refUp = Mathf.Abs(dir.y) > 0.95f ? Vector3.right : Vector3.up;
        Vector3 right = Vector3.Cross(refUp, dir).normalized;
        Vector3 up = Vector3.Cross(dir, right);
        DrawRing(spawnCenter, right, up, _innerRadius);
        DrawRing(spawnCenter, right, up, _outerRadius);
        Gizmos.DrawLine(p, spawnCenter);
    }

    private static void DrawRing(Vector3 center, Vector3 right, Vector3 up, float radius)
    {
        const int steps = 32;
        Vector3 prev = center + right * radius;
        for (int i = 1; i <= steps; i++)
        {
            float a = i * Mathf.PI * 2f / steps;
            Vector3 next = center + (right * Mathf.Cos(a) + up * Mathf.Sin(a)) * radius;
            Gizmos.DrawLine(prev, next);
            prev = next;
        }
    }
}
