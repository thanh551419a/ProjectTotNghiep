using UnityEngine;
using UnityEngine.UI;

namespace Spike.UI.Meta
{
    [DisallowMultipleComponent]
    public sealed class MetaButtonSfxTag : MonoBehaviour
    {
        [SerializeField] private MetaUiSfxKind kind = MetaUiSfxKind.Tap;

        private Button boundButton;
        private bool listenerRegistered;

        public MetaUiSfxKind Kind
        {
            get => kind;
            set => kind = value;
        }

        private void Awake()
        {
            if (Application.isPlaying)
            {
                Button btn = GetComponent<Button>();
                if (btn != null)
                {
                    BindOnce(btn, kind);
                }
            }
        }

        public void BindOnce(Button button, MetaUiSfxKind targetKind)
        {
            kind = targetKind;
            if (button == null)
            {
                return;
            }

            if (listenerRegistered && boundButton == button)
            {
                return;
            }

            if (listenerRegistered && boundButton != null)
            {
                boundButton.onClick.RemoveListener(HandleButtonClicked);
            }

            boundButton = button;
            boundButton.onClick.AddListener(HandleButtonClicked);
            listenerRegistered = true;
        }

        private void HandleButtonClicked()
        {
            SpikeMetaAudioController.PlaySfx(kind);
        }

        private void OnDestroy()
        {
            if (listenerRegistered && boundButton != null)
            {
                boundButton.onClick.RemoveListener(HandleButtonClicked);
            }

            boundButton = null;
            listenerRegistered = false;
        }
    }
}
