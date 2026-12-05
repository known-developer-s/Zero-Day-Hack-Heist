/// <summary>
/// 상점, 보상, 팩 항목 종류
/// </summary>
public enum RunOfferType
{
    MODULE,
    PATCH,
    REPAIR,
    MODULE_PACK,    // 상점: 모듈 후보 중 하나 고르기
    PATCH_PACK,     // 상점: 패치 후보 중 하나 고르기
}

/// <summary>
/// 상점, 보상, 팩 항목 하나 (보상과 팩 안 항목은 가격 0)
/// </summary>
public class RunOffer
{
    public readonly RunOfferType Type;
    public readonly string Id;      // 모듈이면 commandId, 패치면 patchId, 나머지는 비움
    public readonly int Price;

    public bool IsSold { get; private set; }

    public RunOffer(RunOfferType type, string id, int price)
    {
        Type = type;
        Id = id;
        Price = price;
    }

    public void MarkSold()
    {
        IsSold = true;
    }
}
