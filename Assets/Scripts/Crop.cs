using UnityEngine;
using DG.Tweening;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Collider2D))]
public class Crop : MonoBehaviour
{
    public int level = 1;
    public Sprite[] cropSprites;

    private Vector3Int gridPosition;
    private Vector3 originalWorldPosition;
    private Vector3 originalScale;
    private bool isDragging;

    private Camera mainCam;
    private GameInput inputActions;

    private void Awake()
    {
        mainCam = Camera.main;
        originalScale = transform.localScale;
        inputActions = new GameInput();

        inputActions.Gameplay.TouchPress.started += OnPressStarted;
        inputActions.Gameplay.TouchPress.canceled += OnPressEnded;
    }

    private void OnEnable() => inputActions.Gameplay.Enable();
    private void OnDisable() => inputActions.Gameplay.Disable();

    private void Start()
    {
        gridPosition = GridManager.Instance.Tilemap.WorldToCell(transform.position);
        originalWorldPosition = GridManager.Instance.Tilemap.GetCellCenterWorld(gridPosition);
    }

    private void Update()
    {
        if (isDragging)
        {
            Vector3 worldPos = mainCam.ScreenToWorldPoint(inputActions.Gameplay.TouchPosition.ReadValue<Vector2>());
            worldPos.z = 0f;
            transform.position = worldPos;
        }
    }

    private void OnPressStarted(InputAction.CallbackContext ctx)
    {
        Vector3 worldPos = mainCam.ScreenToWorldPoint(inputActions.Gameplay.TouchPosition.ReadValue<Vector2>());
        Collider2D hit = Physics2D.OverlapPoint(worldPos);

        if (hit == null || hit.gameObject != gameObject) return;

        isDragging = true;
        GridManager.Instance.RemoveFromGrid(gridPosition);

        transform.DOScale(originalScale * 1.25f, 0.15f);
        transform.SetAsLastSibling();
    }
    public void UpdateHomePosition(Vector3Int newCell, Vector3 newWorldPos)
    {
        gridPosition = newCell;
        originalWorldPosition = newWorldPos;
        transform.DOScale(originalScale, 0.35f).SetEase(Ease.OutBack);
    }
    private void OnPressEnded(InputAction.CallbackContext ctx)
    {
        if (!isDragging) return;

        isDragging = false;
        transform.DOScale(originalScale, 0.2f).SetEase(Ease.OutBack);

        GridManager.Instance.TryDropCrop(this, gridPosition, originalWorldPosition);
    }

    public void SetLevel(int newLevel)
    {
        level = newLevel;
        GetComponent<SpriteRenderer>().sprite = cropSprites[newLevel - 1];
    }

    public void ReturnToOrigin()
    {
        transform.DOMove(originalWorldPosition, 0.4f)
                 .SetEase(Ease.OutExpo)
                 .OnComplete(() => GridManager.Instance.PlaceInGrid(this, gridPosition));
    }

    public void PopIn()
    {
        transform.localScale = Vector3.zero;
        transform.DOScale(originalScale, 0.35f).SetEase(Ease.OutBack);
    }
}