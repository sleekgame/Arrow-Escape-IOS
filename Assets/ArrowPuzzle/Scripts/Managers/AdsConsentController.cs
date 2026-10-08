using System;
#if UNITY_ANDROID //|| UNITY_IOS
using GoogleMobileAds.Ump.Api;
#endif

namespace ArrowPuzzle
{
    public class AdsConsentController
    {
#if UNITY_ANDROID //|| UNITY_IOS
        public static bool CanRequestAds => ConsentInformation.CanRequestAds();

        public static void GatherConsent(Action<string> onComplete)
        {
            var reqParameter = new ConsentRequestParameters()
            {
            };

            ConsentInformation.Update(reqParameter, (error =>
            {
                if (error != null)
                {
                    onComplete(error.Message);
                    return;
                }

                ConsentForm.LoadAndShowConsentFormIfRequired(formError => { onComplete?.Invoke(formError?.Message); });
            }));
        }
#endif
    }
}