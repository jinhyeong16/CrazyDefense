using System.Collections.Generic;
using Gear2Framework.Ads;
#if GOOGLE_MOBILE_ADS_INSTALLED
using GoogleMobileAds.Api;
#endif
using UnityEngine.Purchasing;

public class AirBridgeManager : Gear2Framework.Util.Singleton<AirBridgeManager>
{
    #if AIRBRIDGE_INSTALLED
    public void Initialize()
    {
        /*
        IAPManager.Instance.PurchaseCompletedAction -= this.RequestPurchaseCompletedEvent;
        IAPManager.Instance.PurchaseCompletedAction += this.RequestPurchaseCompletedEvent;
        
        IAPManager.Instance.PurchaseCanceledAction -= this.RequestPurchaseCanceledEvent;
        IAPManager.Instance.PurchaseCanceledAction += this.RequestPurchaseCanceledEvent;
        
        IAPManager.Instance.PurchaseStartAction -= this.RequestPurchaseStartEvent;
        IAPManager.Instance.PurchaseStartAction += this.RequestPurchaseStartEvent;

        AdsManager.Instance.ImpressionAction -= this.RequestAdsImpressionEvent;
        AdsManager.Instance.ImpressionAction += this.RequestAdsImpressionEvent;
        
        AdsManager.Instance.OnGetRewardAdValue += this.RewardAdValueRequestEvent;
        */
    }
    
    private void RequestPurchaseCompletedEvent(Product product)
    {
        if (product == null)
            return;
        
        var category = "airbridge.ecommerce.order.completed";
        var semanticAttributes = new Dictionary<string, object>
        {
            { "action", product.definition.id },
            { "label", product.definition.id },
            { "value", (double)product.metadata.localizedPrice },
            { "currency", product.metadata.isoCurrencyCode },
            { "transactionId", product.transactionID }
        };
        
        Airbridge.TrackEvent(category, semanticAttributes, null);
    }

    private void RequestPurchaseCanceledEvent(Product product)
    {
        if (product == null)
            return;
        
        var category = "airbridge.ecommerce.order.canceled";
        var semanticAttributes = new Dictionary<string, object>
        {
            { "action", product.definition.id },
            { "label", product.definition.id },
            { "value", (double)product.metadata.localizedPrice },
            { "currency", product.metadata.isoCurrencyCode },
            { "transactionId", product.transactionID }
        };
        
        Airbridge.TrackEvent(category, semanticAttributes, null);
    }
    
    private void RequestPurchaseStartEvent(Product product)
    {
        if (product == null)
            return;
        
        var category = "airbridge.initiateCheckout";
        var semanticAttributes = new Dictionary<string, object>
        {
            { "action", product.definition.id },
            { "label", product.definition.id },
            { "value", (double)product.metadata.localizedPrice },
            { "currency", product.metadata.isoCurrencyCode },
            { "transactionId", product.transactionID }
        };
        
        Airbridge.TrackEvent(category, semanticAttributes, null);
    }
    
    private void RequestAdsImpressionEvent(string rewardType, string adName)
    {
        var category = "airbridge.adImpression";
        var customAttributes = new Dictionary<string, object>
        {
            { "adName", adName }
        };
        
        Airbridge.TrackEvent(category, null, customAttributes);
    }
    
    private void RewardAdValueRequestEvent(RewardedAd rewardedAd, AdValue args)
    {
        if (rewardedAd.GetResponseInfo() == null)
        {
            return;
        }
            
        AdValue adValue = args;
        var adUnitId = rewardedAd.GetAdUnitID();
        var adNetworkAdapter = rewardedAd.GetResponseInfo().GetMediationAdapterClassName();
        var loadedAdapterResponseInfo = rewardedAd.GetResponseInfo().GetLoadedAdapterResponseInfo();
        var adSourceName = loadedAdapterResponseInfo.AdSourceName;

        var admob = new Dictionary<string, object>();
        admob["value_micros"] = adValue.Value;
        admob["currency_code"] = adValue.CurrencyCode;
        admob["precision"] = adValue.Precision;
        admob["ad_unit_id"] = adUnitId;
        admob["ad_network_adapter"] = adNetworkAdapter;
        admob["ad_network"] = adSourceName;

        var adPartners = new Dictionary<string, object>();
        adPartners["admob"] = admob;

        var semanticAttributes = new Dictionary<string, object>
        {
            { "action", adUnitId },
            { "label", adNetworkAdapter },
            { "value", adValue.Value / 1000000.0 },
            { "adPartners", adPartners },
            { "currency", adValue.CurrencyCode }
        };

        Airbridge.TrackEvent("airbridge.adImpression", semanticAttributes, null);
    }
#endif
}