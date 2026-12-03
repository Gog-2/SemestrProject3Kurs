using UnityEngine;
using Alchemy.Inspector;

namespace Game.Audio
{
    [CreateAssetMenu(fileName = "AudioCatalog", menuName = "Game/Audio/Audio Catalog", order = 60)]
    public class AudioCatalog : ScriptableObject
    {
        [Title("Music")]
        [Tooltip("Музыкальная тема главного меню.")]
        [SerializeField] private AudioClip _mainMenuMusic;
        [Tooltip("Боевая музыка по умолчанию, если у арены не задан свой трек.")]
        [SerializeField] private AudioClip _defaultBattleMusic;

        [Title("UI Sounds")]
        [Tooltip("Клик по кнопке интерфейса.")]
        [SerializeField] private AudioClip _uiClick;
        [Tooltip("Успешное улучшение или покупка.")]
        [SerializeField] private AudioClip _uiUpgrade;
        [Tooltip("Ошибка (недостаточно золота/алмазов).")]
        [SerializeField] private AudioClip _uiError;
        [Tooltip("Победа / завершение всех волн.")]
        [SerializeField] private AudioClip _victory;
        [Tooltip("Поражение / разрушение замка.")]
        [SerializeField] private AudioClip _defeat;

        [Title("Gameplay SFX")]
        [Tooltip("Размещение постройки на сетке.")]
        [SerializeField] private AudioClip _buildingPlace;
        [Tooltip("Звук начала новой волны.")]
        [SerializeField] private AudioClip _waveStart;
        [Tooltip("Выстрел орудия замка.")]
        [SerializeField] private AudioClip _weaponFire;
        [Tooltip("Применение заклинания.")]
        [SerializeField] private AudioClip _spellCast;
        [Tooltip("Получение монет / подбор лута.")]
        [SerializeField] private AudioClip _coinPickup;

        [Title("Spam Protection")]
        [Tooltip("Минимальный интервал (в секундах) между повторами одного и того же SFX.")]
        [SerializeField, Min(0f)] private float _minRepeatInterval = 0.06f;

        public AudioClip MainMenuMusic => _mainMenuMusic;
        public AudioClip DefaultBattleMusic => _defaultBattleMusic;
        public AudioClip UiClick => _uiClick;
        public AudioClip UiUpgrade => _uiUpgrade;
        public AudioClip UiError => _uiError;
        public AudioClip Victory => _victory;
        public AudioClip Defeat => _defeat;
        public AudioClip BuildingPlace => _buildingPlace;
        public AudioClip WaveStart => _waveStart;
        public AudioClip WeaponFire => _weaponFire;
        public AudioClip SpellCast => _spellCast;
        public AudioClip CoinPickup => _coinPickup;
        public float MinRepeatInterval => _minRepeatInterval;
    }
}
