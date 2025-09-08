using System.Collections.Generic;
using UnityEngine;

public class MarketSimulator : MonoBehaviour
{
    public AssetDataSO currentAsset;
    public float updateInterval = 1f; // Интервал обновления цены (секунды)
    public int maxCandlesToStore = 365; // Максимум свечей (пример для года)

    private float currentPrice;
    private List<CandleData> candles = new List<CandleData>();
    public System.Action OnPriceUpdated; // Событие для уведомления UI

    void Start()
    {
        if (currentAsset != null)
        {
            currentPrice = currentAsset.initialPrice;
            // Генерируем первую "свечу"
            float timestamp = Time.time;
            candles.Add(new CandleData(currentPrice, currentPrice, currentPrice, currentPrice, timestamp));
            InvokeRepeating(nameof(UpdatePrice), updateInterval, updateInterval);
        }
    }

    void UpdatePrice()
    {
        if (currentAsset == null) return;

        float open = currentPrice;
        // Простая модель случайного блуждания с волатильностью
        float changePercent = Random.Range(-currentAsset.volatility, currentAsset.volatility);

        // --- Улучшение: Делаем первые шаги менее резкими ---
        // Проверяем, сколько свечей уже сгенерировано (первая свеча добавляется в Start)
        // Уменьшаем волатильность для первых N шагов
        int initialStepsToDampen = 3; // Количество первых шагов с пониженной волатильностью
        if (candles.Count <= initialStepsToDampen)
        {
            changePercent *= 0.3f; // Уменьшаем изменение в 3 раза для первых шагов
            // Debug.Log($"Damping volatility for step {candles.Count}. Change: {changePercent:P2}");
        }
        // --- Конец улучшения ---

        currentPrice *= (1 + changePercent);

        float high = Mathf.Max(open, currentPrice);
        float low = Mathf.Min(open, currentPrice);
        float close = currentPrice;
        float timestamp = Time.time;

        candles.Add(new CandleData(open, high, low, close, timestamp));

        // Ограничиваем количество хранимых свечей
        if (candles.Count > maxCandlesToStore)
        {
            candles.RemoveAt(0);
        }

        // Вызываем событие для обновления UI
        OnPriceUpdated?.Invoke();
    }

    // Возвращает последние 'count' свечей. Если запрошено больше, чем есть, возвращает все.
    public List<CandleData> GetCandles(int count)
    {
        if (count <= 0) return new List<CandleData>();

        int totalCandles = candles.Count;
        if (totalCandles == 0) return new List<CandleData>();

        int startIndex = Mathf.Max(0, totalCandles - count);
        int countToGet = Mathf.Min(count, totalCandles - startIndex);

        return candles.GetRange(startIndex, countToGet);
    }


    public float GetCurrentPrice() => currentPrice;

    // Вспомогательный метод для получения всех доступных свечей
    public List<CandleData> GetAllCandles()
    {
        return new List<CandleData>(candles); // Возвращаем копию, чтобы избежать внешнего изменения
    }
}