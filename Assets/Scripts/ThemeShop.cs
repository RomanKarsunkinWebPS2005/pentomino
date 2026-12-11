using UnityEngine;
using UnityEngine.UI;

namespace Mosaic
{
    public sealed class ThemeShop : MonoBehaviour
    {
        [System.Serializable]
        public class Theme
        {
            public string title;
            public int price;
            public Sprite pattern;
            public Button button;
            public Text label;
        }

        public GameObject panel, instructions;
        public Text balance;
        public Theme[] themes;
        public Sprite Pattern => themes[selected].pattern;
        public int Coins { get; private set; }
        private int selected;
        private const string Key = "Mosaic.Shop.";

        public void Load(int score)
        {
            Coins = PlayerPrefs.GetInt(Key + "Coins", score);
            selected = Mathf.Clamp(PlayerPrefs.GetInt(Key + "Active"), 0, themes.Length - 1);
            if (!Owned(selected)) selected = 0;
        }

        private bool Owned(int i) => i == 0 || PlayerPrefs.GetInt(Key + i) == 1;

        public void Credit(int amount)
        {
            Coins += amount;
            PlayerPrefs.SetInt(Key + "Coins", Coins);
        }

        public void Open()
        {
            panel.SetActive(true);
            balance.text = $"Монеты   {Coins}";
            for (int i = 0; i < themes.Length; i++)
            {
                var item = themes[i];
                bool owned = Owned(i);
                item.button.interactable = owned || Coins >= item.price;
                string state = i == selected ? "Выбрано" : owned ? "Выбрать" : $"Купить за {item.price}";
                item.label.text = item.title + "    ·    " + state;
            }
        }

        public void Choose(int i)
        {
            if (!Owned(i))
            {
                if (Coins < themes[i].price) return;
                Credit(-themes[i].price);
                PlayerPrefs.SetInt(Key + i, 1);
            }
            selected = i;
            PlayerPrefs.SetInt(Key + "Active", selected);
            PlayerPrefs.Save();
            Open();
        }

        public void Rules() => instructions.SetActive(true);

        public bool Close()
        {
            if (!panel.activeSelf && !instructions.activeSelf) return false;
            panel.SetActive(false);
            instructions.SetActive(false);
            return true;
        }

        public void Back() => Close();
    }
}
