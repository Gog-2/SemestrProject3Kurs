using System.Collections.Generic;
using UnityEngine;
using Alchemy.Inspector;
using Game.Core;
using Game.WaveSystem;

namespace Game.Data
{
    [CreateAssetMenu(fileName = "NewArenaData", menuName = "Game/Meta/Arena Data", order = 41)]
    public class ArenaData : ScriptableObject
    {
        [Title("Identity")]
        [SerializeField] private string _id = "arena_plains";
        [SerializeField] private string _arenaName = "Зелёные равнины";
        [TextArea(2, 3)]
        [SerializeField] private string _description = "Базовая арена без экстремальных эффектов местности. Идеально для начала.";
        [SerializeField] private Sprite _preview;
        [SerializeField] private string _sceneName = "SampleScene";

        [Title("Meta Unlock")]
        [SerializeField] private bool _unlockedByDefault = true;
        [SerializeField, Min(0)] private int _diamondCost = 0;

        [Title("Biome & Map Generation")]
        [Tooltip("Основной тайл покрытия карты (например, Grass, Sand, SwampGround).")]
        [SerializeField] private TerrainType _defaultTerrain;
        [Tooltip("Опциональный замедляющий тайл (зыбучие пески, болотная трясина).")]
        [SerializeField] private TerrainType _hazardTerrain;
        [Tooltip("Количество пятен замедляющей местности на карте.")]
        [SerializeField, Min(0)] private int _hazardPatchCount = 5;
        [Tooltip("Примерный радиус каждого пятна в клетках.")]
        [SerializeField, Min(1)] private int _hazardPatchRadius = 2;
        [Tooltip("Декоративные спрайты окружения (деревья, кактусы, камни, коряги).")]
        [SerializeField] private Sprite[] _propSprites;
        [Tooltip("Цвет атмосферного тумана/дымки по краям карты.")]
        [SerializeField] private Color _fogColor = new(0.18f, 0.23f, 0.30f, 0.22f);

        [Title("Waves & Audio")]
        [Tooltip("Набор волн для этой арены. Если пусто — используются волны сцены по умолчанию.")]
        [SerializeField] private List<WaveConfig> _waveConfigs = new();
        [Tooltip("Музыкальная тема этой арены.")]
        [SerializeField] private AudioClip _musicTrack;

        public string Id => _id;
        public string ArenaName => _arenaName;
        public string Description => _description;
        public Sprite Preview => _preview;
        public string SceneName => _sceneName;
        public bool UnlockedByDefault => _unlockedByDefault;
        public int DiamondCost => _diamondCost;

        public TerrainType DefaultTerrain => _defaultTerrain;
        public TerrainType HazardTerrain => _hazardTerrain;
        public int HazardPatchCount => _hazardPatchCount;
        public int HazardPatchRadius => _hazardPatchRadius;
        public Sprite[] PropSprites => _propSprites;
        public Color FogColor => _fogColor;
        public IReadOnlyList<WaveConfig> WaveConfigs => _waveConfigs;
        public AudioClip MusicTrack => _musicTrack;

        public void InitializeRuntime(string id, string name, string description, string sceneName, bool unlocked, int cost)
        {
            _id = id;
            _arenaName = name;
            _description = description;
            _sceneName = sceneName;
            _unlockedByDefault = unlocked;
            _diamondCost = cost;
        }
    }
}
