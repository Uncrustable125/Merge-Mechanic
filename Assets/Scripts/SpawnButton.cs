using UnityEngine;
using UnityEngine.UI;

public class SpawnButton : MonoBehaviour
{
    private void Awake()
    {
        GetComponent<Button>().onClick.AddListener(OnClick);
    }

    private void OnClick()
    {
        GridManager.Instance.SpawnRandomCrop();
    }
}