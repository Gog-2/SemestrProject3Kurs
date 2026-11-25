using System.Collections.Generic;
using UnityEngine;
using Alchemy.Inspector;
using Game.Buildings;
using Game.Core;

namespace Game.Environment
{
    /// <summary>
    /// Procedurally scatters decorative dark-fantasy trees and atmospheric edge fog
    /// far from the castle without affecting GridMap occupancy or GridFlowfield pathfinding.
    /// </summary>
    public class EnvironmentPropGenerator : MonoBehaviour
    {
        [Title("References")]
        [SerializeField] private GridMap _gridMap;
        [SerializeField] private Sprite[] _treeSprites;

        [Title("Tree Spawning")]
        [SerializeField, Min(0f)] private float _minRadiusFromCastle = 8.0f;
        [SerializeField] private float _outerMargin = -0.4f;
        [SerializeField, Min(0)] private int _treeCount = 48;
        [SerializeField, Min(0.1f)] private float _minTreeSpacing = 1.6f;
        [SerializeField, Range(0f, 0.25f)] private float _tintVariation = 0.12f;
        [SerializeField] private Vector2 _scaleRange = new(0.85f, 1.15f);
        [SerializeField] private int _seed = 0;
        [SerializeField] private string _treeSortingLayer = "Buildings";

        [Title("Atmospheric Fog")]
        [SerializeField] private bool _enableFog = true;
        [SerializeField] private Color _fogColor = new(0.18f, 0.23f, 0.30f, 0.22f);
        [SerializeField, Min(1f)] private float _fogParticleSize = 5.5f;
        [SerializeField, Min(0.1f)] private float _fogEmissionRatePerEdge = 2.5f;
        [SerializeField] private string _fogSortingLayer = "Effects";
        [SerializeField] private int _fogSortingOrder = 0;

        public bool HasGenerated { get; private set; }

        private static Sprite s_fogSprite;
        private Transform _treesContainer;
        private Transform _fogContainer;

        [Button]
        public void Generate()
        {
            if (_gridMap == null)
            {
                _gridMap = FindAnyObjectByType<GridMap>();
            }

            Castle castle = Castle.Instance != null ? Castle.Instance : FindAnyObjectByType<Castle>();
            Generate(_gridMap, castle);
        }

        public void Generate(GridMap gridMap, Castle castle)
        {
            Clear();

            Bounds mapBounds = gridMap != null
                ? gridMap.Bounds
                : new Bounds(Vector3.zero, new Vector3(20f, 15f, 0f));

            Vector3 castlePos = castle != null ? castle.transform.position : mapBounds.center;

            SpawnTrees(mapBounds, castlePos);

            if (_enableFog)
            {
                SpawnAtmosphericFog(mapBounds);
            }

            HasGenerated = true;
        }

        [Button]
        public void Clear()
        {
            DestroyChildContainer(ref _treesContainer, "Trees");
            DestroyChildContainer(ref _fogContainer, "AtmosphericFog");
            HasGenerated = false;
        }

        private void SpawnTrees(Bounds mapBounds, Vector3 castlePos)
        {
            Sprite[] sprites = ResolveTreeSprites();
            if (sprites == null || sprites.Length == 0 || _treeCount <= 0)
            {
                return;
            }

            _treesContainer = new GameObject("Trees").transform;
            _treesContainer.SetParent(transform, false);

            int activeSeed = _seed != 0 ? _seed : System.Environment.TickCount;
            var rng = new System.Random(activeSeed);

            float minX = mapBounds.min.x - _outerMargin;
            float maxX = mapBounds.max.x + _outerMargin;
            float minY = mapBounds.min.y - _outerMargin;
            float maxY = mapBounds.max.y + _outerMargin;

            float minRadiusSq = _minRadiusFromCastle * _minRadiusFromCastle;
            float minSpacingSq = _minTreeSpacing * _minTreeSpacing;

            var placedPositions = new List<Vector2>(_treeCount);
            int maxAttempts = _treeCount * 20;

            for (int attempt = 0; attempt < maxAttempts && placedPositions.Count < _treeCount; attempt++)
            {
                float x = NextRange(rng, minX, maxX);
                float y = NextRange(rng, minY, maxY);
                var candidate = new Vector2(x, y);

                float dxCastle = candidate.x - castlePos.x;
                float dyCastle = candidate.y - castlePos.y;
                if (dxCastle * dxCastle + dyCastle * dyCastle < minRadiusSq)
                {
                    continue;
                }

                if (IsTooClose(candidate, placedPositions, minSpacingSq))
                {
                    continue;
                }

                placedPositions.Add(candidate);
                CreateTreeObject(candidate, sprites[rng.Next(sprites.Length)], rng, placedPositions.Count);
            }
        }

        private void CreateTreeObject(Vector2 position, Sprite sprite, System.Random rng, int index)
        {
            var treeGo = new GameObject($"Tree_{index:00}");
            treeGo.transform.SetParent(_treesContainer, false);
            treeGo.transform.position = new Vector3(position.x, position.y, 0f);

            float minScale = Mathf.Min(_scaleRange.x, _scaleRange.y);
            float maxScale = Mathf.Max(_scaleRange.x, _scaleRange.y);
            float scale = NextRange(rng, minScale, maxScale);
            treeGo.transform.localScale = new Vector3(scale, scale, 1f);

            var sr = treeGo.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.flipX = rng.NextDouble() < 0.5;
            sr.sortingLayerName = _treeSortingLayer;
            sr.sortingOrder = Mathf.RoundToInt(-position.y * 100f);

            float shade = 1f - NextRange(rng, 0f, _tintVariation);
            float coolShift = NextRange(rng, -0.03f, 0.03f);
            sr.color = new Color(
                Mathf.Clamp01(shade + coolShift),
                Mathf.Clamp01(shade),
                Mathf.Clamp01(shade - coolShift),
                1f);
        }

        private void SpawnAtmosphericFog(Bounds mapBounds)
        {
            _fogContainer = new GameObject("AtmosphericFog").transform;
            _fogContainer.SetParent(transform, false);

            Sprite fogSprite = GetOrCreateFogSprite();
            float edgeOffset = Mathf.Max(1.5f, _outerMargin * 0.6f);

            // Top & Bottom edges
            float horizontalLength = mapBounds.size.x + edgeOffset * 2f;
            CreateFogEmitter(
                "Fog_North",
                new Vector3(mapBounds.center.x, mapBounds.max.y + edgeOffset * 0.5f, 0f),
                new Vector3(horizontalLength, edgeOffset * 1.5f, 1f),
                fogSprite);

            CreateFogEmitter(
                "Fog_South",
                new Vector3(mapBounds.center.x, mapBounds.min.y - edgeOffset * 0.5f, 0f),
                new Vector3(horizontalLength, edgeOffset * 1.5f, 1f),
                fogSprite);

            // Left & Right edges
            float verticalLength = mapBounds.size.y + edgeOffset * 2f;
            CreateFogEmitter(
                "Fog_West",
                new Vector3(mapBounds.min.x - edgeOffset * 0.5f, mapBounds.center.y, 0f),
                new Vector3(edgeOffset * 1.5f, verticalLength, 1f),
                fogSprite);

            CreateFogEmitter(
                "Fog_East",
                new Vector3(mapBounds.max.x + edgeOffset * 0.5f, mapBounds.center.y, 0f),
                new Vector3(edgeOffset * 1.5f, verticalLength, 1f),
                fogSprite);
        }

        private void CreateFogEmitter(string emitterName, Vector3 position, Vector3 boxScale, Sprite fogSprite)
        {
            var go = new GameObject(emitterName);
            go.transform.SetParent(_fogContainer, false);
            go.transform.position = position;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(8f, 14f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(_fogParticleSize * 0.75f, _fogParticleSize * 1.35f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = _fogColor;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 64;

            var emission = ps.emission;
            emission.rateOverTime = _fogEmissionRatePerEdge;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = boxScale;

            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
            velocity.y = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(Color.white, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(1f, 0.3f),
                    new GradientAlphaKey(1f, 0.7f),
                    new GradientAlphaKey(0f, 1f)
                });
            colorOverLifetime.color = gradient;

            var texSheet = ps.textureSheetAnimation;
            texSheet.enabled = true;
            texSheet.mode = ParticleSystemAnimationMode.Sprites;
            texSheet.AddSprite(fogSprite);

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.sortingLayerName = _fogSortingLayer;
            renderer.sortingOrder = _fogSortingOrder;
            Shader spriteShader = Shader.Find("Sprites/Default");
            if (spriteShader != null)
            {
                renderer.sharedMaterial = new Material(spriteShader) { name = "FogParticleMat" };
            }
        }

        private Sprite[] ResolveTreeSprites()
        {
            if (_treeSprites != null && _treeSprites.Length > 0)
            {
                return _treeSprites;
            }

#if UNITY_EDITOR
            string[] defaultPaths =
            {
                "Assets/Visual/Sprite/Environment/tree_pine_dark.png",
                "Assets/Visual/Sprite/Environment/tree_oak_dark.png",
                "Assets/Visual/Sprite/Environment/tree_dead_dark.png"
            };

            var loaded = new List<Sprite>(defaultPaths.Length);
            foreach (string path in defaultPaths)
            {
                var sprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite != null)
                {
                    loaded.Add(sprite);
                }
            }

            if (loaded.Count > 0)
            {
                _treeSprites = loaded.ToArray();
                return _treeSprites;
            }
#endif
            return _treeSprites;
        }

        private static bool IsTooClose(Vector2 candidate, List<Vector2> existing, float minSpacingSq)
        {
            for (int i = 0; i < existing.Count; i++)
            {
                float dx = candidate.x - existing[i].x;
                float dy = candidate.y - existing[i].y;
                if (dx * dx + dy * dy < minSpacingSq)
                {
                    return true;
                }
            }

            return false;
        }

        private static float NextRange(System.Random rng, float min, float max)
        {
            return min + (float)rng.NextDouble() * (max - min);
        }

        private void DestroyChildContainer(ref Transform container, string childName)
        {
            Transform target = container != null ? container : transform.Find(childName);
            container = null;
            if (target == null) return;

            if (Application.isPlaying)
            {
                Destroy(target.gameObject);
            }
            else
            {
                DestroyImmediate(target.gameObject);
            }
        }

        private static Sprite GetOrCreateFogSprite()
        {
            if (s_fogSprite != null) return s_fogSprite;

            const int Size = 32;
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = "ProceduralPixelFogSprite",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            float half = (Size - 1) * 0.5f;
            float invRadius = 1f / half;

            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float dx = (x - half) * invRadius;
                    float dy = (y - half) * invRadius;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float falloff = Mathf.Clamp01(1f - dist);
                    // Quantize alpha slightly for a subtle 16-bit pixel-art mist feel
                    float alpha = Mathf.Round(falloff * falloff * 6f) / 6f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();
            s_fogSprite = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
            return s_fogSprite;
        }
    }
}
