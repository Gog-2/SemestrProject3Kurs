using System.Collections.Generic;
using UnityEngine;
using Alchemy.Inspector;
using Game.UI.Tutorial;

namespace Game.Tutorial
{
    [CreateAssetMenu(fileName = "TutorialScenario", menuName = "Game/Tutorial/Scenario Data", order = 50)]
    public class TutorialScenarioData : ScriptableObject
    {
        [Title("Tutorial Steps")]
        [SerializeField] private List<TutorialStepData> _steps = new();

        public IReadOnlyList<TutorialStepData> Steps => _steps;

        public static List<TutorialStepData> CreateDefaultSteps()
        {
            return new List<TutorialStepData>
            {
                new(
                    "welcome_camera",
                    "Обзор поля боя",
                    "Перемещайте камеру клавишами WASD или зажатой правой кнопкой мыши, чтобы осмотреть подступы к замку.",
                    TutorialTargetId.TopBar_CastleHP,
                    TutorialCompletionTrigger.CameraMoved,
                    lockOtherUI: false),
                new(
                    "place_building",
                    "Постройка защиты",
                    "Выберите здание на нижней панели и разместите его на свободной клетке рядом с замком.",
                    TutorialTargetId.BottomBar_BuildingSlots,
                    TutorialCompletionTrigger.BuildingPlaced,
                    lockOtherUI: false),
                new(
                    "open_shop",
                    "Внутриигровой магазин",
                    "Откройте магазин по кнопке сверху, чтобы покупать новые чертежи башен и усиления за монеты.",
                    TutorialTargetId.TopBar_ShopButton,
                    TutorialCompletionTrigger.ShopOpened,
                    lockOtherUI: true),
                new(
                    "buy_in_shop",
                    "Покупка в магазине",
                    "Выберите любой доступный чертёж здания или бонус и нажмите «Купить».",
                    TutorialTargetId.None,
                    TutorialCompletionTrigger.ShopItemPurchased,
                    lockOtherUI: false),
                new(
                    "close_shop",
                    "Закрытие магазина",
                    "Закройте окно магазина, чтобы продолжить подготовку к волне.",
                    TutorialTargetId.None,
                    TutorialCompletionTrigger.ShopClosed,
                    lockOtherUI: false),
                new(
                    "start_wave",
                    "Запуск волны",
                    "Нажмите кнопку старта волны, чтобы не ждать таймер и сразу призвать врагов.",
                    TutorialTargetId.TopBar_StartWaveButton,
                    TutorialCompletionTrigger.WaveStarted,
                    lockOtherUI: true),
                new(
                    "fire_weapon",
                    "Орудие замка",
                    "Вы можете лично стрелять из орудия замка! Нажмите на кнопку залпа и укажите цель на карте.",
                    TutorialTargetId.BottomBar_WeaponFireButton,
                    TutorialCompletionTrigger.WeaponFired,
                    lockOtherUI: false),
                new(
                    "upgrade_building",
                    "Улучшение башен",
                    "Нажмите на подсвеченную башню на карте, а затем выберите кнопку улучшения в появившемся меню.",
                    TutorialTargetId.None,
                    TutorialCompletionTrigger.BuildingUpgraded,
                    lockOtherUI: false)
            };
        }
    }
}
