using UnityEngine;

namespace Game.UI.MainMenu
{
    [RequireComponent(typeof(Animator))]
    public class MenuDioramaController : MonoBehaviour
    {
        private static readonly string[] ScenarioStates =
        {
            "Diorama_01_Clash",
            "Diorama_02_ChaseEnemies",
            "Diorama_03_ChaseAlly",
            "Diorama_04_MeteorStrike",
            "Diorama_05_SheepGoldRush"
        };

        [SerializeField] private Animator _animator;
        [Tooltip("Скорость воспроизведения анимаций диорамы (0.5 = в 2 раза медленнее).")]
        [SerializeField, Range(0.1f, 2f)] private float _playbackSpeed = 0.5f;

        private int _lastIndex = -1;

        private void Awake()
        {
            _animator.speed = _playbackSpeed;
        }

        private void Start()
        {
            PlayRandomScenario();
        }

        public void OnScenarioFinished()
        {
            PlayRandomScenario();
        }

        public void PlayRandomScenario()
        {
            int next = Random.Range(0, ScenarioStates.Length);
            if (ScenarioStates.Length > 1 && next == _lastIndex)
            {
                next = (next + Random.Range(1, ScenarioStates.Length)) % ScenarioStates.Length;
            }

            _lastIndex = next;
            _animator.Play(ScenarioStates[next], 0, 0f);
        }
    }
}
