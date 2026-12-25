using UnityEngine;

public class OpticalComponentPickup : MonoBehaviour, IInteractable
{
    [SerializeField] private OpticalComponentType componentType;

    public OpticalComponentType ComponentType
    {
        get => componentType;
        set => componentType = value;
    }

    public string InteractionPrompt => "Press E to pick up " + componentType.GetDisplayName();

    public void Interact()
    {
        PlayerInventory inventory = FindFirstObjectByType<PlayerInventory>();
        if (inventory == null)
        {
            Debug.LogError("PlayerInventory not found!");
            return;
        }

        inventory.AddItem(componentType);
        GameAudioManager.Instance?.PlayPickup();
        Destroy(gameObject);
    }
}
