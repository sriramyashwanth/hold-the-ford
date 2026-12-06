using System.Collections;
using HoldTheFord.Game.Visual;
using UnityEngine;

namespace HoldTheFord.Game.Towers
{
    /// <summary>
    /// A see-through effect part that grows and fades out, then removes itself and
    /// its material: the stone's dust ring and the frost pulse (Godot tweens).
    /// </summary>
    public sealed class GhostFade : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        private Material _material;

        /// <summary>
        /// Adds a part of <paramref name="mesh"/> in <paramref name="color"/> under
        /// <paramref name="parent"/> that scales from <paramref name="fromScale"/> to
        /// <paramref name="toScale"/> over <paramref name="growTime"/> s and fades to clear
        /// over <paramref name="fadeTime"/> s, then destroys <paramref name="destroyRoot"/>.
        /// </summary>
        public static void Spawn(Transform parent, Toon toon, Mesh mesh, Color color, Vector3 position, Vector3 fromScale,
            Vector3 toScale, float growTime, float fadeTime, GameObject destroyRoot)
        {
            var material = toon.Ghost(color);
            var part = toon.Part(parent, "Ghost", mesh, material, position, fromScale, false);
            var fade = part.AddComponent<GhostFade>();
            fade._material = material;
            fade.StartCoroutine(fade.Play(color, fromScale, toScale, growTime, fadeTime, destroyRoot));
        }

        private IEnumerator Play(Color color, Vector3 fromScale, Vector3 toScale, float growTime, float fadeTime,
            GameObject destroyRoot)
        {
            var end = Mathf.Max(growTime, fadeTime);
            for (var t = 0f; t < end; t += Time.deltaTime)
            {
                transform.localScale = Vector3.Lerp(fromScale, toScale, t / growTime);
                var c = color;
                c.a = Mathf.Lerp(color.a, 0f, t / fadeTime);
                _material.SetColor(BaseColor, c);
                yield return null;
            }
            Destroy(destroyRoot != null ? destroyRoot : gameObject);
        }

        private void OnDestroy()
        {
            if (_material != null)
                Destroy(_material);
        }
    }
}
