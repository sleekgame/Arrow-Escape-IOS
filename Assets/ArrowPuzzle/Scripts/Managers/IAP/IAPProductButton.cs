using UnityEngine;
using UnityEngine.UI;
using System.Linq;
using TMPro;

namespace ArrowPuzzle
{
    public class IAPProductButton : MonoBehaviour
    {
        [SerializeField] private Text priceTxt;
        [SerializeField] private TextMeshProUGUI[] rewardTxt;

        private void Start()
        {
            GetComponent<Button>().onClick.AddListener(() =>
            {
                if (Input.touchCount > 1)
                    return;

                if (GameManager.Is_Internet_Available())
                {
                 Debug.Log("Buying Product: " + IAPManager.Inst.productIDs[int.Parse(name)]);    
                    IAPManager.Inst.BuyProduct(IAPManager.Inst.productIDs[int.Parse(name)]);
                }
                else
                    GameManager.Inst.Show_Toast(LocalizationControl.GetLocalizationString("Check Network Connection!"));
            });
        }

        internal void Update_IAP_Button()
        {
            var iAPItem = IAPManager.Inst.IAPSavedDataDict[IAPManager.Inst.productIDs[int.Parse(name)]];

            for (var i = 0; i < iAPItem.rewards.Count; i++)
            {
                var el = iAPItem.rewards.ElementAt(i);
                if (!el.Key.Contains("remove_ads")) rewardTxt[i].text = el.Value.ToString();
            }

            priceTxt.text = iAPItem.price;
        }
    }
}