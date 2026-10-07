using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Purchasing;
using Newtonsoft.Json;
using System.Collections;
using static ArrowPuzzle.GeneralDataManager;
using System.Linq;
using System;

namespace ArrowPuzzle
{
    public class IAPManager : MonoBehaviour
    {
        internal static IAPManager Inst;
        public List<string> productIDs = new();

        private StoreController m_StoreController;
        private bool isConnected, productsFetched;

        private bool IsInitialized { get => isConnected && productsFetched; }

        public class IAPItem
        {
            public string price, packName;
            public Dictionary<string, int> rewards = new();
        }

        internal Dictionary<string, IAPItem> IAPSavedDataDict = new();

        private void Awake()
        {
            Inst = this;
            IAPSavedDataDict = JsonConvert.DeserializeObject<Dictionary<string, IAPItem>>(Resources.Load<TextAsset>("IAP_Details").ToString());

            m_StoreController = UnityIAPServices.StoreController();
            m_StoreController.OnPurchasePending += OnPurchasePending;
            m_StoreController.OnProductsFetched += OnProductsFetched;
            m_StoreController.OnProductsFetchFailed += OnProductsFetchFailed;
            m_StoreController.OnPurchaseFailed += OnPurchaseFailed;
            m_StoreController.OnStoreDisconnected += OnStoreDisconnected;
            m_StoreController.OnPurchasesFetched += OnPurchasesFetched;
            m_StoreController.OnPurchaseConfirmed += OnPurchaseConfirmed;
            RegisterEntitlementCallback();
        }

        private void Start()
        {
            InitializeIAP();
        }

        async internal void InitializeIAP()
        {
            if (IsInitialized) return;
            try
            {
                await m_StoreController.Connect();
                isConnected = true;

                var initialProductsToFetch = new List<ProductDefinition>();
                foreach (var item in productIDs)
                {
                    initialProductsToFetch.Add(new(item, item.Contains("remove_ads") ? ProductType.NonConsumable : ProductType.Consumable));
                }

                m_StoreController.FetchProducts(initialProductsToFetch);
            }
            catch (Exception ex)
            {
                isConnected = false;
            }
        }

        private void OnProductsFetched(List<Product> products)
        {
            productsFetched = true;
            LoadIAPData(true);
            m_StoreController.FetchPurchases();
        }

        private void OnProductsFetchFailed(ProductFetchFailed productFetchFailed)
        {
            productsFetched = false;
            LoadIAPData(false);
        }

        private void OnStoreDisconnected(StoreConnectionFailureDescription description)
        {
            isConnected = false;
        }

        private void OnPurchasesFetched(Orders orders)
        {
            foreach (Product product in m_StoreController.GetProducts())
            {
                m_StoreController.CheckEntitlement(product);
            }
        }

        private void OnPurchasePending(PendingOrder pendingOrder)
        {
            var product = pendingOrder.CartOrdered.Items()?.FirstOrDefault()?.Product;
            if (product == null) return;

            m_StoreController.ConfirmPurchase(pendingOrder);
        }

        private void OnPurchaseConfirmed(Order order)
        {
            SetLoaderActive(false);

            if (order is FailedOrder failedOrder)
            {
                GameManager.Inst.Show_Toast(LocalizationControl.GetLocalizationString("Purchase Failed!"));
                return;
            }

            Product product = order.CartOrdered.Items().FirstOrDefault()?.Product;
            if (product == null)
            {
                GameManager.Inst.Show_Toast(LocalizationControl.GetLocalizationString("Purchase Failed!"));
                return;
            }

            StartCoroutine(GivePurchasedRewardIAP(product, false));
        }

        private void OnPurchaseFailed(FailedOrder failedOrder)
        {
            GameManager.Inst.Show_Toast(LocalizationControl.GetLocalizationString("Purchase Failed!"));
            SetLoaderActive(false);
            Product product = failedOrder.CartOrdered.Items()?.FirstOrDefault()?.Product;
            Debug.LogWarning("Purchase failed for product id: " + product.definition.id + ", reason: " + failedOrder.FailureReason.ToString());
        }

        private void RegisterEntitlementCallback()
        {
            m_StoreController.OnCheckEntitlement += (result) =>
            {
                Product product = result.Product;
                if (result.Status == EntitlementStatus.FullyEntitled && product.definition.id.Contains("remove_ads") && !PurchaseAdsRemove)
                {
                    StartCoroutine(GivePurchasedRewardIAP(product, true));
                }
            };
        }

        private IEnumerator GivePurchasedRewardIAP(Product product, bool fromRestore)
        {
            yield return new WaitForSeconds(0.2f);
            var iAPPurchasedItem = IAPSavedDataDict[product.definition.id];

            if (iAPPurchasedItem.rewards.ContainsKey("remove_ads"))
            {
                GeneralDataManager.PurchaseAdsRemove = true;
                AdsManager.Inst.RemoveAdsApply();
                GameManager.Inst.homeScreen.RefreshRemoveAdsBtn();
                if (GameManager.activePopUps.Contains(GameManager.Popups.RemoveAdsPopUp))
                    FindAnyObjectByType<RemoveAdsPopUp>()?.On_Close_Btn_Click();

                yield return new WaitForSeconds(0.1f);
                if (!fromRestore)
                    GameManager.Inst.Show_Toast(LocalizationControl.GetLocalizationString("Ads Removed Successfully."));
            }
        }

        private void SetLoaderActive(bool activeSelf)
        {
            if (GameManager.activePopUps.Contains(GameManager.Popups.RemoveAdsPopUp))
                FindAnyObjectByType<RemoveAdsPopUp>().LoaderSetActive(activeSelf);
        }

        public void BuyProduct(string productId)
        {
            if (!IsInitialized)
            {
                GameManager.Inst.Show_Toast(LocalizationControl.GetLocalizationString("Something went wrong!"));
                return;
            }

            var product = m_StoreController.GetProductById(productId);
            if (product == null || !product.availableToPurchase)
            {
                GameManager.Inst.Show_Toast(LocalizationControl.GetLocalizationString("Something went wrong!"));
                return;
            }

            AdsManager.Inst.CanShowAppOpen = false;
            SetLoaderActive(true);
            m_StoreController.PurchaseProduct(product);
        }

        public void RestorePurchases()
        {
            if (Input.touchCount > 1)
                return;

            if (!IsInitialized)
            {
                GameManager.Inst.Show_Toast(LocalizationControl.GetLocalizationString("Something went wrong!"));
                return;
            }
            if (Application.platform is RuntimePlatform.IPhonePlayer or RuntimePlatform.OSXPlayer)
            {
                AdsManager.Inst.CanShowAppOpen = false;
                m_StoreController.RestoreTransactions((success, message) =>
                {
                    if (success)
                        GameManager.Inst.Show_Toast(LocalizationControl.GetLocalizationString("Purchases restored"));
                    else
                        GameManager.Inst.Show_Toast(LocalizationControl.GetLocalizationString("No purchases to restore"));
                });
            }
        }

        internal void LoadIAPData(bool loadNew)
        {
            IAPSavedDataDict.Clear();
            if (ShopSaveData != "" && !loadNew)
            {
                IAPSavedDataDict = JsonConvert.DeserializeObject<Dictionary<string, IAPItem>>(ShopSaveData);
            }
            else
            {
                IAPSavedDataDict = JsonConvert.DeserializeObject<Dictionary<string, IAPItem>>(Resources.Load<TextAsset>("IAP_Details").text);
                if (IsInitialized)
                {
                    for (var i = 0; i < productIDs.Count; i++)
                    {
                        var product = m_StoreController.GetProductById(productIDs[i]);
                        if (product != null && IAPSavedDataDict.ContainsKey(productIDs[i]))
                            IAPSavedDataDict[productIDs[i]].price = product.metadata.localizedPriceString;
                    }
                }

                ShopSaveData = JsonConvert.SerializeObject(IAPSavedDataDict);
            }

            if (GameManager.activePopUps.Contains(GameManager.Popups.RemoveAdsPopUp))
                FindAnyObjectByType<RemoveAdsPopUp>()?.SetupPriceText();
        }
    }
}