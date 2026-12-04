using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;
using Gear2Framework.IAP;

public class IAPManager : Gear2IAPManager
{
    private static IAPManager _instance;
    public static IAPManager Instance => _instance ??= new IAPManager();

    private Action<string> _grant;

    /// <summary>
    /// 상품 목록을 스토어에 등록하고 지급 처리자를 연결한다. 게임 시작 때 한 번 부른다.
    /// grant 는 스토어 상품 ID 를 받아 아이템을 지급한다. 예외 없이 끝나면 결제가 확정된다.
    /// </summary>
    public void Setup(List<IAPProductData> products, Action<string> grant)
    {
        _grant = grant ?? throw new ArgumentNullException(nameof(grant));
        Initialize(products);
    }

    protected override void RequestRewards(Product product, Action callback)
    {
        // 지급 처리자가 없거나 지급이 실패하면 callback 을 부르지 않는다 → 결제가 보류로 남아 다음 Initialize 때 다시 들어온다.
        if (_grant == null)
        {
            Debug.LogError($"[IAP] 지급 처리자가 없어 보류한다 — Setup() 을 먼저 부르세요: {product.definition.id}");
            return;
        }

        try
        {
            _grant(product.definition.id);
        }
        catch (Exception e)
        {
            Debug.LogError($"[IAP] 지급 실패, 결제를 보류한다: {product.definition.id}\n{e}");
            return;
        }

        callback?.Invoke();
    }
}
