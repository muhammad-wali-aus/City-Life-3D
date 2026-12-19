using UnityEngine;
using UnityEngine.EventSystems;

namespace CityLife
{
    public class UIHoverSound : MonoBehaviour, IPointerEnterHandler
    {
        public void OnPointerEnter(PointerEventData e) { AudioManager.PlayUI("ui_hover", 0.5f); }
    }
}
