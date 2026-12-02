using System;
using UnityEngine;
using Game.UI.Tutorial;

namespace Game.Tutorial
{
    [Serializable]
    public class TutorialStepData
    {
        [Tooltip("Уникальный идентификатор шага обучения.")]
        [SerializeField] private string _stepId = "step_1";

        [Tooltip("Заголовок подсказки в окне туториала.")]
        [SerializeField] private string _title = "Обучение";

        [TextArea(2, 4)]
        [Tooltip("Текст подсказки, объясняющий действие игроку.")]
        [SerializeField] private string _description = "Выполните указанное действие.";

        [Tooltip("Элемент UI, который нужно подсветить на этом шаге.")]
        [SerializeField] private TutorialTargetId _targetUI = TutorialTargetId.None;

        [Tooltip("Событие, которое автоматически завершает этот шаг.")]
        [SerializeField] private TutorialCompletionTrigger _trigger = TutorialCompletionTrigger.ManualNext;

        [Tooltip("Блокировать клики по остальному UI, кроме подсвеченного элемента и кнопки пропуска.")]
        [SerializeField] private bool _lockOtherUI = false;

        [Tooltip("Показывать кнопку 'Пропустить обучение'.")]
        [SerializeField] private bool _showSkipButton = true;

        public string StepId => _stepId;
        public string Title => _title;
        public string Description => _description;
        public TutorialTargetId TargetUI => _targetUI;
        public TutorialCompletionTrigger Trigger => _trigger;
        public bool LockOtherUI => _lockOtherUI;
        public bool ShowSkipButton => _showSkipButton;

        public TutorialStepData() { }

        public TutorialStepData(
            string stepId,
            string title,
            string description,
            TutorialTargetId targetUI,
            TutorialCompletionTrigger trigger,
            bool lockOtherUI = false,
            bool showSkipButton = true)
        {
            _stepId = stepId;
            _title = title;
            _description = description;
            _targetUI = targetUI;
            _trigger = trigger;
            _lockOtherUI = lockOtherUI;
            _showSkipButton = showSkipButton;
        }
    }
}
