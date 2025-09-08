using UnityEngine;

[CreateAssetMenu(fileName = "AssetDataSO", menuName = "Scriptable Objects/AssetDataSO")]
public class AssetDataSO : ScriptableObject
{
    public string assetName;
    public float initialPrice = 100f;
    public float volatility = 0.02f; // Пример: 2% волатильность
    public Color graphColor = Color.green; // Цвет свечи на графике
}
