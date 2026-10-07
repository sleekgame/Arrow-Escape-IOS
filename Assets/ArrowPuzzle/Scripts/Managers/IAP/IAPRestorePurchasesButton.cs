using UnityEngine;
using UnityEngine.UI;

namespace ArrowPuzzle
{
	[RequireComponent(typeof(Button))]
	public class IAPRestorePurchasesButton : MonoBehaviour
	{
		private void Start()
		{
			//Restore Purchased Btn Handle 
			gameObject.SetActive(Application.platform == RuntimePlatform.IPhonePlayer || Application.platform == RuntimePlatform.OSXPlayer);
			gameObject.GetComponent<Button>().onClick.AddListener(IAPManager.Inst.RestorePurchases);
		}
	}
}