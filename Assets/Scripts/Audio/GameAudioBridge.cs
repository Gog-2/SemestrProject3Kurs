using UnityEngine;
using Game.Buildings;
using Game.Core;
using Game.Data;
using Game.Spells;
using Game.WaveSystem;
using Game.Weapons;

namespace Game.Audio
{
    public class GameAudioBridge : MonoBehaviour
    {
        private BuildingManager _buildingManager;
        private WaveController _waveController;
        private CastleWeapon _castleWeapon;
        private SpellScrollManager _scrollManager;
        private PlayerWallet _wallet;
        private GameManager _gameManager;
        private int _lastCoins;

        public void Bind(
            ArenaData arena,
            BuildingManager buildingManager,
            WaveController waveController,
            CastleWeapon castleWeapon,
            SpellScrollManager scrollManager,
            PlayerWallet wallet,
            GameManager gameManager)
        {
            Unbind();

            _buildingManager = buildingManager;
            _waveController = waveController;
            _castleWeapon = castleWeapon;
            _scrollManager = scrollManager;
            _wallet = wallet;
            _gameManager = gameManager;

            if (_buildingManager != null) _buildingManager.SlotsChanged += OnBuildingPlaced;
            if (_waveController != null) _waveController.OnWaveStarted += OnWaveStarted;
            if (_castleWeapon != null) _castleWeapon.Fired += OnWeaponFired;
            if (_scrollManager != null) _scrollManager.ScrollsChanged += OnSpellCast;
            if (_gameManager != null) _gameManager.StateChanged += OnGameStateChanged;
            if (_wallet != null)
            {
                _lastCoins = _wallet.Coins;
                _wallet.CoinsChanged += OnCoinsChanged;
            }

            var audio = AudioManager.Instance;
            AudioClip music = arena != null && arena.MusicTrack != null
                ? arena.MusicTrack
                : audio.Catalog.DefaultBattleMusic;
            if (music != null)
            {
                audio.PlayMusic(music);
            }
        }

        private void OnDisable()
        {
            Unbind();
        }

        private void Unbind()
        {
            if (_buildingManager != null) _buildingManager.SlotsChanged -= OnBuildingPlaced;
            if (_waveController != null) _waveController.OnWaveStarted -= OnWaveStarted;
            if (_castleWeapon != null) _castleWeapon.Fired -= OnWeaponFired;
            if (_scrollManager != null) _scrollManager.ScrollsChanged -= OnSpellCast;
            if (_gameManager != null) _gameManager.StateChanged -= OnGameStateChanged;
            if (_wallet != null) _wallet.CoinsChanged -= OnCoinsChanged;
        }

        private void OnBuildingPlaced()
        {
            var audio = AudioManager.Instance;
            if (audio?.Catalog != null) audio.PlaySFX(audio.Catalog.BuildingPlace);
        }

        private void OnWaveStarted()
        {
            var audio = AudioManager.Instance;
            if (audio?.Catalog != null) audio.PlaySFX(audio.Catalog.WaveStart, 1f, randomizePitch: false);
        }

        private void OnWeaponFired()
        {
            var audio = AudioManager.Instance;
            if (audio?.Catalog != null) audio.PlaySFX(audio.Catalog.WeaponFire);
        }

        private void OnSpellCast()
        {
            var audio = AudioManager.Instance;
            if (audio?.Catalog != null) audio.PlaySFX(audio.Catalog.SpellCast);
        }

        private void OnCoinsChanged(int newCoins)
        {
            if (newCoins > _lastCoins)
            {
                var audio = AudioManager.Instance;
                if (audio?.Catalog != null) audio.PlaySFX(audio.Catalog.CoinPickup, 0.7f);
            }
            _lastCoins = newCoins;
        }

        private void OnGameStateChanged(GameState state)
        {
            var audio = AudioManager.Instance;
            if (audio?.Catalog == null) return;

            if (state == GameState.Victory)
            {
                audio.PlayUI(audio.Catalog.Victory);
            }
            else if (state == GameState.GameOver)
            {
                audio.PlayUI(audio.Catalog.Defeat);
            }
        }
    }
}
