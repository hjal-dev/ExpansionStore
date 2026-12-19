using UnityEngine;
using UnityEngine.EventSystems;

namespace ExpansionStore.Store
{
    public class OpenStoreOnClick : MonoBehaviour, IPointerClickHandler
    {
        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            if (Comfort.Common.Singleton<EFT.UI.GUISounds>.Instantiated)
            {
                Comfort.Common.Singleton<EFT.UI.GUISounds>.Instance.PlayUISound(EFT.UI.EUISoundType.ButtonBottomBarClick);
            }

            StoreLauncher.Open();
        }
    }
}
