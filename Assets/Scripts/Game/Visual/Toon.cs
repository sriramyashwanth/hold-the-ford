using UnityEngine;

namespace HoldTheFord.Game.Visual
{
    /// <summary>
    /// Shared look helpers: flat-coloured matte parts (design/game-brief.md, "Look").
    /// Port of src/game/visual/toon.gd. Materials are copies of base materials
    /// held in the scene, so the shaders ship with the build.
    /// Matte parts get the bold dark outline by default: a second material, the
    /// inverted hull of Assets/Shaders/OutlineHull.shader.
    /// </summary>
    public sealed class Toon
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int Smoothness = Shader.PropertyToID("_Smoothness");
        private static readonly int Cull = Shader.PropertyToID("_Cull");

        private readonly Material _lit;
        private readonly Material _unlit;
        private readonly Material _ghost;
        private readonly Material _outline;
        private readonly Material _glow;
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        private Mesh _cube;
        private Mesh _sphere;

        /// <summary>
        /// Creates the helper from a URP Simple Lit base (<paramref name="lit"/>), a
        /// URP Unlit base (<paramref name="unlit"/>), a transparent URP Unlit base
        /// (<paramref name="ghost"/>), the outline hull material (<paramref name="outline"/>),
        /// shared by every outlined part, and a URP Simple Lit base with emission on
        /// (<paramref name="glow"/>).
        /// </summary>
        public Toon(Material lit, Material unlit, Material ghost, Material outline, Material glow)
        {
            _lit = lit;
            _unlit = unlit;
            _ghost = ghost;
            _outline = outline;
            _glow = glow;
        }

        private readonly System.Collections.Generic.Dictionary<(Color, Color, float), Material> _glows =
            new System.Collections.Generic.Dictionary<(Color, Color, float), Material>();

        /// <summary>
        /// A matte lit material of <paramref name="color"/> that also gives off
        /// <paramref name="emission"/> at <paramref name="energy"/> (Godot's emission and
        /// emission_energy_multiplier: the colour's linear value times the energy).
        /// Shared per colour, emission and energy.
        /// </summary>
        public Material Glowing(Color color, Color emission, float energy)
        {
            var key = (color, emission, energy);
            if (_glows.TryGetValue(key, out var cached))
                return cached;
            var mat = new Material(_glow);
            mat.SetColor(BaseColor, color);
            mat.SetFloat(Smoothness, 0.1f);
            // _EmissionColor is an [HDR] colour: SetColor stores it as given, with no
            // sRGB-to-linear step (measured: passing the sRGB form drew the crystal
            // brighter than Godot's). So pass Godot's linear(emission) * energy.
            mat.SetColor(EmissionColor, emission.linear * energy);
            _glows[key] = mat;
            return mat;
        }

        /// <summary>
        /// A new see-through unlit material of <paramref name="color"/> (alpha used), for
        /// range discs and fading rings (Godot's Toon.ghost). Not shared: each caller
        /// may fade its own, and should destroy it with its object.
        /// </summary>
        public Material Ghost(Color color)
        {
            var mat = new Material(_ghost);
            mat.SetColor(BaseColor, color);
            return mat;
        }

        private static readonly int OutlineWidth = Shader.PropertyToID("_OutlineWidth");
        private readonly System.Collections.Generic.Dictionary<int, Material> _outlines =
            new System.Collections.Generic.Dictionary<int, Material>();

        // Godot grows the hull in the part's own space, so a part under a scaled node
        // (trees 0.8-1.25, raider bodies 1.6, the stone-thrower 1.3) gets a thicker
        // outline. Match that: the base width times the parent's scale, one shared
        // material per millimetre of width.
        private Material OutlineFor(Transform parent)
        {
            var scale = parent != null ? parent.lossyScale.x : 1f;
            var baseWidth = _outline.GetFloat(OutlineWidth);
            var key = Mathf.RoundToInt(baseWidth * Mathf.Abs(scale) * 1000f);
            if (key == Mathf.RoundToInt(baseWidth * 1000f))
                return _outline;
            if (_outlines.TryGetValue(key, out var mat))
                return mat;
            mat = new Material(_outline) { name = $"Outline {key} mm" };
            mat.SetFloat(OutlineWidth, key / 1000f);
            _outlines[key] = mat;
            return mat;
        }

        private readonly System.Collections.Generic.Dictionary<(float, float, float, int), Mesh> _frustums =
            new System.Collections.Generic.Dictionary<(float, float, float, int), Mesh>();

        /// <summary>A shared frustum mesh (Godot's cylinder): see <see cref="MeshFactory.Frustum"/>.</summary>
        public Mesh Frustum(float top, float bottom, float height, int segments)
        {
            var key = (top, bottom, height, segments);
            if (!_frustums.TryGetValue(key, out var mesh) || mesh == null)
                _frustums[key] = mesh = MeshFactory.Frustum(top, bottom, height, segments);
            return mesh;
        }

        private readonly System.Collections.Generic.Dictionary<(Color, bool, bool), Material> _cache =
            new System.Collections.Generic.Dictionary<(Color, bool, bool), Material>();

        /// <summary>A matte lit material of <paramref name="color"/>, shared by every part of that colour.</summary>
        public Material Matte(Color color, bool doubleSided = false)
        {
            var key = (color, true, doubleSided);
            if (_cache.TryGetValue(key, out var cached))
                return cached;
            var mat = new Material(_lit);
            mat.SetColor(BaseColor, color);
            mat.SetFloat(Smoothness, 0.1f);
            if (doubleSided)
                mat.SetFloat(Cull, 0f);
            _cache[key] = mat;
            return mat;
        }

        /// <summary>An unlit material of <paramref name="color"/>, for glows and markers; shared per colour.</summary>
        public Material Flat(Color color)
        {
            var key = (color, false, false);
            if (_cache.TryGetValue(key, out var cached))
                return cached;
            var mat = new Material(_unlit);
            mat.SetColor(BaseColor, color);
            _cache[key] = mat;
            return mat;
        }

        /// <summary>Unity's unit cube mesh (1 m each side).</summary>
        public Mesh Cube => _cube ??= PrimitiveMesh(PrimitiveType.Cube);

        /// <summary>Unity's unit sphere mesh (1 m across).</summary>
        public Mesh Sphere => _sphere ??= PrimitiveMesh(PrimitiveType.Sphere);

        /// <summary>Unity's capsule mesh (2 m tall, 1 m across).</summary>
        public Mesh Capsule => _capsule ??= PrimitiveMesh(PrimitiveType.Capsule);

        private Mesh _capsule;

        /// <summary>
        /// Adds a part of <paramref name="mesh"/> coloured <paramref name="color"/> under
        /// <paramref name="parent"/> at local <paramref name="position"/>, scaled by
        /// <paramref name="scale"/>, and returns it. Outlined unless <paramref name="outline"/>
        /// is false (Godot's Toon.part).
        /// </summary>
        public GameObject Part(Transform parent, string name, Mesh mesh, Color color, Vector3 position, Vector3 scale,
            bool castShadows = true, bool outline = true)
        {
            return Part(parent, name, mesh, Matte(color), position, scale, castShadows, outline);
        }

        /// <summary>
        /// As <see cref="Part(Transform,string,Mesh,Color,Vector3,Vector3,bool,bool)"/>, with a given
        /// material; not outlined unless <paramref name="outline"/> (glows, rings and ghosts are not).
        /// </summary>
        public GameObject Part(Transform parent, string name, Mesh mesh, Material material, Vector3 position, Vector3 scale,
            bool castShadows = true, bool outline = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            // A second material on a one-submesh mesh draws the mesh again: the hull.
            renderer.sharedMaterials = outline && _outline != null
                ? new[] { material, OutlineFor(parent) }
                : new[] { material };
            renderer.shadowCastingMode = castShadows
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        /// <summary>A box part: Unity's cube scaled to <paramref name="size"/>.</summary>
        public GameObject Box(Transform parent, string name, Vector3 size, Color color, Vector3 position, bool castShadows = true,
            bool outline = true)
        {
            return Part(parent, name, Cube, color, position, size, castShadows, outline);
        }

        /// <summary>Lightens <paramref name="color"/> toward white by <paramref name="amount"/> (Godot's lightened()).</summary>
        public static Color Lightened(Color color, float amount)
        {
            var c = Color.Lerp(color, Color.white, amount);
            c.a = color.a;
            return c;
        }

        /// <summary>Darkens <paramref name="color"/> toward black by <paramref name="amount"/> (Godot's darkened()).</summary>
        public static Color Darkened(Color color, float amount)
        {
            var c = Color.Lerp(color, Color.black, amount);
            c.a = color.a;
            return c;
        }

        private static Mesh PrimitiveMesh(PrimitiveType type)
        {
            var temp = GameObject.CreatePrimitive(type);
            var mesh = temp.GetComponent<MeshFilter>().sharedMesh;
            if (Application.isPlaying)
                Object.Destroy(temp);
            else
                Object.DestroyImmediate(temp);
            return mesh;
        }
    }
}
