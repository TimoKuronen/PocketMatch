using UnityEngine;
using UnityEngine.UI;
using PocketMatch.Game.Rules;

namespace PocketMatch.UI.Views
{
    public class TileView : MonoBehaviour
    {
        [SerializeField] private Image image;
        [SerializeField] private TileIconCollection icons;

        public TileState ViewKind { get; set; }
        [field: SerializeField] public TileData Data { get; private set; }

        private Color originalColor;
        private RectTransform rectTransform;

        public RectTransform RectTransform
        {
            get
            {
                if (rectTransform == null)
                    rectTransform = GetComponent<RectTransform>();
                return rectTransform;
            }
        }

        public void Init(TileData data)
        {
            Data = data;

            if (rectTransform == null)
                rectTransform = GetComponent<RectTransform>();

            originalColor = image.color;
            image.sprite = icons.GetIcon(data.Type, data.Power, data.State);

            if (data.State != TileState.Normal)
            {
                if (data is DestroyableTileData destroyableData)
                {
                    destroyableData.DamageTaken += UpdateColorOnDamage;
                }
                return;
            }
        }

        private void UpdateColorOnDamage(int healthLeft)
        {
            image.color = Color.grey;
        }

        private void OnDisable()
        {
            if (Data is DestroyableTileData destroyableData)
            {
                destroyableData.DamageTaken -= UpdateColorOnDamage;
            }

            image.color = originalColor;
        }
    }
}
