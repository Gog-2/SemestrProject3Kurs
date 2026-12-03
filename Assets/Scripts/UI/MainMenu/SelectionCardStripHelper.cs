using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.UI.MainMenu
{
    public static class SelectionCardStripHelper
    {
        public static void BuildCards(
            Transform container,
            SelectionCardView cardPrefab,
            int count,
            List<SelectionCardView> outCards,
            Action<int> onClicked)
        {
            outCards.Clear();

            for (int i = 0; i < count; i++)
            {
                int idx = i;
                SelectionCardView card = UnityEngine.Object.Instantiate(cardPrefab, container);
                card.name = $"Card_{i}";
                card.gameObject.SetActive(true);
                card.BindClick(idx, onClicked);
                outCards.Add(card);
            }
        }
    }
}
