using UnityEngine;

namespace HoldTheFord.Game.Visual
{
    /// <summary>
    /// Shared look helpers: flat-coloured matte parts (design/game-brief.md, "Look").
    /// Port of src/game/visual/toon.gd. Materials are copies of base materials
    /// held in the scene, so the shaders ship with the build.
    /// Not ported yet: the inverted-hull outline pass (needs a URP outline shader).
    /// </summary>
    public sealed class Toon
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int Smoothness = Shader.PropertyToID("_Smoothness");
        private static readonly int Cull = Shader.PropertyToID("_Cull");

        private readonly Material _lit;
        private readonly Material _unlit;
        private readonly Material _ghost;
        private Mesh _cube;
        private Mesh _sphere;

        /// <summary>
        /// Creates the helper from a URP Simple Lit base (<paramref name="lit"/>), a
        /// URP Unlit base (<paramref name="unlit"/>) and a transparent URP Unlit base
        /// (<paramref name="ghost"/>).
        /// </summary>
        public Toon(Material lit, Material unlit, Material ghost)
        {
            _lit = lit;
            _unlit = unlit;
            _ghost = ghost;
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
        /// <paramref name="scale"/>, and returns it.
        /// </summary>
        public GameObject Part(Transform parent, string name, Mesh mesh, Color color, Vector3 position, Vector3 scale,
            bool castShadows = true)
        {
            return Part(parent, name, mesh, Matte(color), position, scale, castShadows);
        }

        /// <summary>As <see cref="Part(Transform,string,Mesh,Color,Vector3,Vector3,bool)"/>, with a given material.</summary>
        public GameObject Part(Transform parent, string name, Mesh mesh, Material material, Vector3 position, Vector3 scale,
            bool castShadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = castShadows
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        /// <summary>A box part: Unity's cube scaled to <paramref name="size"/>.</summary>
        public GameObject Box(Transform parent, string name, Vector3 size, Color color, Vector3 position, bool castShadows = true)
        {
            return Part(parent, name, Cube, color, position, size, castShadows);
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
