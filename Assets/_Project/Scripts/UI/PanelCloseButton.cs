using UnityEngine;
using UnityEngine.UI;

namespace Afterfall.UI
{
    /// <summary>Closes the panel that contains this button. The HUD binder then restores input and time.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class PanelCloseButton : MonoBehaviour
    {
        private void Awake()
        {
            GetComponent<Button>().onClick.AddListener(() => transform.parent.gameObject.SetActive(false));
        }
    }
}
