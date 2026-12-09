using TMPro;
using UnityEngine;

// Put on a TextMeshPro text with a fixed word (button, title).
// It shows Lang.T(key) and changes when the player picks another language.
// Texts with numbers (HP, coins, time) are set from code with Lang.T instead.
[RequireComponent(typeof(TMP_Text))]
public class LocalizedText : MonoBehaviour
{
    [SerializeField] private string key;   // a key from Assets/Resources/Lang.txt

    private TMP_Text text;

    void Awake()
    {
        text = GetComponent<TMP_Text>();
    }

    void OnEnable()
    {
        Lang.Changed += Apply;
        Apply();
    }

    void OnDisable()
    {
        Lang.Changed -= Apply;
    }

    // For copies of a button made in code (MainMenuUI)
    public void SetKey(string newKey)
    {
        key = newKey;
        Apply();
    }

    void Apply()
    {
        if (!string.IsNullOrEmpty(key)) text.text = Lang.T(key);
    }
}
