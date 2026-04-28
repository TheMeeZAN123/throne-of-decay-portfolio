using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shows remaining heal charges in a UI Text.
/// </summary>
public class HealsUI : MonoBehaviour
{
    public PlayerHealth Player;
    public Text HealsText;
    public string Prefix = "Heals: ";

    private void Awake()
    {
        if (Player == null)
            Player = FindObjectOfType<PlayerHealth>();
    }

    private void OnEnable()
    {
        if (Player != null)
            Player.HealsChanged += OnHealsChanged;

        if (Player != null && HealsText != null)
            OnHealsChanged(Player.HealCharges);
    }

    private void OnDisable()
    {
        if (Player != null)
            Player.HealsChanged -= OnHealsChanged;
    }

    private void OnHealsChanged(int remaining)
    {
        if (HealsText == null) return;
        HealsText.text = $"{Prefix}{remaining}";
    }
}
