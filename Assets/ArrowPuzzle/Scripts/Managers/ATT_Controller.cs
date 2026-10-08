using System;
using System.Collections;
using UnityEngine;

#if UNITY_IOS
// using Unity.Advertisement.IosSupport;
#endif

namespace ArrowPuzzle
{
    public class ATT_Controller : MonoBehaviour
    {
#if UNITY_ANDROID || UNITY_IOS
        private IEnumerator Start()
        {
            yield return new WaitForEndOfFrame();
            // AdsConsentController.GatherConsent(s => { StartCoroutine(OnLoadComplete(s)); });
        }

        private IEnumerator OnLoadComplete(string s)
        {
            yield return new WaitForSeconds(0.1f);
            if (s != null)
            {
                //fail to gather consent
                //reason:=> s
            }

            // if (AdsConsentController.CanRequestAds)
            {
                //consent granted, show ads
            }

            RequestAuthorizationTracking();
        }
#endif

        public void RequestAuthorizationTracking()
        {
#if UNITY_IOS
        // var status = ATTrackingStatusBinding.GetAuthorizationTrackingStatus();
        // if (status == ATTrackingStatusBinding.AuthorizationTrackingStatus.NOT_DETERMINED)
        // {
        //     ATTrackingStatusBinding.RequestAuthorizationTracking();
        //     StartCoroutine(Load_Next_Scene());
        // }
#endif
        }

        IEnumerator Load_Next_Scene()
        {
#if UNITY_IOS
        // var status = ATTrackingStatusBinding.GetAuthorizationTrackingStatus();

        // if (status == ATTrackingStatusBinding.AuthorizationTrackingStatus.NOT_DETERMINED)
        // {
        //     status = ATTrackingStatusBinding.GetAuthorizationTrackingStatus();
        //     yield return null;
        // }
#endif
            yield return null;
        }
    }
}