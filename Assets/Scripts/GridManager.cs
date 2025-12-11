using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;

public class GridManager : MonoBehaviour
{
    public static GridManager Instance;

    public Tilemap tilemap;
    public GameObject cropPrefab;
    public GameObject coinPopupPrefab;   // drag the CoinPopup prefab here
    public Transform coinParent;         // drag UICanvas here (or leave empty = auto)

    private Dictionary<Vector3Int, Crop> occupiedCells = new Dictionary<Vector3Int, Crop>();

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        for (int i = 0; i < 6; i++) SpawnRandomCrop();
    }

    public void SpawnRandomCrop()
    {
        Vector3Int cell;
        int safety = 0;
        do
        {
            cell = new Vector3Int(Random.Range(0, 5), Random.Range(0, 7), 0);
            safety++;
        } while (occupiedCells.ContainsKey(cell) && safety < 100);
        if (safety >= 100) return;

        Vector3 pos = tilemap.GetCellCenterWorld(cell);
        Crop c = Instantiate(cropPrefab, pos, Quaternion.identity).GetComponent<Crop>();
        c.SetLevel(Random.Range(1, 4));
        c.PopIn();
        occupiedCells[cell] = c;
    }

    // Add these helper methods to GridManager
    public Tilemap Tilemap => tilemap; // small shortcut, optional

    public void RemoveFromGrid(Vector3Int cell)
    {
        occupiedCells.Remove(cell);
    }

    public void PlaceInGrid(Crop crop, Vector3Int cell)
    {
        occupiedCells[cell] = crop;
    }

    public void TryDropCrop(Crop droppedCrop, Vector3Int originalCell, Vector3 originalWorldPos)
    {
        Vector3Int targetCell = tilemap.WorldToCell(droppedCrop.transform.position);
        Vector3 targetWorldPos = tilemap.GetCellCenterWorld(targetCell);

        droppedCrop.transform.DOMove(targetWorldPos, 0.15f);

        if (occupiedCells.TryGetValue(targetCell, out Crop targetCrop) && targetCrop != droppedCrop)
        {
            if (targetCrop.level == droppedCrop.level)
            {
                // Successful merge
                occupiedCells.Remove(targetCell);
                Destroy(targetCrop.gameObject);

                int newLevel = droppedCrop.level + 1;
                droppedCrop.SetLevel(newLevel);
                droppedCrop.transform.DOPunchScale(Vector3.one * 0.4f, 0.3f, 6);
                SpawnCoinPopup(targetWorldPos, GetCoinValue(newLevel));
                occupiedCells[targetCell] = droppedCrop;
                droppedCrop.UpdateHomePosition(targetCell, targetWorldPos); // NEW: Update home
            }
            else
            {
                // Wrong level - smooth return
                droppedCrop.ReturnToOrigin();
            }
        }
        else
        {
            // Empty cell - place normally
            droppedCrop.transform.DOMove(targetWorldPos, 0.25f).SetEase(Ease.OutBack);
            occupiedCells[targetCell] = droppedCrop;
            droppedCrop.UpdateHomePosition(targetCell, targetWorldPos); // NEW: Update home
        }
    }

    private int GetCoinValue(int level) => level * level * 10; // 10, 40, 90, 160...

    private void SpawnCoinPopup(Vector3 worldPos, int value)
    {
        if (coinPopupPrefab == null || coinParent == null)
        {
            Debug.LogWarning("Missing prefab/parent!");
            return;
        }

        Vector3 screenPos = Camera.main.WorldToScreenPoint(worldPos);

        // Instantiate DIRECTLY under Canvas (key fix)
        GameObject go = Instantiate(coinPopupPrefab, coinParent);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.position = screenPos;  // Screen Space - Overlay magic

        TextMeshProUGUI txt = go.GetComponentInChildren<TextMeshProUGUI>();  // Safer (child too)
        txt.text = "+" + value;
        txt.color = Color.white;  // Ensure visible

        // Reset scale & animate
        rect.localScale = Vector3.one * 0.8f;
        Sequence seq = DOTween.Sequence();
        seq.Append(rect.DOMoveY(screenPos.y + 200f, 0.8f).SetEase(Ease.OutQuad));
        seq.Join(rect.DOScale(1.3f, 0.8f));
        seq.Join(txt.DOFade(0f, 0.8f));
        seq.OnComplete(() => Destroy(go));
    }
}