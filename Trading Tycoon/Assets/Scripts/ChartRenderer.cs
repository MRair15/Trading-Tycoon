using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ChartRenderer : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private MarketSimulator marketSimulator;
    [SerializeField] private Image chartArea;

    [Header("Chart Settings")]
    [SerializeField] private int candlesToShow = 50;
    [SerializeField] private Color backgroundColor = new Color(0.15f, 0.15f, 0.2f);
    [SerializeField] private Color gridColor = new Color(0.3f, 0.3f, 0.4f, 0.7f);
    [SerializeField] private int gridLinesCountX = 5;
    [SerializeField] private int gridLinesCountY = 4;
    [SerializeField] private float minCandleWidth = 3.0f;
    
    [Header("Animation Settings")]
    [SerializeField] private float candleDrawSpeed = 10f;
    [SerializeField] private bool animateNewCandles = true;

    private Texture2D chartTexture;
    private Sprite chartSprite;
    
    // Для анимации
    private List<CandleData> lastRenderedCandles = new List<CandleData>();
    private int animatedCandlesCount = 0;
    private float lastCandleDrawTime = 0f;
    private bool isAnimating = false;

    void Start()
    {
        if (marketSimulator != null && chartArea != null)
        {
            marketSimulator.OnPriceUpdated += OnMarketDataUpdated;
            InitializeChartTexture();
            RedrawChart();
        }
        else
        {
            Debug.LogError("ChartRenderer: Missing references to MarketSimulator or ChartArea Image!");
        }
    }

    void Update()
    {
        if (isAnimating && animatedCandlesCount < lastRenderedCandles.Count)
        {
            float timeSinceLastDraw = Time.time - lastCandleDrawTime;
            int candlesToDraw = Mathf.FloorToInt(timeSinceLastDraw * candleDrawSpeed);
            
            if (candlesToDraw > 0)
            {
                int newAnimatedCount = Mathf.Min(animatedCandlesCount + candlesToDraw, lastRenderedCandles.Count);
                DrawAnimatedCandles(newAnimatedCount);
                animatedCandlesCount = newAnimatedCount;
                lastCandleDrawTime = Time.time;
            }
        }
    }

    void OnDestroy()
    {
        if (marketSimulator != null)
        {
            marketSimulator.OnPriceUpdated -= OnMarketDataUpdated;
        }

        if (chartSprite != null) Destroy(chartSprite);
        if (chartTexture != null) Destroy(chartTexture);
    }

    private void InitializeChartTexture()
    {
        RectTransform rt = chartArea.rectTransform;
        int width = Mathf.Max(1, Mathf.FloorToInt(rt.rect.width));
        int height = Mathf.Max(1, Mathf.FloorToInt(rt.rect.height));

        chartTexture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        chartTexture.filterMode = FilterMode.Point;
        chartTexture.wrapMode = TextureWrapMode.Clamp;

        ClearTexture();
        chartTexture.Apply();

        if (chartSprite != null) Destroy(chartSprite);
        chartSprite = Sprite.Create(chartTexture, new Rect(0, 0, chartTexture.width, chartTexture.height), new Vector2(0.5f, 0.5f));

        chartArea.sprite = chartSprite;
        chartArea.type = Image.Type.Simple;
    }

    private void ClearTexture()
    {
        Color[] backgroundColorArray = new Color[chartTexture.width * chartTexture.height];
        for (int i = 0; i < backgroundColorArray.Length; i++)
        {
            backgroundColorArray[i] = backgroundColor;
        }
        chartTexture.SetPixels(backgroundColorArray);
    }

    private void OnMarketDataUpdated()
    {
        if (animateNewCandles)
        {
            StartCandleAnimation();
        }
        else
        {
            RedrawChart();
        }
    }

    private void StartCandleAnimation()
    {
        List<CandleData> currentCandles = marketSimulator.GetCandles(candlesToShow);
        
        if (currentCandles.Count > lastRenderedCandles.Count)
        {
            lastRenderedCandles = new List<CandleData>(currentCandles);
            isAnimating = true;
            animatedCandlesCount = Mathf.Max(0, currentCandles.Count - 1);
            lastCandleDrawTime = Time.time;
        }
        else
        {
            lastRenderedCandles = new List<CandleData>(currentCandles);
            RedrawChart();
        }
    }

    private void DrawAnimatedCandles(int candlesToDraw)
    {
        RedrawChartInternal(candlesToDraw);
    }

    private void RedrawChart()
    {
        isAnimating = false;
        animatedCandlesCount = 0;
        lastRenderedCandles = marketSimulator.GetCandles(candlesToShow);
        RedrawChartInternal(lastRenderedCandles.Count);
    }

    private void RedrawChartInternal(int candlesToRenderCount)
    {
        if (chartTexture == null || marketSimulator == null) return;

        RectTransform rt = chartArea.rectTransform;
        int currentWidth = Mathf.Max(1, Mathf.FloorToInt(rt.rect.width));
        int currentHeight = Mathf.Max(1, Mathf.FloorToInt(rt.rect.height));
        
        if (currentWidth != chartTexture.width || currentHeight != chartTexture.height)
        {
            InitializeChartTexture();
        }

        ClearTexture();
        DrawGrid();

        if (lastRenderedCandles == null || lastRenderedCandles.Count == 0 || candlesToRenderCount <= 0)
        {
            chartTexture.Apply();
            return;
        }

        candlesToRenderCount = Mathf.Min(candlesToRenderCount, lastRenderedCandles.Count);

        // Calculate price range
        float minPrice = float.MaxValue;
        float maxPrice = float.MinValue;
        for (int i = 0; i < candlesToRenderCount; i++)
        {
            var candle = lastRenderedCandles[i];
            if (candle.low < minPrice) minPrice = candle.low;
            if (candle.high > maxPrice) maxPrice = candle.high;
        }

        float priceRange = maxPrice - minPrice;
        if (priceRange == 0) priceRange = 1;
        float padding = priceRange * 0.05f;
        minPrice -= padding;
        maxPrice += padding;
        priceRange = maxPrice - minPrice;

        // Calculate candle width
        float candleWidth = Mathf.Max(minCandleWidth, (float)chartTexture.width / candlesToRenderCount);
        float halfCandleWidth = candleWidth / 2.0f;

        // Draw candles
        for (int i = 0; i < candlesToRenderCount; i++)
        {
            CandleData candle = lastRenderedCandles[i];
            
            // X position
            float xCenter = (i + 0.5f) * candleWidth;
            int xLeft = Mathf.FloorToInt(xCenter - halfCandleWidth);
            int xRight = Mathf.FloorToInt(xCenter + halfCandleWidth);

            // Y positions
            int yOpen = Mathf.RoundToInt(((candle.open - minPrice) / priceRange) * (chartTexture.height - 1));
            int yClose = Mathf.RoundToInt(((candle.close - minPrice) / priceRange) * (chartTexture.height - 1));
            int yHigh = Mathf.RoundToInt(((candle.high - minPrice) / priceRange) * (chartTexture.height - 1));
            int yLow = Mathf.RoundToInt(((candle.low - minPrice) / priceRange) * (chartTexture.height - 1));

            // Colors
            Color color = candle.IsGreen() ? Color.green : Color.red;
            Color wickColor = color * 0.8f;
            Color bodyColor = color * 1.2f;

            // Draw wick (high-low) as a thin line
            // Рисуем тонкую линию (ширина 1 пиксель) для фитиля
            int xWick = Mathf.FloorToInt(xCenter); // Центральная точка по X
            DrawVerticalLine(yLow, yHigh, xWick, wickColor);

            // Draw body (open-close)
            int bodyTop = Mathf.Max(yOpen, yClose);
            int bodyBottom = Mathf.Min(yOpen, yClose);
            
            if (bodyTop == bodyBottom)
            {
                // Doji
                DrawHorizontalLine(bodyTop, xLeft, xRight, bodyColor);
            }
            else
            {
                // Regular candle
                DrawFilledRectangle(xLeft, bodyBottom, xRight, bodyTop, bodyColor);
            }
        }

        chartTexture.Apply();
    }

    private void DrawVerticalLine(int yStart, int yEnd, int x, Color color)
    {
        if (x < 0 || x >= chartTexture.width) return;
        if (yStart > yEnd) { int temp = yStart; yStart = yEnd; yEnd = temp; }

        for (int y = Mathf.Max(0, yStart); y <= Mathf.Min(chartTexture.height - 1, yEnd); y++)
        {
            chartTexture.SetPixel(x, y, color);
        }
    }

    private void DrawHorizontalLine(int y, int xStart, int xEnd, Color color)
    {
        if (y < 0 || y >= chartTexture.height) return;
        if (xStart > xEnd) { int temp = xStart; xStart = xEnd; xEnd = temp; }

        for (int x = Mathf.Max(0, xStart); x <= Mathf.Min(chartTexture.width - 1, xEnd); x++)
        {
            chartTexture.SetPixel(x, y, color);
        }
    }

    private void DrawFilledRectangle(int xStart, int yStart, int xEnd, int yEnd, Color color)
    {
        if (xStart > xEnd) { int temp = xStart; xStart = xEnd; xEnd = temp; }
        if (yStart > yEnd) { int temp = yStart; yStart = yEnd; yEnd = temp; }

        xStart = Mathf.Max(0, xStart);
        xEnd = Mathf.Min(chartTexture.width - 1, xEnd);
        yStart = Mathf.Max(0, yStart);
        yEnd = Mathf.Min(chartTexture.height - 1, yEnd);

        for (int x = xStart; x <= xEnd; x++)
        {
            for (int y = yStart; y <= yEnd; y++)
            {
                chartTexture.SetPixel(x, y, color);
            }
        }
    }

    private void DrawGrid()
    {
        int width = chartTexture.width;
        int height = chartTexture.height;

        // Vertical lines
        for (int i = 0; i <= gridLinesCountX; i++)
        {
            int x = Mathf.RoundToInt((float)i / gridLinesCountX * (width - 1));
            DrawVerticalLine(0, height - 1, x, gridColor);
        }

        // Horizontal lines
        for (int i = 0; i <= gridLinesCountY; i++)
        {
            int y = Mathf.RoundToInt((float)i / gridLinesCountY * (height - 1));
            DrawHorizontalLine(y, 0, width - 1, gridColor);
        }
    }
}