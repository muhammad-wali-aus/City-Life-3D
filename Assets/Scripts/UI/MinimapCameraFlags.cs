using UnityEngine;

namespace CityLife
{
    /// <summary>Disables fog for the minimap camera so distant roofs are not washed out.</summary>
    public class MinimapCameraFlags : MonoBehaviour
    {
        bool fogWas;
        void OnPreRender() { fogWas = RenderSettings.fog; RenderSettings.fog = false; }
        void OnPostRender() { RenderSettings.fog = fogWas; }
    }
}
